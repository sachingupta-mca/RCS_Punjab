using System.IO;

namespace RcsPunjabCoperateSociety.Configurations;

public class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    public string DocumentsRoot { get; set; } = Path.Combine("uploads", "documents");
    public string WorkflowFilesRoot { get; set; } = Path.Combine("uploads", "workflow-forwarded");
}
