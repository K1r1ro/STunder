namespace STunder.Data.Models;

public class Chat
{
    public int Id { get; set; }

    public int GroupId { get; set; }
    public Group Group { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public bool IsDeleted { get; set; }
    public int? LastMessageId { get; set; }

    public List<Message> Messages { get; set; } = new();
}