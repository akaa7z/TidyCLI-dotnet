# 03 — Plan de implementación y pruebas (`TidyCLI-dotnet`)

> **Estado:** Borrador v1.0 (MVP)  
> **Tipo de pruebas:** Manuales sobre entorno controlado (sin carpeta `tests/` ni xUnit en v1.0)  
> **Referencias:** [01-requirements.md](./01-requirements.md) · [02-architecture.md](./02-architecture.md)

## 1. Estrategia y orden de implementación

Se implementa de abajo arriba (*bottom-up*), empezando por los archivos sin dependencias y verificando que el proyecto compila (`dotnet build`) antes de avanzar al siguiente paso:

1. **`src/Duplicates/DuplicateModels.cs`** — Estructuras `record` (`FileEntry`, `FileIssue`, `DuplicateGroup`, `ScanResult`, `DeleteResult`) y propiedades calculadas.
2. **`src/Duplicates/DuplicateDetector.cs`** — Enumeración de un solo nivel, exclusiones (RF2), agrupación por tamaño, SHA-256 en *streaming* y regla de conservación (RF3).
3. **`src/Duplicates/DuplicateCleaner.cs`** — Eliminación exclusiva de `DuplicatesToDelete` con `try/catch` por archivo y cálculo de `FreedBytes`.
4. **`src/Cli/ConsoleMenu.cs`** — Menú interactivo (RF6), cambio de carpeta, *dry-run* con nombre/fecha local/tamaño (RF4), cancelación y resumen final (RF5).
5. **`src/Program.cs`** — Detección de arranque dual (RF7), creación de dependencias y captura global de errores.
6. **Publicación `self-contained`** — Compilación del ejecutable para probar el arranque por doble clic y preparar la *release* en GitHub.

## 2. Entorno de pruebas manuales

Todas las pruebas se ejecutan **fuera del repositorio** en una carpeta temporal creada a propósito (por ejemplo, `TidyCLI-TestLab/` en el escritorio o en `Temp`), nunca directamente sobre carpetas reales del usuario hasta superar toda la batería.

**Material mínimo a preparar en `TidyCLI-TestLab/`:**
* Dos o más archivos de texto/imagen con contenido idéntico y distintas fechas de modificación (`foto_original.jpg`, `foto_copia.jpg`).
* Dos archivos con **exactamente el mismo tamaño en bytes** pero contenido distinto (ej. `a.txt` con `"AAAA"` y `b.txt` con `"BBBB"`).
* Dos archivos idénticos con la **misma fecha de modificación** (ej. `beta.txt` y `alfa.txt`).
* Una subcarpeta `sub/` con copias idénticas de archivos de la raíz.
* Dos archivos de **0 bytes** (`vacio1.txt`, `vacio2.txt`).
* Dos archivos idénticos marcados con atributo **oculto** y dos con atributo de **sistema** (en Windows, por ejemplo con `attrib +h` y `attrib +s`).
* Un archivo duplicado grande (varios cientos de MB o >1 GB) para comprobar el consumo bajo de RAM y la fluidez.
* Un archivo duplicado **bloqueado** por otro proceso durante la prueba de errores (por ejemplo, abierto en modo exclusivo desde otra terminal PowerShell o una app que impida lectura/borrado).

## 3. Batería de pruebas funcionales (caso normal)

| ID | Requisito | Escenario | Resultado esperado | Estado |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | RF6 | Abrir la aplicación. | Muestra la carpeta activa y el menú sin lanzar ningún escaneo automático. | `[ ]` |
| **TC-02** | RF1, RF3 | Escanear carpeta con 2+ copias idénticas de distinta fecha de modificación. | Detecta el grupo, marca la copia más antigua en `KeptFile` y las más recientes en `DuplicatesToDelete`. | `[ ]` |
| **TC-03** | RF4 | Revisar pantalla de simulación (*dry-run*). | Muestra nombre de fichero, fecha local, tamaño, total a liberar e incidencias antes de tocar el disco. No borra nada hasta confirmar. | `[ ]` |
| **TC-04** | RF4 | Responder **cancelar / no** en el *dry-run*. | No se elimina ningún archivo, se descarta el resultado en memoria y vuelve limpio al menú principal. | `[ ]` |
| **TC-05** | RF5 | Confirmar borrado en el *dry-run*. | Elimina únicamente `DuplicatesToDelete`, conserva `KeptFile` y muestra el resumen correcto (cantidad borrada, bytes liberados e incidencias). | `[ ]` |
| **TC-06** | RF6 | Cambiar de carpeta activa a una ruta válida y volver a escanear. | Actualiza la cabecera con la nueva ruta y escanea únicamente ese directorio. | `[ ]` |
| **TC-07** | RF7 | Ejecutar el binario desde la terminal estando dentro de otra carpeta (ej. `TidyCLI-TestLab/`). | Arranca usando el directorio actual de la terminal (`CWD`). | `[ ]` |
| **TC-08** | RF7 | Abrir el ejecutable `self-contained` con **doble clic** desde el explorador de archivos. | Detecta `CWD == carpeta del ejecutable` y arranca en la carpeta personal del usuario. | `[ ]` |

