namespace TidyCLI.Duplicates;

public record FileEntry(string FullPath, DateTime LastWriteTimeUtc);
public record FileIssue(string FilePath, string Reason);
public record DuplicateGroup(FileEntry KeptFile, IReadOnlyList<FileEntry> DuplicatesToDelete, long FileSizeBytes);
public record ScanResult(IReadOnlyList<DuplicateGroup> Groups, IReadOnlyList<FileIssue> Issues, int ScannedFilesCount, int SkippedFilesCount)
{
    public int TotalDuplicateFilesCount => Groups.Sum(g => g.DuplicatesToDelete.Count);
    public long TotalReclaimableBytes => Groups.Sum(g => g.DuplicatesToDelete.Count * g.FileSizeBytes);
}
public record DeleteResult(int DeletedFilesCount, long FreedBytes, IReadOnlyList<FileIssue> Issues);