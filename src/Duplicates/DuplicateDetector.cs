using System.Security.Cryptography;

namespace TidyCLI.Duplicates;

/// <summary>
/// Detecta archivos duplicados en un directorio comparando tamaño y hash SHA-256.
/// Solo analiza el directorio indicado, sin recorrer subdirectorios.
/// </summary>
public class DuplicateDetector
{
    /// <summary>
    /// Escanea el directorio indicado y agrupa los archivos duplicados encontrados.
    /// </summary>
    /// <param name="directoryPath">Ruta del directorio que se va a analizar.</param>
    /// <returns>
    /// ScanResult con los grupos de duplicados, las incidencias de acceso o lectura,
    /// el total de archivos candidatos y el número de archivos omitidos.
    /// </returns>
    /// <remarks>
    /// Omite archivos vacíos, ocultos y de sistema.
    /// Los fallos de tipo <see cref="UnauthorizedAccessException"/> e <see cref="IOException"/> se registran
    /// en las incidencias del resultado en lugar de detener el escaneo; el resto de excepciones se propagan.
    /// </remarks>
    public ScanResult Scan(string directoryPath)
    {
        List<DuplicateGroup> duplicateGroups = new List<DuplicateGroup>();
        List<FileInfo> files = new List<FileInfo>();
        List<FileIssue> issues = new List<FileIssue>();
        int skippedFiles = 0;

        FilterFiles(directoryPath, files, ref skippedFiles, issues);

        // Agrupar primero por tamaño evita leer y calcular SHA-256 de archivos únicos.
        var sizeGroups = files.GroupBy(f => f.Length).Where(g => g.Count() > 1);
        foreach (var group in sizeGroups)
        {
            Dictionary<string, List<FileInfo>> hashGroups = GroupByHash(group, issues);

            foreach (List<FileInfo> hashGroup in hashGroups.Values)
            {
                if (hashGroup.Count > 1)
                {
                    duplicateGroups.Add(BuildDuplicateGroup(hashGroup));
                }
            }
        }

        return new ScanResult(duplicateGroups, issues, files.Count, skippedFiles);
    }

    /// <summary>
    /// Recorre solo el directorio indicado (sin subdirectorios) y separa los archivos válidos
    /// de los omitidos (0 bytes, ocultos o de sistema).
    /// Si falla el acceso al directorio registra su ruta y detiene el recorrido; si falla la
    /// lectura de metadatos de un archivo concreto, registra la ruta del archivo (sin sumarlo
    /// a omitidos) y continúa. Solo captura <see cref="UnauthorizedAccessException"/> y
    /// <see cref="IOException"/> (ver ADR 002).
    /// </summary>
    private static void FilterFiles(string directoryPath, List<FileInfo> files, ref int skippedFiles, List<FileIssue> issues)
    {
        DirectoryInfo directory = new DirectoryInfo(directoryPath);
        try
        {
            foreach (FileInfo file in directory.EnumerateFiles())
            {
                // Aísla el fallo de un archivo concreto sin detener el recorrido de la carpeta (ADR 002).
                try
                {
                    if (file.Length == 0 ||
                        file.Attributes.HasFlag(FileAttributes.Hidden) ||
                        file.Attributes.HasFlag(FileAttributes.System))
                    {
                        skippedFiles++;
                    }
                    else
                    {
                        files.Add(file);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    issues.Add(new FileIssue(file.FullName, ex.Message));
                }
                catch (IOException ex)
                {
                    issues.Add(new FileIssue(file.FullName, ex.Message));
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            issues.Add(new FileIssue(directoryPath, ex.Message));
        }
        catch (IOException ex)
        {
            issues.Add(new FileIssue(directoryPath, ex.Message));
        }
    }

    /// <summary>
    /// Calcula el hash SHA-256 de los archivos de un grupo del mismo tamaño y los agrupa por hash.
    /// Si un archivo falla al abrirse o leerse (por permisos, bloqueo u otro error de E/S),
    /// captura <see cref="UnauthorizedAccessException"/> e <see cref="IOException"/>,
    /// registra la incidencia con la ruta del archivo y continúa con el resto del grupo.
    /// </summary>
    private static Dictionary<string, List<FileInfo>> GroupByHash(IEnumerable<FileInfo> sizeGroup, List<FileIssue> issues)
    {
        Dictionary<string, List<FileInfo>> hashGroups = new Dictionary<string, List<FileInfo>>();
        foreach (FileInfo file in sizeGroup)
        {
            try
            {
                string hash = ComputeSha256(file.FullName);
                if (hashGroups.ContainsKey(hash))
                {
                    hashGroups[hash].Add(file);
                }
                else
                {
                    hashGroups[hash] = new List<FileInfo> { file };
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                issues.Add(new FileIssue(file.FullName, ex.Message));
            }
            catch (IOException ex)
            {
                issues.Add(new FileIssue(file.FullName, ex.Message));
            }
        }

        return hashGroups;
    }

    /// <summary>
    /// Calcula el hash SHA-256 de un archivo y lo devuelve en hexadecimal (mayúsculas).
    /// </summary>
    private static string ComputeSha256(string filePath)
    {
        using FileStream fileStream = File.OpenRead(filePath);
        var hash = SHA256.HashData(fileStream);

        return Convert.ToHexString(hash);
    }

    /// <summary>
    /// Construye un grupo de duplicados a partir de archivos con el mismo tamaño y hash.
    /// Conserva el archivo con la fecha de modificación UTC más antigua y, en caso de empate,
    /// el primero por nombre (sin distinguir mayúsculas y minúsculas); el resto quedan como
    /// duplicados.
    /// </summary>
    private static DuplicateGroup BuildDuplicateGroup(List<FileInfo> hashGroup)
    {
        // UTC evita desfases por cambios de hora, OrdinalIgnoreCase mantiene el desempate consistente.
        var ordered = hashGroup
            .OrderBy(f => f.LastWriteTimeUtc)
            .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        FileInfo first = ordered[0];
        FileEntry keptFile = new FileEntry(first.FullName, first.LastWriteTimeUtc);
        List<FileEntry> duplicatesToDelete = ordered
            .Skip(1)
            .Select(f => new FileEntry(f.FullName, f.LastWriteTimeUtc))
            .ToList();

        return new DuplicateGroup(keptFile, duplicatesToDelete, first.Length);
    }
}