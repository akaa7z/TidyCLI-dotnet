# 01 — Requisits y alcance (`TidyCLI-dotnet`)

> **Estado:** Borrador v1.0 (MVP)  
> **Origen:** Reconstrucción desde cero del prototipo `TidyCLI` desarrollado en hackday, orientada a arquitectura limpia, seguridad de datos y mantenibilidad.

## 1. Objetivo

Desarrollar una utilidad de línea de comandos (CLI) multiplataforma en C#/.NET para **detectar y eliminar archivos duplicados de forma segura**, priorizando la protección de los datos del usuario, el control de errores habituales y una base extensible para futuras funciones de limpieza.

## 2. Alcance del MVP (`v1.0`)

### 2.1 Requisitos funcionales (RF)

| ID | Requisito | Descripción |
| :--- | :--- | :--- |
| **RF1** | Escaneo de un solo directorio | Buscar archivos duplicados por contenido únicamente en el primer nivel de la carpeta activa (sin recursión en subcarpetas). |
| **RF2** | Exclusiones de seguridad | Ignorar archivos de **0 bytes**, archivos **ocultos** y archivos de **sistema**. |
| **RF3** | Conservación determinista | De cada grupo de duplicados idénticos, conservar la copia con la **fecha de modificación más antigua**. En caso de empate, conservar la primera por **orden alfabético**. |
| **RF4** | Simulación obligatoria (*dry-run*) | Antes de modificar el disco, mostrar qué archivo se conservará, qué duplicados se eliminarán y cuánto espacio se liberará. El usuario debe **confirmar** o **cancelar** explícitamente. |
| **RF5** | Eliminación controlada y resumen | Si el usuario confirma, eliminar permanentemente los duplicados y mostrar un resumen de archivos borrados, espacio liberado e incidencias (sin permisos, bloqueados o desaparecidos) sin interrumpir el proceso. |
| **RF6** | Menú interactivo | Mostrar siempre la carpeta activa y ofrecer opciones para escanear, cambiar de carpeta o salir. **Nunca** ejecutar un escaneo automático al abrir el programa. |
| **RF7** | Arranque dual | Permitir dos formas de uso:<br>• **Desde terminal (`tidycli`):** arrancar en el directorio actual de la terminal.<br>• **Como ejecutable (doble clic):** arrancar en la carpeta personal del usuario.<br>*Criterio de detección:* si el directorio de trabajo actual coincide con la carpeta del ejecutable, se asume doble clic y se usa la carpeta personal; si difieren, se mantiene la carpeta de la terminal. |

### 2.2 Requisitos no funcionales (RNF)

* **RNF1 — Rendimiento multiuso y memoria contenida:** Funcionar de forma fluida tanto con decenas de archivos como con miles de ficheros o archivos de varios GB (por ejemplo, *Descargas*, *Escritorio* o *Fotos*). Descartar primero por tamaño antes de leer contenido y calcular el hash en flujo (*streaming*) para mantener el consumo de RAM bajo y constante.
* **RNF2 — Robustez ante errores reales:** Un fallo con un archivo concreto (bloqueado por otra aplicación, acceso denegado, ruta inválida o borrado durante el escaneo) no debe cerrar el programa ni mostrar trazas técnicas crudas al usuario final.
* **RNF3 — Seguridad de los datos:** Ninguna eliminación puede ocurrir sin simulación previa ni confirmación del usuario. Nunca se tocan archivos de 0 bytes, ocultos ni de sistema.
* **RNF4 — Extensibilidad:** Separar la estructura del menú y la gestión de utilidades de la lógica concreta de duplicados para poder incorporar nuevas herramientas en el futuro sin reescribir lo existente.
* **RNF5 — Plataforma y distribución:** Desarrollado en **.NET 11 (`net11.0`, STS)** con el SDK `11.0.101`. Debe poder publicarse como ejecutable autocontenido (`self-contained`) en GitHub Releases para usuarios que no tengan .NET instalado.

## 3. Fuera de alcance (`v1.0`)

* Búsqueda recursiva en subcarpetas.
* Otras herramientas de limpieza (ordenar por extensión, eliminar carpetas vacías, etc.).
* Envío a la Papelera de reciclaje (el borrado confirmado es permanente).
* Comparación o borrado de archivos de 0 bytes, ocultos o de sistema.
* Optimizaciones avanzadas pospuestas a `v1.1+` (hash parcial previo, paralelismo, barra de progreso con porcentaje/ETA o salida enriquecida con colores).

## 4. Limitaciones conocidas asumidas para `v1.0`

Los siguientes casos extremos poco frecuentes no tienen soporte específico en el MVP. Si llegaran a ocurrir, el programa deberá capturarlos de forma controlada y mostrar un mensaje claro:

* Enlaces simbólicos (*symlinks* / *junctions*).
* Desconexión repentina de una unidad de red durante el escaneo o el borrado.
* Caracteres especiales que no represente correctamente una terminal antigua.
* Modificación simultánea del mismo archivo por parte de otro proceso mientras se analiza.

## 5. Criterio de terminado (`Definition of Done`)

La versión `v1.0.0` se considerará lista para publicar cuando:

1. No exista ningún fallo conocido en los requisitos críticos de seguridad de datos (RF2, RF3, RF4) ni en errores habituales de disco (RNF2).
2. Se superen todas las pruebas definidas en `03-test-plan.md`.
