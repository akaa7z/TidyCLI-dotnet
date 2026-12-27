# TidyCLI (`TidyCLI-dotnet`)

Aplicación de consola en **.NET 11** para detectar y eliminar archivos duplicados en un directorio, con simulación previa (*dry-run*) y confirmación antes de borrar.

> **Estado:** En desarrollo (MVP v1.0)

## Qué hace (v1.0)

* Escanea únicamente los archivos del directorio activo (sin subcarpetas).
* Ignora archivos de 0 bytes, ocultos o de sistema.
* Agrupa primero por tamaño y solo calcula hash SHA-256 en *streaming* cuando hay coincidencias.
* Conserva la copia más antigua según fecha de modificación (desempate por orden alfabético).
* Muestra un *dry-run* con los archivos afectados antes de eliminar nada.

## Estructura del repositorio

* `src/`: código fuente en C# (`.NET 11`), separado en `Cli/` y `Duplicates/`.
* `docs/`: documentación técnica del proyecto.

## Documentación

* [Requisitos del MVP](./docs/01-requirements.md)
* [Arquitectura y diseño técnico](./docs/02-architecture.md)
* [Plan de implementación y pruebas](./docs/03-test-plan.md)
* [ADR 001 — Elección de .NET 11](./docs/decisions/001-dotnet-version.md)

## Licencia

Consulta [LICENSE](./LICENSE).