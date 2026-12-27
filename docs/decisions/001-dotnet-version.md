# ADR 001 — Elección de .NET 11 como plataforma objetivo

- **Fecha:** 2026-12-27
- **Estado:** Aceptada

## Contexto
`TidyCLI-dotnet` es una utilidad CLI local que se reconstruye desde cero buscando mejor rendimiento y mantenimiento moderno respecto a .NET Framework 4.8. En el equipo de desarrollo están instalados los SDK `9.0.318` y `11.0.101`, mientras que `.NET 10` (LTS) requeriría instalación adicional.

## Decisión
Utilizar **`.NET 11` (`net11.0`)** como `TargetFramework` del proyecto.

## Consecuencias
- **Positivas:** Se aprovecha directamente el SDK más reciente ya instalado sin configuración adicional y se accede a las mejoras actuales del ecosistema .NET. Publicando en modo `self-contained` en GitHub Releases, el ejecutable funciona aunque el usuario final no tenga .NET instalado ni aunque el soporte STS finalice.
- **Negativas / Riesgos:** Al ser una versión STS (*Standard-Term Support*), recibe actualizaciones durante un periodo más corto que una versión LTS.
- **Mitigación:** Al ser una app de consola sin dependencias complejas, migrar más adelante a una futura LTS se limita a cambiar el `TargetFramework` en el `.csproj`, recompilar y pasar `docs/03-test-plan.md`.