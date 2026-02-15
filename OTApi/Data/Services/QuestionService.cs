using Microsoft.Extensions.Validation;
using OTApi.Models;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OTApi.Data.Services
{
    public class QuestionService(HttpClient httpClient) : IQuestionService
    {
        private readonly HttpClient _httpClient = httpClient;

        public async Task<List<QuestionModel>> GetQuestionsAsync(int amount, int? category = 0, string? difficulty = "", string? type= "", string? encode = "")
        {
            var queryParams = new List<string>
            {
                $"?amount={amount}"
            };
            if (category.HasValue && category.Value > 0)
                queryParams.Add($"category={category.Value}");
            if (!string.IsNullOrEmpty(difficulty))
                queryParams.Add($"difficulty={difficulty}");
            if (!string.IsNullOrEmpty(type))
                queryParams.Add($"type={type}");
            if (!string.IsNullOrEmpty(encode))
                queryParams.Add($"encode={encode}");
                
            var queryString = string.Join("&", queryParams);

            using var responseMessage = await _httpClient.GetAsync(queryString);

            if (!responseMessage.IsSuccessStatusCode)
                return [];

            if (responseMessage.Content.Headers.ContentLength == 0)
                return [];

            var response = await responseMessage.Content
                .ReadFromJsonAsync<OTDBResponse>();

            if (response == null)
                return [];

            var questionModels = new List<QuestionModel>();
            var questionModelWAnswersDict = new Dictionary<string, string>();

            foreach (var question in response.Results)
            {
                var guid = GenerateSeededGuid(question.Question);
                var questionModel = new QuestionModel
                {
                    Id = guid,
                    Type = question.Type,
                    Difficulty = question.Difficulty,
                    Category = question.Category,
                    Question = question.Question,
                    Answers = [.. question.IncorrectAnswers, question.CorrectAnswer]
                };
                questionModels.Add(questionModel);
                questionModelWAnswersDict.Add(guid.ToString(), question.CorrectAnswer);
            }

            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var path = string.IsNullOrWhiteSpace(encode)
                    ? Path.Combine(baseDir, "questions.json")
                    : Path.Combine(baseDir, encode, "questions.json");

                var existingDict = new Dictionary<string, string>();

                if (File.Exists(path))
                {
                    var existingJson = File.ReadAllText(path);
                    existingDict = string.IsNullOrWhiteSpace(existingJson)
                        ? []
                        : (JsonSerializer.Deserialize<Dictionary<string, string>>(existingJson)
                           ?? []);
                }

                foreach (var kvp in questionModelWAnswersDict)
                {
                    if (!existingDict.ContainsKey(kvp.Key))
                    {
                        existingDict.Add(kvp.Key, kvp.Value);
                    }
                }

                var json = JsonSerializer.Serialize(existingDict);
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                File.WriteAllText(path, json);

                return questionModels;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public List<QuestionModel> GetResults(List<QuestionModel> answers)
        {
            if (answers == null)
                return [];

            Dictionary<string,string>? source = [];
            
            try
            {
                using StreamReader r = new(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "questions.json"));
                string json = r.ReadToEnd();
                
                if (string.IsNullOrEmpty(json))
                    return answers;

                source = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            }
            catch (Exception)
            {
                throw;
            }

            if (source == null)
                return answers;

            foreach (var question in answers)
            {
                var givenAnswer = question.SelectedAnswer;
                var correctAnswer = source[question.Id.ToString()];
                question.IsCorrect = givenAnswer == correctAnswer;
            }

            return answers;
        }

        public Guid GenerateSeededGuid(string seed)
        {
            var str = seed;
            var byt = Encoding.UTF8.GetBytes(str);
            var hash = MD5.HashData(byt);
            var guid = new Guid(hash);

            return guid;
        }
    }
}
