namespace WebApplication1.Domains;

public class MemoryImage
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public byte[] ImageData { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = string.Empty;
}
