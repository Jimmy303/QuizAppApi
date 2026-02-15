using System.Text.Json.Serialization;

namespace OTApi.Models
{
    public class RawQuestionModel
    {
        public required string Type { get; set; } = string.Empty;
        public required string Difficulty { get; set; } = string.Empty;
        public required string Category { get; set; } = string.Empty;
        public required string Question { get; set; } = string.Empty;

        [JsonPropertyName("correct_answer")]
        public required string CorrectAnswer { get; set; } = string.Empty;
        [JsonPropertyName("incorrect_answers")]
        public required List<string> IncorrectAnswers { get; set; } = [];
    }
}
