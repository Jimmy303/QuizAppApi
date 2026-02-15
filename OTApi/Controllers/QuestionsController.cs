using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OTApi.Data.Services;
using OTApi.Models;
using System.Net.Http;

namespace OTApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuestionsController(IQuestionService questionService) : ControllerBase
    {
        private readonly IQuestionService _questionService = questionService;

        // GET: api/Questions
        [HttpGet]
        public async Task<IActionResult> Get(int amount, int? category = 0, string? difficulty = "", string? type = "", string? encode = "")
        {
            if (amount > 50)
                return BadRequest("Amount must be less than or equal to 50.");

            if (amount < 1)
                return BadRequest("Amount must be greater than 0.");

            try
            {
                var questions = await _questionService.GetQuestionsAsync(amount, category, difficulty, type, encode);

                return questions != null ? Ok(questions) : NotFound();
            }
            catch (Exception ex)
            {
                return Problem(
                    type: "Internal Server Error",
                    title: "Server Error",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status500InternalServerError);
            }
        }

        // POST: api/Questions
        [HttpPost("checkanswers")]
        public async Task<IActionResult> CheckAnswers(List<QuestionModel> selectedAnswer)
        {
            try
            {
                var result = _questionService.GetResults(selectedAnswer);
                return result != null ? Ok(result) : NotFound();
            }
            catch (Exception ex)
            {
                return Problem(type: "Internal Server Error", title: "Server Error", detail: ex.Message, statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
