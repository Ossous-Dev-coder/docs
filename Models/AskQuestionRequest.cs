using System.ComponentModel.DataAnnotations;

namespace Docs.Models;

public sealed record AskQuestionRequest(
    [Required, StringLength(1000)] string Question);
