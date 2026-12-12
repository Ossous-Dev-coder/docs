using System.ComponentModel.DataAnnotations;

namespace SmartArchive.Models;

/// <param name="Question">Required question text, limited to 1,000 characters.</param>
public sealed record AskQuestionRequest(
    [Required, StringLength(1000)] string Question);
