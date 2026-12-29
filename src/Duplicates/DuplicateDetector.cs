using System.Security.Cryptography;

namespace TidyCLI.Duplicates;

public class DuplicateDetector
{
    public ScanResult Scan(string directoryPath)
    {
        List<DuplicateGroup> duplicateGroups = new List<DuplicateGroup>();
        List<FileInfo> files = new List<FileInfo>();
        List<FileIssue> issues = new List<FileIssue>();
        int skippedFiles = 0;

        FilterFiles(directoryPath, files, ref skippedFiles);

        var sizeGroups = files.GroupBy(f => f.Length).Where(g => g.Count() > 1);
        foreach (var group in sizeGroups)
        {
            Dictionary<string, List<FileInfo>> hashGroups = GroupByHash(group);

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

    private static void FilterFiles(string directoryPath, List<FileInfo> files, ref int skippedFiles)
    {
        DirectoryInfo directory = new DirectoryInfo(directoryPath);
        foreach (FileInfo f in directory.EnumerateFiles())
        {
            if (f.Length == 0 ||
                f.Attributes.HasFlag(FileAttributes.Hidden) ||
                f.Attributes.HasFlag(FileAttributes.System))
            {
                skippedFiles++;
            }
            else
            {
                files.Add(f);
            }
        }
    }

    private static Dictionary<string, List<FileInfo>> GroupByHash(IEnumerable<FileInfo> sizeGroup)
    {
        Dictionary<string, List<FileInfo>> hashGroups = new Dictionary<string, List<FileInfo>>();
            foreach (FileInfo file in sizeGroup)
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
        
        return hashGroups;
    }

    private static string ComputeSha256(string filePath)
    {
        using FileStream fileStream = File.OpenRead(filePath);
        var hash = SHA256.HashData(fileStream);

        return Convert.ToHexString(hash);
    }

    private static DuplicateGroup BuildDuplicateGroup(List<FileInfo> hashGroup)
    {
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