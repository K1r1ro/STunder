namespace STunder.Data.Models;

public class QuestionnaireTag
{
    public int QuestionnaireId { get; set; }
    public Questionnaire Questionnaire { get; set; } = null!;

    public int TagId { get; set; }
    public Tag Tag { get; set; } = null!;
}