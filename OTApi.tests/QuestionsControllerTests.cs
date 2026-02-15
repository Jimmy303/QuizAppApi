using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using OTApi.Controllers;
using OTApi.Data.Services;
using OTApi.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace OTApi.Tests.Controllers
{
    public class QuestionsControllerTests
    {
        private readonly Mock<IQuestionService> _questionServiceMock;
        private readonly QuestionsController _controller;

        public QuestionsControllerTests()
        {
            _questionServiceMock = new Mock<IQuestionService>();
            _controller = new QuestionsController(_questionServiceMock.Object);
        }

        private static QuestionModel CreateQuestion(
            Guid? id = null,
            string type = "multiple",
            string difficulty = "easy",
            string category = "General Knowledge",
            string question = "Sample question?",
            List<string>? answers = null,
            string? selectedAnswer = null,
            bool isCorrect = false)
        {
            return new QuestionModel
            {
                Id = id ?? Guid.NewGuid(),
                Type = type,
                Difficulty = difficulty,
                Category = category,
                Question = question,
                Answers = answers ?? new List<string> { "A", "B", "C", "D" },
                SelectedAnswer = selectedAnswer,
                IsCorrect = isCorrect
            };
        }

        [Fact]
        public async Task Get_WhenAmountGreaterThan50_ReturnsBadRequest()
        {
            var result = await _controller.Get(51);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Amount must be less than or equal to 50.", badRequest.Value);
        }

        [Fact]
        public async Task Get_WhenAmountLessThan1_ReturnsBadRequest()
        {
            var result = await _controller.Get(0);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Amount must be greater than 0.", badRequest.Value);
        }

        [Fact]
        public async Task Get_WhenServiceReturnsQuestions_ReturnsOk()
        {
            // Arrange
            var questions = new List<QuestionModel> { CreateQuestion() };

            _questionServiceMock
                .Setup(s => s.GetQuestionsAsync(10, 0, "", "", ""))
                .ReturnsAsync(questions);

            // Act
            var result = await _controller.Get(10);

            // Assert
            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Same(questions, ok.Value);
        }

        [Fact]
        public async Task Get_WhenServiceReturnsNull_ReturnsNotFound()
        {
            // Arrange
            _questionServiceMock
                .Setup(s => s.GetQuestionsAsync(10, 0, "", "", ""))
                .ReturnsAsync((List<QuestionModel>?)null!);

            // Act
            var result = await _controller.Get(10);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Get_WhenServiceThrowsException_ReturnsProblem()
        {
            // Arrange
            _questionServiceMock
                .Setup(s => s.GetQuestionsAsync(10, 0, "", "", ""))
                .ThrowsAsync(new Exception("Error"));

            // Act
            var result = await _controller.Get(10);

            // Assert
            var problem = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, problem.StatusCode);
        }

        [Fact]
        public async Task CheckAnswers_WhenServiceReturnsResult_ReturnsOk()
        {
            // Arrange
            var answers = new List<QuestionModel> { CreateQuestion(selectedAnswer: "A", isCorrect: true) };
            var serviceResult = new List<QuestionModel> { CreateQuestion(selectedAnswer: "A", isCorrect: true) };

            _questionServiceMock
                .Setup(s => s.GetResults(answers))
                .Returns(serviceResult);

            // Act
            var result = await _controller.CheckAnswers(answers);

            // Assert
            var ok = Assert.IsType<OkObjectResult>(result);
            Assert.Same(serviceResult, ok.Value);
        }

        [Fact]
        public async Task CheckAnswers_WhenServiceReturnsNull_ReturnsNotFound()
        {
            // Arrange
            var answers = new List<QuestionModel> { CreateQuestion(selectedAnswer: "A") };

            _questionServiceMock
                .Setup(s => s.GetResults(answers))
                .Returns((List<QuestionModel>)(object?)null);

            // Act
            var result = await _controller.CheckAnswers(answers);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task CheckAnswers_WhenServiceThrowsException_ReturnsProblem()
        {
            // Arrange
            var answers = new List<QuestionModel> { CreateQuestion(selectedAnswer: "A") };

            _questionServiceMock
                .Setup(s => s.GetResults(answers))
                .Throws(new Exception("Error"));

            // Act
            var result = await _controller.CheckAnswers(answers);

            // Assert
            var problem = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, problem.StatusCode);
        }
    }
}
