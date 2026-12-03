using System.ComponentModel.DataAnnotations;

namespace SchoolResources.AdoNet.Api.Models;

public class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";

    [Required, StringLength(128)]
    public string Password { get; set; } = "";
}