using SmartArchive.Models;
using SmartArchive.Services;
using Microsoft.AspNetCore.Mvc;

namespace SmartArchive.Controllers;

[ApiController]
[Route("api/questions")]
public sealed class QuestionsController(QuestionAnsweringService answeringService) : ControllerBase
{
    /// <summary>Answers a question from indexed documents. The response includes a source when a quote is verified.</summary>
    [HttpPost]
    public Task<AskQuestionResponse> Ask(AskQuestionRequest request, CancellationToken cancellationToken) =>
        answeringService.AskAsync(request.Question.Trim(), cancellationToken);
}
