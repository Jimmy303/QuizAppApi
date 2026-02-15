using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OTApi.Data.Services;
using OTApi.Models;
using Xunit;

namespace OTApi.Tests.Services
{
    // Helper DTOs to match OTDBResponse shape
    //public class OTDBResponse
    //{
    //    public int ResponseCode { get; set; }
    //    public List<OTDBQuestion> Results { get; set; } = new();
    //}

    //public class OTDBQuestion
    //{
    //    public string Type { get; set; } = string.Empty;
    //    public string Difficulty { get; set; } = string.Empty;
    //    public string Category { get; set; } = string.Empty;
    //    public string Question { get; set; } = string.Empty;
    //    public string CorrectAnswer { get; set; } = string.Empty;
    //    public List<string> IncorrectAnswers { get; set; } = new();
    //}

    // Custom HttpMessageHandler to stub HttpClient responses
    public class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_handler(request));
        }
    }

    public class QuestionServiceTests
    {
        private QuestionService CreateService(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            var messageHandler = new StubHttpMessageHandler(handler);
            var client = new HttpClient(messageHandler)
            {
                BaseAddress = new Uri("https://example.com/") // base not important for tests
            };

            return new QuestionService(client);
        }

        private static QuestionModel CreateQuestion(Guid id, string correctAnswer, string? selected = null)
        {
            return new QuestionModel
            {
                Id = id,
                Type = "multiple",
                Difficulty = "easy",
                Category = "General",
                Question = "Q?",
                Answers = new List<string> { "A", "B", correctAnswer },
                SelectedAnswer = selected,
                IsCorrect = false
            };
        }

        [Fact]
        public async Task GetQuestionsAsync_BuildsQuery_AndReturnsModels()
        {
            // Arrange
            var otdbResponse = new OTDBResponse
            {
                ResponseCode = 0,
                Results =
                {
                    new RawQuestionModel
                    {
                        Type = "multiple",
                        Difficulty = "easy",
                        Category = "General",
                        Question = "What is 2+2?",
                        CorrectAnswer = "4",
                        IncorrectAnswers = new List<string> { "3", "5" }
                    }
                }
            };

            var json = JsonSerializer.Serialize(otdbResponse);

            var service = CreateService(req =>
            {
                Assert.Equal("https://example.com/?amount=5&category=9&difficulty=easy&type=multiple&encode=url3986", req.RequestUri!.ToString());

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
            });

            // Act
            var result = await service.GetQuestionsAsync(
                amount: 5,
                category: 9,
                difficulty: "easy",
                type: "multiple",
                encode: "url3986");

            // Assert
            Assert.Single(result);
            var q = result[0];
            Assert.Equal("multiple", q.Type);
            Assert.Equal("easy", q.Difficulty);
            Assert.Equal("General", q.Category);
            Assert.Equal("What is 2+2?", q.Question);
            Assert.Contains("4", q.Answers);
            Assert.True(q.Answers.Count == 3);
        }

        [Fact]
        public async Task GetQuestionsAsync_WhenResponseNull_ReturnsEmptyList()
        {
            var service = CreateService(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("null", Encoding.UTF8, "application/json")
                });

            var result = await service.GetQuestionsAsync(5);

            Assert.NotNull(result);
            Assert.Empty(result);
        }


        [Fact]
        public async Task GetQuestionsAsync_WritesQuestionsJson_AndMergesExisting()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);

            AppDomain.CurrentDomain.SetData("APP_CONTEXT_BASE_DIRECTORY", tempDir);

            var existingId = Guid.NewGuid().ToString();
            var existingDict = new Dictionary<string, string>
            {
                { existingId, "ExistingAnswer" }
            };
            File.WriteAllText(
                Path.Combine(tempDir, "questions.json"),
                JsonSerializer.Serialize(existingDict));

            var otdbResponse = new OTDBResponse
            {
                ResponseCode = 0,
                Results =
                {
                    new RawQuestionModel
                    {
                        Type = "multiple",
                        Difficulty = "easy",
                        Category = "General",
                        Question = "New question",
                        CorrectAnswer = "Correct",
                        IncorrectAnswers = new List<string> { "Wrong1", "Wrong2" }
                    }
                }
            };

            var json = JsonSerializer.Serialize(otdbResponse);

            var service = CreateService(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                });
            var result = await service.GetQuestionsAsync(1);

            Assert.Single(result);
            var newQuestion = result[0];

            var path = Path.Combine(tempDir, "questions.json");
            var mergedJson = File.ReadAllText(path);
            var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(mergedJson)!;

            Assert.Equal(2, dict.Count);
            Assert.Equal("ExistingAnswer", dict[existingId]);
            Assert.Equal("Correct", dict[newQuestion.Id.ToString()]);
        }

        [Fact]
        public void GetResults_WhenAnswersNull_ReturnsEmptyList()
        {
            var service = CreateService(_ => throw new NotImplementedException());

            var result = service.GetResults(null!);

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public void GetResults_WhenQuestionsJsonEmpty_ReturnsAnswersUnchanged()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            AppDomain.CurrentDomain.SetData("APP_CONTEXT_BASE_DIRECTORY", tempDir);

            File.WriteAllText(Path.Combine(tempDir, "questions.json"), "");

            var service = CreateService(_ => throw new NotImplementedException());

            var id = Guid.NewGuid();
            var answers = new List<QuestionModel>
            {
                CreateQuestion(id, "4", "4")
            };

            var result = service.GetResults(answers);

            Assert.Same(answers, result);
            Assert.False(result[0].IsCorrect);
        }

        [Fact]
        public void GetResults_WhenSourceHasCorrectAnswers_SetsIsCorrect()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            AppDomain.CurrentDomain.SetData("APP_CONTEXT_BASE_DIRECTORY", tempDir);

            var id = Guid.NewGuid();
            var dict = new Dictionary<string, string>
            {
                { id.ToString(), "Correct" }
            };
            File.WriteAllText(
                Path.Combine(tempDir, "questions.json"),
                JsonSerializer.Serialize(dict));

            var service = CreateService(_ => throw new NotImplementedException());

            var answers = new List<QuestionModel>
            {
                CreateQuestion(id, "Correct", "Correct"),
                CreateQuestion(id, "Correct", "Wrong")
            };

            var result = service.GetResults(answers);

            Assert.True(result[0].IsCorrect);
            Assert.False(result[1].IsCorrect);
        }

        [Fact]
        public void GenerateSeededGuid_IsDeterministic_ForSameSeed()
        {
            var service = CreateService(_ => throw new NotImplementedException());

            var g1 = service.GenerateSeededGuid("seed");
            var g2 = service.GenerateSeededGuid("seed");
            var g3 = service.GenerateSeededGuid("different-seed");

            Assert.Equal(g1, g2);
            Assert.NotEqual(g1, g3);
        }
    }
}
