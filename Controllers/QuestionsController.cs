using Docs.Models;
using Docs.Services;
using Microsoft.AspNetCore.Mvc;

namespace Docs.Controllers;

[ApiController]
[Route("api/questions")]
public sealed class QuestionsController(QuestionAnsweringService answeringService) : ControllerBase
{
    /// <summary>Answers a question from indexed documents. The response includes a source when a quote is verified.</summary>
    [HttpPost]
    public Task<AskQuestionResponse> Ask(AskQuestionRequest request, CancellationToken cancellationToken) =>
        answeringService.AskAsync(request.Question.Trim(), cancellationToken);
}
