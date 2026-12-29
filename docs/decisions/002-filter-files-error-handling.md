# ADR 002 — Manejo de errores en dos niveles en `FilterFiles`

- **Fecha:** 2026-12-29
- **Estado:** Aceptada

## Contexto
Al listar y filtrar los archivos en `DuplicateDetector.FilterFiles`, pueden darse dos fallos distintos: que no se pueda abrir o recorrer la carpeta (`directoryPath`), o que falle la lectura de metadatos (`Length`, `Attributes`) de un archivo concreto durante el `foreach`. Con un único `try/catch` rodeando todo el bucle, un fallo en un solo archivo corta el recorrido completo, descarta el resto de la carpeta y registra `directoryPath` en `issues` en lugar del archivo afectado.

Además, capturar un `Exception` genérico silenciaría bugs de programación (como `NullReferenceException` o `ArgumentNullException`) y errores críticos del proceso, camuflándolos como fallos de disco.

## Decisión
Usar **dos bloques `try/catch` anidados** dentro de `FilterFiles`:
- **Nivel externo:** envuelve el `foreach` sobre `directory.EnumerateFiles()` y registra `directoryPath` en `issues` si falla el acceso o recorrido del directorio.
- **Nivel interno:** envuelve la lectura de `f.Length` y `f.Attributes` dentro del bucle y registra `f.FullName` en `issues`, permitiendo que el escaneo continúe con el siguiente archivo.

En ambos niveles se capturan únicamente **`UnauthorizedAccessException`** e **`IOException`** (que ya agrupa `DirectoryNotFoundException`, `FileNotFoundException` y `PathTooLongException`, entre otras). Los fallos inesperados se dejan propagar hasta la capa superior (`Program.cs`).

## Consecuencias
- **Positivas:** El escaneo no se detiene si falla un único archivo al consultar sus metadatos, el informe en `issues` apunta con precisión al archivo o directorio culpable y no se ocultan errores de programación bajo `catch (Exception)`.
- **Negativas / Riesgos:** Aumenta el anidamiento del método y se duplica la pareja de `catch`. Además, en .NET moderno `EnumerateFiles()` suele precargar los metadatos al enumerar, por lo que el caso interno es poco frecuente; y si falla el propio iterador al pedir la siguiente entrada al sistema operativo, el error salta al `catch` externo y corta el bucle.
- **Mitigación:** Mantener los bloques de `catch` breves y uniformes para no perder legibilidad. Si más adelante el método crece o se añade recursividad, el bloque interno puede extraerse a un método auxiliar privado (o gestionar `MoveNext()` manualmente si se necesitara aislar también errores del iterador) y validarse con `docs/03-test-plan.md`.
