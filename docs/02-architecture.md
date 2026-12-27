# 02 — Arquitectura y diseño técnico (`TidyCLI-dotnet`)

> **Estado:** Borrador v1.0 (MVP)  
> **Plataforma:** .NET 11 (`net11.0`, STS — ver [ADR 001](./decisions/001-dotnet-version.md))  
> **Requisitos de referencia:** [01-requirements.md](./01-requirements.md)

## 1. Principios de diseño

* **Responsabilidad única (SRP):** cada clase tiene una sola razón para cambiar; se separa el arranque, la interfaz de consola, la lectura/detección y el borrado.
* **Lógica desacoplada de la consola:** ninguna clase dentro de `src/Duplicates/` usa `Console.WriteLine` ni `Console.ReadLine`, lo que facilita probarlas y reutilizarlas fuera de una CLI.
* **Organización por funcionalidad (*feature-based*):** toda la lógica de duplicados vive aislada en `src/Duplicates/` para cumplir RNF4 (añadir futuras utilidades en carpetas hermanas).
* **YAGNI en el MVP:** no se introduce una interfaz común (tipo `ICleanupTool`) hasta que exista una segunda herramienta real que justifique qué deben compartir.
* **Fuente única de verdad:** los totales derivados (`TotalDuplicateFilesCount`, `TotalReclaimableBytes`) se calculan desde la lista de grupos en lugar de duplicarse en campos separados.

## 2. Estructura del código fuente (`src/`)

```text
src/
├── Program.cs                  # Punto de entrada: arranque dual (RF7) y creación de dependencias
├── Cli/
│   └── ConsoleMenu.cs          # Entrada/salida de consola: menú, dry-run, confirmación y resúmenes
└── Duplicates/                 # Funcionalidad aislada de archivos duplicados
    ├── DuplicateDetector.cs    # Solo lectura: exclusiones, agrupación por tamaño, SHA-256 y RF3
    ├── DuplicateCleaner.cs     # Solo borrado: elimina únicamente duplicados confirmados
    └── DuplicateModels.cs      # Estructuras de datos (records) compartidas sin lógica de negocio
```

## 3. Mapa de dependencias

Las dependencias van en una sola dirección: `Duplicates/` no conoce ni a `Cli/` ni a `Program.cs`.

```mermaid
flowchart TD
    Program["Program.cs<br/>(Arranque dual RF7)"]
    Menu["Cli/ConsoleMenu.cs<br/>(UI consola, dry-run, confirmación)"]
    Detector["Duplicates/DuplicateDetector.cs<br/>(Solo lectura: filtros, tamaño, SHA-256)"]
    Cleaner["Duplicates/DuplicateCleaner.cs<br/>(Solo borrado controlado)"]
    Models["Duplicates/DuplicateModels.cs<br/>(FileEntry, FileIssue, DuplicateGroup, ScanResult, DeleteResult)"]
    FS[("Sistema de archivos")]

    Program --> Menu
    Program --> Detector
    Program --> Cleaner
    Menu --> Detector
    Menu --> Cleaner
    Detector --> Models
    Cleaner --> Models
    Menu --> Models
    Detector -.->|"Lectura en streaming"| FS
    Cleaner -.->|"Eliminación"| FS
```

| Componente | Responsabilidad | Restricción clave |
| :--- | :--- | :--- |
| **`Program.cs`** | Resuelve la carpeta inicial (RF7), instancia detector/limpiador/menú y captura errores globales inesperados. | Sin lógica de menú ni de escaneo. |
| **`ConsoleMenu`** | Muestra carpeta activa y menú (RF6), cambia de carpeta, invoca escaneo, pinta *dry-run* (RF4), pide confirmación e imprime el resumen (RF5). | No lee archivos ni borra directamente del disco. |
| **`DuplicateDetector`** | Lee el primer nivel del directorio (RF1), aplica RF2, agrupa por tamaño, calcula SHA-256 en *streaming* solo en empates y aplica RF3. | Solo lectura; nunca modifica ni borra archivos ni escribe en consola. |
| **`DuplicateCleaner`** | Recibe los grupos confirmados y elimina únicamente las copias listadas en `DuplicatesToDelete`, acumulando bytes liberados e incidencias. | Nunca toca `KeptFile` ni escribe en consola. |
| **`DuplicateModels`** | Define las estructuras inmutables (`record`) para intercambiar datos entre capas. | Sin acceso a disco ni E/S de consola. |

## 4. Modelos de datos (`DuplicateModels.cs`)

| Modelo | Datos | Propósito / Notas |
| :--- | :--- | :--- |
| **`FileEntry`** | `FullPath` (`string`), `LastWriteTimeUtc` (`DateTime`) | Guarda la ruta completa (el nombre visible se extrae al mostrarlo) y la fecha en UTC para comparar sin líos de horario de verano; se convierte a hora local al mostrarla. |
| **`FileIssue`** | `FilePath` (`string`), `Reason` (`string`) | Incidencia controlada de lectura o borrado (bloqueado, sin permisos, desaparecido, etc.). |
| **`DuplicateGroup`** | `KeptFile` (`FileEntry`), `DuplicatesToDelete` (`IReadOnlyList<FileEntry>`), `FileSizeBytes` (`long`) | Un grupo de idénticos. El tamaño se guarda una sola vez porque todos los miembros pesan lo mismo. |
| **`ScanResult`** | `Groups`, `Issues`, `ScannedFilesCount`, `SkippedFilesCount` + **propiedades calculadas:** `TotalDuplicateFilesCount` y `TotalReclaimableBytes` | `SkippedFilesCount` agrupa en un único contador los archivos ignorados por RF2 (no los que dieron error, que van en `Issues`). |
| **`DeleteResult`** | `DeletedFilesCount` (`int`), `FreedBytes` (`long`), `Issues` (`IReadOnlyList<FileIssue>`) | Resultado final tras intentar eliminar los duplicados confirmados. |

