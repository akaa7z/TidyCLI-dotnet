namespace TidyCLI.Duplicates;

public class DuplicateCleaner
{
    public DeleteResult Delete(IReadOnlyList<DuplicateGroup> groups)
    {
        int deletedFilesCount = 0;
        long freedBytes = 0;
        List<FileIssue> issues = new List<FileIssue>();

        foreach (DuplicateGroup group in groups)
        {
            foreach (FileEntry file in group.DuplicatesToDelete)
            {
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