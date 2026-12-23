namespace STunder.Data.Models;

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public bool Type { get; set; }
    public string Payload { get; set; } = "{}";
    public bool IsRead { get; set; }                    // прочитано или нет (для точки на колокольчике)
    public DateTime CreatedAt { get; set; }             // когда пришло уведомление
}