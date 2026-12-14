using System.ComponentModel.DataAnnotations;
using KnowledgeQuiz.Api.Application.Validation;

namespace KnowledgeQuiz.Api.Application.DTOs;

public class RegisterUserRequest
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    [Required]
    public string Name { get; set; } = null!;
    
    [Required, EmailAddress]
    public string Email { get; set; } = null!;
    
    [Required]
    public string Password { get; set; } = null!;
    
    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = null!;
    
    /// <summary>Optional calendar date, sent as "yyyy-MM-dd".</summary>
    [DateOfBirth]
    public DateOnly? DateOfBirth { get; set; }
}