namespace Atelier.Models;

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Name { get; set; } = "";
    public string? AvatarColor { get; set; }
    public byte[]? AvatarBlob { get; set; }
}