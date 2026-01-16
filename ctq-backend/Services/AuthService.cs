using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CtqApi.Data;
using CtqApi.Models;
using CtqApi.Models.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CtqApi.Services;

public class AuthService : IAuthService
{
    private readonly CtqDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IAdAuthService _adAuthService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        CtqDbContext context,
        IConfiguration configuration,
        IAdAuthService adAuthService,
        ILogger<AuthService> logger)
    {
        _context = context;
        _configuration = configuration;
        _adAuthService = adAuthService;
        _logger = logger;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginDto loginDto)
    {
        // ตรวจสอบ username และ password ว่าง
        if (string.IsNullOrEmpty(loginDto.Username) || string.IsNullOrEmpty(loginDto.Password))
        {
            return null;
        }

        // เรียก AD API เพื่อตรวจสอบ username และ password
        var adResult = await _adAuthService.ValidateCredentialsAsync(loginDto.Username, loginDto.Password);

        if (adResult == null || !adResult.IsValid)
        {
            _logger.LogWarning("AD authentication failed for user: {Username}, Error: {Error}",
                loginDto.Username, adResult?.ErrorMessage ?? "Unknown error");
            return null;
        }

        // หา user ในฐานข้อมูล หรือสร้างใหม่
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == loginDto.Username);

        if (user == null)
        {
            // สร้าง user ใหม่จากข้อมูล AD
            user = new User
            {
                Username = adResult.Username ?? loginDto.Username,
                FullName = adResult.FullName ?? loginDto.Username,
                Email = adResult.Email ?? $"{loginDto.Username}@thongthai.com",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Created new user from AD: {Username}", user.Username);
        }
        else
        {
            // อัพเดทข้อมูลจาก AD
            if (!string.IsNullOrEmpty(adResult.FullName))
                user.FullName = adResult.FullName;
            if (!string.IsNullOrEmpty(adResult.Email))
                user.Email = adResult.Email;
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Generate token
        var token = GenerateJwtToken(user.Id, user.Username);

        return new LoginResponseDto
        {
            Token = token,
            User = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email
            }
        };
    }

    public async Task<UserDto?> GetUserByIdAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return null;

        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email
        };
    }

    private string GenerateJwtToken(int userId, string username)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["SecretKey"]!;
        var issuer = jwtSettings["Issuer"];
        var audience = jwtSettings["Audience"];
        var expirationMinutes = int.Parse(jwtSettings["ExpirationMinutes"] ?? "60");

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
