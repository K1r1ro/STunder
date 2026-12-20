namespace STunder.Data.Models;

public class Message
{
    public int Id { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public int SenderId { get; set; }
    public User Sender { get; set; } = null!;

    public string Text { get; set; } = string.Empty;
}