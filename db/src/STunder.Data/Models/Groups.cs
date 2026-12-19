namespace STunder.Data.Models;

public class Group
{
    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public int? MessageId { get; set; }
    public bool IsOnline { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsHidden { get; set; }
    public bool IsPersonal { get; set; }

    public List<GroupMember> Members { get; set; } = new();
    public Chat? Chat { get; set; }
}