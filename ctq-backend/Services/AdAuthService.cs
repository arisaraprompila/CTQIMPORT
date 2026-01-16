using System.Text.Json;

namespace CtqApi.Services;

public class AdAuthService : IAdAuthService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdAuthService> _logger;

    public AdAuthService(HttpClient httpClient, IConfiguration configuration, ILogger<AdAuthService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AdAuthResult?> ValidateCredentialsAsync(string username, string password)
    {
        try
        {
            var adApiUrl = _configuration["AdSettings:ApiUrl"];
            if (string.IsNullOrEmpty(adApiUrl))
            {
                _logger.LogError("AD API URL is not configured");
                return new AdAuthResult
                {
                    IsValid = false,
                    ErrorMessage = "AD API URL is not configured"
                };
            }

            // สร้าง request body แบบ x-www-form-urlencoded
            var formData = new Dictionary<string, string>
            {
                { "username", username },
                { "password", password }
            };
            var content = new FormUrlEncodedContent(formData);

            // เรียก AD API ด้วย GET + query string หรือ POST form
            // จาก Postman เห็นว่าใช้ Body แบบ form-urlencoded
            var response = await _httpClient.PostAsync(adApiUrl, content);

            _logger.LogInformation("AD API Response Status: {StatusCode}", response.StatusCode);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("AD API Response: {Response}", responseContent);

                // ลองแปลง response เป็น JSON
                try
                {
                    var result = JsonSerializer.Deserialize<AdApiResponse>(responseContent, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    if (result != null && result.Success)
                    {
                        return new AdAuthResult
                        {
                            IsValid = true,
                            Username = result.Data?.Username ?? username,
                            FullName = result.Data?.FullName ?? result.Data?.DisplayName ?? username,
                            Email = result.Data?.Email,
                            Department = result.Data?.Department
                        };
                    }
                    else if (result != null)
                    {
                        return new AdAuthResult
                        {
                            IsValid = false,
                            ErrorMessage = result.Message ?? "Authentication failed"
                        };
                    }
                }
                catch (JsonException)
                {
                    // ถ้า response ไม่ใช่ JSON อาจจะเป็น plain text "OK" หรืออื่นๆ
                    // ถ้า status 200 ถือว่าผ่าน
                    _logger.LogInformation("AD API returned non-JSON response, treating as success");
                    return new AdAuthResult
                    {
                        IsValid = true,
                        Username = username,
                        FullName = username,
                        Email = null
                    };
                }

                // ถ้า response เป็น 200 แต่ไม่มี data ให้ถือว่าผ่าน
                return new AdAuthResult
                {
                    IsValid = true,
                    Username = username,
                    FullName = username,
                    Email = null
                };
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("AD API returned status code: {StatusCode}, Content: {Content}",
                    response.StatusCode, errorContent);
                return new AdAuthResult
                {
                    IsValid = false,
                    ErrorMessage = $"AD API error: {response.StatusCode}"
                };
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to connect to AD API");
            return new AdAuthResult
            {
                IsValid = false,
                ErrorMessage = "Cannot connect to AD server"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during AD authentication");
            return new AdAuthResult
            {
                IsValid = false,
                ErrorMessage = "Authentication error occurred"
            };
        }
    }
}

// Response model จาก AD API
public class AdApiResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public AdUserData? Data { get; set; }
}

public class AdUserData
{
    public string? Username { get; set; }
    public string? FullName { get; set; }
    public string? DisplayName { get; set; }
    public string? Email { get; set; }
    public string? Department { get; set; }
}