## 4. Casos límite y pruebas de seguridad ("trampa")

| ID | Área | Escenario límite | Resultado esperado | Estado |
| :--- | :--- | :--- | :--- | :--- |
| **EC-01** | RF1 | Copia idéntica guardada dentro de una subcarpeta (`sub/`). | No entra en `sub/` ni detecta ni borra los archivos interiores. | `[ ]` |
| **EC-02** | RNF1 | Dos archivos con el **mismo tamaño exacto** pero contenido distinto (`"AAAA"` vs `"BBBB"`). | Se agrupan por tamaño, se calcula el hash SHA-256, se descartan como diferentes y **no** se propone borrar ninguno. | `[ ]` |
| **EC-03** | RF3 | Dos copias idénticas con la **misma fecha de modificación** (`beta.txt` y `alfa.txt`). | Desempate determinista por orden alfabético (sin distinguir mayúsculas/minúsculas): conserva `alfa.txt` y marca `beta.txt`. | `[ ]` |
| **EC-04** | RF2 | Dos archivos vacíos de **0 bytes** (`vacio1.txt`, `vacio2.txt`). | Ambos se ignoran y suman al contador de ignorados (`SkippedFilesCount`). Nunca aparecen en el *dry-run*. | `[ ]` |
| **EC-05** | RF2 | Pares de archivos idénticos marcados como **ocultos** o de **sistema**. | Se ignoran por completo, suman en `SkippedFilesCount` y permanecen intactos. | `[ ]` |
| **EC-06** | RF4 | Carpeta vacía o sin archivos duplicados. | Avisa de que no hay duplicados (mostrando incidencias si las hubo) y **no** pide confirmación de borrado. | `[ ]` |
| **EC-07** | RNF2 | Archivo **bloqueado / sin permisos** durante el escaneo (`DuplicateDetector`). | Se registra en `Issues` con ruta y motivo legible; el resto de archivos se siguen escaneando con normalidad. | `[ ]` |
| **EC-08** | RNF2 | Archivo **bloqueado o eliminado externamente** entre el *dry-run* y la confirmación (`DuplicateCleaner`). | Se captura en `Issues`, no suma en `DeletedFilesCount` ni `FreedBytes`, y los demás duplicados del lote sí se procesan. | `[ ]` |
| **EC-09** | RNF2 | Introducir una ruta inexistente o sin permisos en «Cambiar carpeta». | Muestra un aviso claro sin cerrar la app ni volcar trazas técnicas y mantiene la carpeta anterior. | `[ ]` |
| **EC-10** | RNF1 | Carpeta con archivos grandes (cientos de MB / >1 GB), tanto de distinto tamaño como duplicados. | Los de tamaño único no se leen; los de igual tamaño se hashean en *streaming* con uso de RAM bajo y estable. | `[ ]` |
| **EC-11** | RF4 / RNF3 | Confirmar borrado con un archivo marcado tras un primer borrado; volver a escanear la misma carpeta. | El segundo escaneo muestra 0 duplicados y conserva intactos todos los `KeptFile`. | `[ ]` |
| **EC-12** | RNF5 | Ejecutar el `.exe` `self-contained` en un entorno o comprobando que no pide instalar el runtime de .NET 11. | Arranca y completa `TC-01`–`TC-05` correctamente. | `[ ]` |

## 5. Pruebas de regresión y criterio de salida (`Definition of Done`)

* Cada corrección posterior a un fallo detectado obliga a repetir los casos afectados y los críticos de seguridad (`EC-02`, `EC-03`, `EC-04`, `EC-05`, `TC-04`).
* La versión **`v1.0.0`** se considera lista para publicar en GitHub Releases cuando:
  1. Todos los casos de las secciones 3 y 4 estén marcados como superados (`[x]`), especialmente RF2, RF3, RF4 y RNF2.
  2. La compilación final (`dotnet build -c Release`) no tenga errores.
  3. El `README.md` de la raíz refleje el uso real y enlace a la documentación en `docs/`.