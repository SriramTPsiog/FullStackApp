using System.ComponentModel.DataAnnotations;

namespace SchoolResources.AdoNet.Api.Models;

public class RegisterRequest
{
    [Required, StringLength(150)]
    public string Name { get; set; } = "";

    [Required]
    public DateOnly? DateOfBirth { get; set; }

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = "";

    [Required]
    public string Role { get; set; } = "";

    public string? TeacherCode { get; set; }
}
