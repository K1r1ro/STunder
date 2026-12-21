namespace STunder.Data.Models;

public class Tag
{
    public int Id { get; set; }
    public string NameTag { get; set; } = string.Empty;

    public List<UserTag> UserTags { get; set; } = new();
    public List<QuestionnaireTag> QuestionnaireTags { get; set; } = new();
}