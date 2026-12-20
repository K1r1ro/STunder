namespace STunder.Data.Models;

public class Response
{
    public int Id { get; set; }
    public int QuestionnaireId { get; set; }
    public int CandidateId { get; set; }
    public string Status { get; set; } = "pending"; 
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
    public int? GroupId { get; set; } 

    public Questionnaire Questionnaire { get; set; } = null!;
    public User Candidate { get; set; } = null!;
    public Group? PersonalGroup { get; set; }
}