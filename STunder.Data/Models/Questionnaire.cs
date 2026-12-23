namespace STunder.Data.Models;

public class Questionnaire
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public User Owner { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = "open"; // open / closed
    public bool IsDeleted { get; set; }           // мягкое удаление анкеты
    public DateTime? Deadline { get; set; }
    public string? EventName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<QuestionnaireTag> QuestionnaireTags { get; set; } = new();
    public List<Group> Groups { get; set; } = new();
    public List<Response> Responses { get; set; } = new();
}