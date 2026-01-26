namespace SpecSync.Domain.Entities;

public class Document
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public List<DocumentChunk> Chunks { get; set; } = new();
}
