namespace WebApplication1.Domains;

public class Media
{
    public Guid Id { get; set; }

    public Guid MemoryId { get; set; }

    public byte[] ImageData { get; set; } = Array.Empty<byte>();

    public Memory Memory { get; set; } = null!;
}