### Contratos principales

* **`DuplicateDetector.Scan(string directoryPath) → ScanResult`**
* **`DuplicateCleaner.Delete(IReadOnlyList<DuplicateGroup> groups) → DeleteResult`**

## 5. Algoritmo de detección en embudo (RNF1)

Para minimizar lecturas de disco y mantener el uso de RAM bajo y constante incluso con archivos de varios GB:

1. **Enumeración de un solo nivel (RF1):** obtener únicamente los archivos del directorio activo (sin subcarpetas).
2. **Exclusiones tempranas (RF2):** descartar archivos de **0 bytes**, **ocultos** o de **sistema** e incrementar `SkippedFilesCount`.
3. **Agrupación por tamaño:** agrupar los candidatos restantes por `Length` (en bytes). Los grupos de tamaño único se descartan sin leer su contenido.
4. **Hash SHA-256 en *streaming*:** solo para grupos con 2 o más archivos del mismo tamaño, abrir cada fichero con flujo (`FileStream`) y calcular su hash SHA-256 sin cargarlo entero en memoria. Agrupar por hash idéntico.
5. **Selección determinista (RF3):** en cada grupo de 2 o más archivos con el mismo hash, ordenar por `LastWriteTimeUtc` ascendente y, en caso de empate, por nombre de archivo (`StringComparer.OrdinalIgnoreCase`). El primero pasa a `KeptFile` y el resto a `DuplicatesToDelete`.

*Nota:* si durante el paso 4 un archivo falla al leerse (por ejemplo, bloqueado), se registra en `Issues` y se excluye de esa comparación sin abortar el resto del escaneo.

## 6. Flujo de ejecución

```mermaid
flowchart TD
    Start([Inicio]) --> ResolveDir["Resolver carpeta inicial (RF7)<br/>¿CWD == carpeta del ejecutable?"]
    ResolveDir -->|Sí: doble clic| HomeDir["Usar carpeta personal"]
    ResolveDir -->|No: terminal| CwdDir["Usar directorio actual"]
    HomeDir --> Menu["Mostrar menú principal<br/>y carpeta activa (RF6)"]
    CwdDir --> Menu

    Menu -->|Cambiar carpeta| ChangeDir["Validar y actualizar carpeta"]
    ChangeDir --> Menu
    Menu -->|Salir| Finish([Fin])
    Menu -->|Escanear duplicados| Scan["DuplicateDetector.Scan(carpeta)<br/>1. Excluir RF2 (0 B, ocultos, sistema)<br/>2. Agrupar por tamaño<br/>3. SHA-256 en streaming solo en empates<br/>4. Elegir copia a conservar (RF3)"]

    Scan --> HasGroups{"¿Hay grupos<br/>duplicados?"}
    HasGroups -->|No| NoDup["Mostrar aviso<br/>(y posibles incidencias)"]
    NoDup --> Menu
    HasGroups -->|Sí| DryRun["Mostrar simulación / dry-run (RF4)<br/>Nombre, fecha local, tamaño, espacio e incidencias"]
    DryRun --> Confirm{"¿Usuario confirma?"}
    Confirm -->|No / Cancelar| Cancel["Descartar ScanResult en memoria"]
    Cancel --> Menu
    Confirm -->|Sí| Clean["DuplicateCleaner.Delete(grupos)<br/>Borrar copias con try/catch por archivo"]
    Clean --> Summary["Mostrar resumen final (RF5)<br/>Borrados, bytes liberados e incidencias"]
    Summary --> Menu
```

## 7. Estrategia de gestión de errores (RNF2)

| Nivel | Qué protege | Comportamiento |
| :--- | :--- | :--- |
| **Nivel de carpeta** | Carpeta inexistente, ruta inválida o sin permisos al listar (`ConsoleMenu` al cambiar de carpeta y `DuplicateDetector` al iniciar `Scan`). | No rompe el programa; registra el motivo en `Issues` o muestra un aviso claro y vuelve al menú. |
| **Nivel de archivo (dentro del bucle)** | Archivo bloqueado por otro proceso, acceso denegado o borrado durante el escaneo/eliminación. | Se captura por archivo con `try/catch`, se añade un `FileIssue` con ruta y motivo legible, y el bucle continúa con el resto de archivos. |
| **Nivel global (`Program.cs`)** | Excepciones imprevistas o casos extremos fuera de alcance (desconexión de red, *symlinks* anómalos, etc.). | Muestra un mensaje limpio al usuario (sin volcar la traza técnica cruda) y evita cierres abruptos incomprensibles. |

## 8. Compromisos y limitaciones asumidas en v1.0

* **Modificación simultánea entre *dry-run* y borrado:** si un archivo cambia durante los segundos en que el usuario revisa el *dry-run*, no se re-calcula su hash antes de borrar para no duplicar el tiempo de E/S en ficheros grandes. Queda documentado como limitación conocida en [01-requirements.md](./01-requirements.md). Si el archivo fue eliminado mientras tanto, `DuplicateCleaner` lo captura como `FileIssue`.
* **Borrado permanente:** `DuplicateCleaner` elimina directamente del sistema de archivos (sin envío a Papelera). El *dry-run* obligatorio y la confirmación explícita (RF4) actúan como barrera de seguridad.
