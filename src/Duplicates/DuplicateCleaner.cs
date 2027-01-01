namespace TidyCLI.Duplicates;

/// <summary>
/// Elimina únicamente los archivos marcados en DuplicatesToDelete,
/// sin tocar el archivo conservado en KeptFile.
/// </summary>
public class DuplicateCleaner
{
    /// <summary>
    /// Elimina los archivos duplicados especificados en DuplicatesToDelete.
    /// </summary>
    /// <param name="groups">Colección de grupos de duplicados.</param>
    /// <returns>
    /// DeleteResult con el contador de archivos eliminados, bytes liberados y la lista de incidencias.
    /// </returns>
    /// <remarks>
    /// Si un archivo no existe o no es accesible antes del borrado, se registra en incidencias sin sumarlo a los contadores.
    /// Los fallos de tipo <see cref="UnauthorizedAccessException"/> e <see cref="IOException"/> se registran
    /// en las incidencias del resultado en lugar de detener el borrado; el resto de excepciones se propagan.
    /// </remarks>
    public DeleteResult Delete(IReadOnlyList<DuplicateGroup> groups)
    {
        int deletedFilesCount = 0;
        long freedBytes = 0;
        List<FileIssue> issues = new List<FileIssue>();

        foreach (DuplicateGroup group in groups)
        {
            foreach (FileEntry file in group.DuplicatesToDelete)
            {
                // En .NET, File.Delete no lanza excepción si el archivo ya no existe;
                // comprobarlo antes evita sumar archivos y bytes que no se han borrado.
                if (File.Exists(file.FullPath))
                {
                    try
                    {
                        File.Delete(file.FullPath);
                        deletedFilesCount++;
                        freedBytes += group.FileSizeBytes;
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        issues.Add(new FileIssue(file.FullPath, ex.Message));
                    }
                    catch (IOException ex)
                    {
                        issues.Add(new FileIssue(file.FullPath, ex.Message));
                    }
                }
                else
                {
                    issues.Add(new FileIssue(file.FullPath, "El archivo no existe o no es accesible."));
                }
            }
        }

        return new DeleteResult(deletedFilesCount, freedBytes, issues);
    }
}