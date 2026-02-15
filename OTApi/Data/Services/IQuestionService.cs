using OTApi.Models;

namespace OTApi.Data.Services
{
    public interface IQuestionService
    {
        Task<List<QuestionModel>> GetQuestionsAsync(int amount, int? category, string? difficulty, string? type, string? encode);
        List<QuestionModel> GetResults(List<QuestionModel> answers);
    }
}
