namespace CtqApi.Services;

public interface IAdAuthService
{
    Task<AdAuthResult?> ValidateCredentialsAsync(string username, string password);
}

public class AdAuthResult
{
    public bool IsValid { get; set; }
    public string? Username { get; set; }
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Department { get; set; }
    public string? ErrorMessage { get; set; }
}
