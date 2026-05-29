namespace WebApplication1.Domains;

public class Memory
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid ClientGeneratedId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string Emoji { get; set; } = string.Empty;

    public DateTime UserCreatedAt { get; set; }

    public DateTime ServerCreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Media> MediaFiles { get; set; } = new List<Media>();
}
