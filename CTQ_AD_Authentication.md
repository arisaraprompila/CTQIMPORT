# CTQ Portal - AD Authentication Documentation

## ภาพรวม (Overview)

ระบบ CTQ Portal ใช้ Active Directory (AD) สำหรับการยืนยันตัวตนผู้ใช้ โดยเรียก API ภายนอกที่ `http://label.thongthaigroup.local:2002`

---

## การตั้งค่า (Configuration)

### appsettings.json

```json
{
  "AdSettings": {
    "ApiUrl": "http://label.thongthaigroup.local:2002"
  }
}
```

---

## โครงสร้างไฟล์ (File Structure)

```
ctq-backend/Services/
├── IAdAuthService.cs      # Interface สำหรับ AD Authentication
├── AdAuthService.cs       # Service เรียก AD API
├── IAuthService.cs        # Interface สำหรับ Authentication
└── AuthService.cs         # Service จัดการ Login (ใช้ AD)
```

---

## Flow การ Login

```
┌─────────────────────────────────────────────────────────────────┐
│  1. User กรอก Username + Password ที่ Frontend                 │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│  2. Frontend ส่ง POST /api/auth/login                          │
│     Body: { "username": "xxx", "password": "xxx" }             │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│  3. AuthService เรียก AdAuthService.ValidateCredentialsAsync() │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│  4. AdAuthService ส่ง POST ไปยัง AD API                        │
│     URL: http://label.thongthaigroup.local:2002/api/auth/validate │
│     Body: { "username": "xxx", "password": "xxx" }             │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│  5. AD API ตรวจสอบและส่งผลกลับ                                 │
│     Response:                                                   │
│     {                                                           │
│       "success": true/false,                                    │
│       "data": {                                                 │
│         "username": "xxx",                                      │
│         "fullName": "ชื่อ-นามสกุล",                             │
│         "email": "xxx@thongthai.com",                          │
│         "department": "แผนก"                                    │
│       }                                                         │
│     }                                                           │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│  6. ถ้า AD ยืนยันสำเร็จ (success = true)                       │
│     - ถ้า User ไม่มีในฐานข้อมูล → สร้าง User ใหม่              │
│     - ถ้า User มีอยู่แล้ว → อัพเดทข้อมูลจาก AD                 │
│     - สร้าง JWT Token                                          │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│  7. ส่ง Token กลับไป Frontend                                  │
│     Response:                                                   │
│     {                                                           │
│       "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",      │
│       "user": {                                                 │
│         "id": 1,                                                │
│         "username": "xxx",                                      │
│         "fullName": "ชื่อ-นามสกุล",                             │
│         "email": "xxx@thongthai.com"                           │
│       }                                                         │
│     }                                                           │
└─────────────────────────────────────────────────────────────────┘
```

---

## โค้ดสำคัญ

### 1. IAdAuthService.cs - Interface

```csharp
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
```

### 2. AdAuthService.cs - เรียก AD API

```csharp
public class AdAuthService : IAdAuthService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdAuthService> _logger;

    public async Task<AdAuthResult?> ValidateCredentialsAsync(string username, string password)
    {
        try
        {
            var adApiUrl = _configuration["AdSettings:ApiUrl"];

            var requestBody = new
            {
                username = username,
                password = password
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // เรียก AD API
            var response = await _httpClient.PostAsync(
                $"{adApiUrl}/api/auth/validate", content);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<AdApiResponse>(responseContent);

                if (result != null && result.Success)
                {
                    return new AdAuthResult
                    {
                        IsValid = true,
                        Username = result.Data?.Username ?? username,
                        FullName = result.Data?.FullName ?? username,
                        Email = result.Data?.Email,
                        Department = result.Data?.Department
                    };
                }
            }

            return new AdAuthResult { IsValid = false };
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
```

### 3. AuthService.cs - Login Logic

