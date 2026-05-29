namespace WebApplication1.Domains;

public class CodesTable
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Thing { get; set; } = string.Empty;
    public DateTime ExpiryDateTime { get; set; }
}
