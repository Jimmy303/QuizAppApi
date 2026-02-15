using System.Text.Json.Serialization;

namespace OTApi.Models
{
    public class QuestionModel
    {
        public required Guid Id { get; set; } = Guid.NewGuid();
        public required string Type { get; set; } = string.Empty;
        public required string Difficulty { get; set; } = string.Empty;
        public required string Category { get; set; } = string.Empty;
        public required string Question { get; set; } = string.Empty;
        public required List<string> Answers { get; set; } = [];
        public string? SelectedAnswer { get; set; }
        public bool IsCorrect { get; set; }
    }
}
 