```csharp
public class AuthService : IAuthService
{
    private readonly CtqDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IAdAuthService _adAuthService;
    private readonly ILogger<AuthService> _logger;

    public async Task<LoginResponseDto?> LoginAsync(LoginDto loginDto)
    {
        // ตรวจสอบ username และ password ว่าง
        if (string.IsNullOrEmpty(loginDto.Username) ||
            string.IsNullOrEmpty(loginDto.Password))
        {
            return null;
        }

        // เรียก AD API เพื่อตรวจสอบ
        var adResult = await _adAuthService.ValidateCredentialsAsync(
            loginDto.Username, loginDto.Password);

        if (adResult == null || !adResult.IsValid)
        {
            _logger.LogWarning("AD authentication failed for user: {Username}",
                loginDto.Username);
            return null;
        }

        // หา user ในฐานข้อมูล หรือสร้างใหม่
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == loginDto.Username);

        if (user == null)
        {
            // สร้าง user ใหม่จากข้อมูล AD (Auto-Provisioning)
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
        }
        else
        {
            // อัพเดทข้อมูลจาก AD (Data Sync)
            if (!string.IsNullOrEmpty(adResult.FullName))
                user.FullName = adResult.FullName;
            if (!string.IsNullOrEmpty(adResult.Email))
                user.Email = adResult.Email;
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Generate JWT Token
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
}
```

### 4. Program.cs - ลงทะเบียน Service

```csharp
// HttpClient for AD API
builder.Services.AddHttpClient<IAdAuthService, AdAuthService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// Services
builder.Services.AddScoped<IAuthService, AuthService>();
```

---

## AD API Response Format

### Success Response
```json
{
  "success": true,
  "message": "Authentication successful",
  "data": {
    "username": "john.doe",
    "fullName": "John Doe",
    "displayName": "John Doe",
    "email": "john.doe@thongthai.com",
    "department": "IT Department"
  }
}
```

### Failed Response
```json
{
  "success": false,
  "message": "Invalid username or password",
  "data": null
}
```

---

## ข้อดีของการใช้ AD Authentication

| ข้อดี | รายละเอียด |
|-------|------------|
| **Single Sign-On** | ใช้ Username/Password เดียวกับระบบ Windows |
| **Centralized Management** | จัดการ User ที่ AD ที่เดียว |
| **Auto-Provisioning** | สร้าง User อัตโนมัติเมื่อ Login ครั้งแรก |
| **Data Sync** | อัพเดทข้อมูล FullName, Email จาก AD ทุกครั้งที่ Login |
| **Security** | Password ไม่ถูกเก็บในระบบ CTQ |

---

## Error Handling

| Error | สาเหตุ | วิธีแก้ไข |
|-------|--------|----------|
| Cannot connect to AD server | AD API ไม่พร้อมใช้งาน | ตรวจสอบ network และ AD server |
| AD API error: 401 | Username/Password ไม่ถูกต้อง | ตรวจสอบ credentials |
| AD API error: 500 | AD server มีปัญหา | ติดต่อผู้ดูแล AD |
| Timeout | AD API ตอบช้าเกิน 30 วินาที | ตรวจสอบ AD server performance |

---

## การปรับแต่ง AD API Endpoint

ถ้า AD API มี endpoint ต่างจาก `/api/auth/validate` สามารถแก้ไขได้ที่:

**AdAuthService.cs** บรรทัด:
```csharp
var response = await _httpClient.PostAsync(
    $"{adApiUrl}/api/auth/validate", content);
//              ↑ แก้ไข endpoint ตรงนี้
```

---

## การเพิ่ม Field จาก AD

ถ้าต้องการเพิ่ม field จาก AD (เช่น Department, Title) ให้แก้ไข:

1. **AdUserData class** - เพิ่ม property
2. **AdAuthResult class** - เพิ่ม property
3. **User model** - เพิ่ม column
4. **AuthService.LoginAsync** - map ข้อมูลเพิ่มเติม
