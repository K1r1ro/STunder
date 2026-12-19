namespace STunder.Data.Models;

public class User
{
    public int Id { get; set; }
    public int UserJournalId { get; set; }
    public bool RoleUser { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public bool IsOnline { get; set; }
    public string Group { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string Cohort { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public int Age { get; set; }
    public bool Gender { get; set; }
    public string Branch { get; set; } = string.Empty;
    public string? Description { get; set; }

    public List<UserTag> UserTags { get; set; } = new();
    public List<Project> Projects { get; set; } = new();
    public List<GroupMember> Memberships { get; set; } = new();
    public List<Message> Messages { get; set; } = new();
    public List<Notification> Notifications { get; set; } = new();
}