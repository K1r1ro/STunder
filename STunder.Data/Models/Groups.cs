namespace STunder.Data.Models;

public class Group
{
    public int Id { get; set; }
    public int QuestionnaireId { get; set; }
    public Questionnaire Questionnaire { get; set; } = null!;

    public string Type { get; set; } = "group"; 
    public string Title { get; set; } = string.Empty;
    public int? LastMessageId { get; set; }

    public bool IsOnline { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsHidden { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<GroupMember> Members { get; set; } = new();
    public List<Message> Messages { get; set; } = new();
}