namespace OTApi.Models
{
    public class QuestionModelWAnswers
    {
        public required Guid Id { get; set; } = Guid.NewGuid();

        public required string SelectedAnswer { get; set; } = string.Empty;

        public bool? IsCorrect { get; set; } = false;
    }
}
