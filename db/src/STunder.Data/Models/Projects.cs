namespace STunder.Data.Models;

public class Project
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User Owner { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? Code { get; set; }
    public DateTime Deadline { get; set; }
    public string? Event { get; set; }

    public List<ProjectTag> ProjectTags { get; set; } = new();
    public List<Group> Groups { get; set; } = new();
}