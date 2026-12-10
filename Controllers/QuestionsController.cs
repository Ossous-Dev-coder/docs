using Docs.Models;
using Docs.Services;
using Microsoft.AspNetCore.Mvc;

namespace Docs.Controllers;

[ApiController]
[Route("api/questions")]
public sealed class QuestionsController(QuestionAnsweringService answeringService) : ControllerBase
{
    [HttpPost]
    public Task<AskQuestionResponse> Ask(AskQuestionRequest request, CancellationToken cancellationToken) =>
        answeringService.AskAsync(request.Question.Trim(), cancellationToken);
}
