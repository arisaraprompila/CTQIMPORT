using System.ComponentModel.DataAnnotations;

namespace CtqApi.Models.DTOs;

public class LoginDto
{
    [Required]
    public string Username { get; set; } = string.Empty;

    public string? Password { get; set; }
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}

public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Email { get; set; }
}
