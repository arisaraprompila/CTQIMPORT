# CTQ Import System Documentation

## ภาพรวมระบบ (System Overview)

ระบบ CTQ Portal สำหรับนำเข้าข้อมูล CTQ Risk จากไฟล์ Excel/CSV เข้าสู่ฐานข้อมูล SQL Server

### เทคโนโลยีที่ใช้
- **Backend**: .NET Core 8.0 Web API
- **Frontend**: Vue 3 with Composition API
- **Database**: SQL Server (10.9.8.47, Database: TTT_DB)
- **Authentication**: Active Directory (AD) via External API
- **Libraries**:
  - EPPlus (Excel processing)
  - CsvHelper (CSV processing)
  - Entity Framework Core
  - JWT Authentication
  - HttpClient (สำหรับเรียก AD API)

---

## โครงสร้างฐานข้อมูล (Database Structure)

### 1. FL_CTQ_Import (ตารางหลัก)
เก็บข้อมูล CTQ Risk ที่นำเข้า

| Column | Type | Description |
|--------|------|-------------|
| CTQ_ID | BIGINT (PK) | Primary Key |
| CTQ_STATUS | NVARCHAR(255) | สถานะ CTQ |
| SCPR_FLAG | NVARCHAR(255) | SCPR Flag |
| SOURCING_PRIORITY | NVARCHAR(255) | ลำดับความสำคัญ |
| WORKING_NO | NVARCHAR(255) | หมายเลข Working (ใช้ตรวจสอบซ้ำ) |
| SEASON | NVARCHAR(255) | Season (ใช้ตรวจสอบซ้ำ) |
| CTQ_RISK_LEVEL | NVARCHAR(255) | ระดับความเสี่ยง |
| ... | ... | (fields อื่นๆ) |
| DATEIMPORT | DATETIME | วันที่นำเข้าข้อมูล |

### 2. FL_CTQ_Import_LOG (ตาราง Log)
เก็บประวัติข้อมูลที่ถูกแทนที่

| Column | Type | Description |
|--------|------|-------------|
| LOG_ID | BIGINT (PK, Identity) | Primary Key (Auto Increment) |
| CTQ_ID | BIGINT | Original CTQ_ID ก่อนถูกลบ |
| ... | ... | (fields เหมือน FL_CTQ_Import) |
| MOVED_DT | DATETIME | วันที่ย้ายมา LOG |

### 3. FL_CTQ_USER (ตาราง User)
เก็บข้อมูลผู้ใช้งาน

### 4. FL_CTQ_UPLOAD_HISTORY (ตารางประวัติการ Upload)
เก็บประวัติการนำเข้าไฟล์

| Column | Type | Description |
|--------|------|-------------|
| Id | INT (PK) | Primary Key |
| Filename | NVARCHAR(255) | ชื่อไฟล์ |
| UploadedBy | NVARCHAR(100) | ผู้นำเข้า |
| Status | NVARCHAR(50) | สถานะ (Completed/Skipped/Failed) |
| TotalRows | INT | จำนวน records ที่นำเข้า |
| ErrorMessage | NVARCHAR(1000) | ข้อความ error (ถ้ามี) |
| VersionTime | DATETIME | เวลาที่นำเข้า |

---

## Logic การนำเข้าข้อมูล (Import Logic)

### ขั้นตอนการทำงาน

```
1. รับไฟล์ Excel/CSV
         ↓
2. แปลงข้อมูลเป็น List<CtqRisk>
         ↓
3. ลบ record ซ้ำภายในไฟล์ (เก็บเฉพาะ record สุดท้าย)
   - Group by WORKING_NO + SEASON
   - Select Last()
         ↓
4. ตรวจสอบกับฐานข้อมูล
   - หา records ที่มี WORKING_NO + SEASON ซ้ำ
         ↓
5. เปรียบเทียบข้อมูล
   ├── ข้อมูลเหมือนกันทุกประการ → ข้ามไม่นำเข้า (ป้องกันกดซ้ำ)
   ├── ข้อมูลแตกต่าง → ย้ายของเดิมไป LOG แล้วนำเข้าใหม่
   └── ไม่มีข้อมูลเดิม → นำเข้าปกติ
         ↓
6. บันทึกผลลัพธ์
```

### การตรวจสอบข้อมูลซ้ำ (Duplicate Detection)

**Key สำหรับตรวจสอบ**: `WORKING_NO` + `SEASON`

#### กรณีที่ 1: นำเข้าครั้งแรก
- Status: `Completed`
- ข้อมูลถูก INSERT เข้า FL_CTQ_Import

#### กรณีที่ 2: นำเข้าซ้ำด้วยข้อมูลเดิม (กดซ้ำ)
- Status: `Skipped`
- ErrorMessage: "ข้อมูลซ้ำกับที่มีอยู่ในระบบแล้ว ไม่มีการนำเข้า"
- ไม่มีการเปลี่ยนแปลงข้อมูลในฐานข้อมูล

#### กรณีที่ 3: นำเข้าด้วยข้อมูลที่เปลี่ยนแปลง
- Status: `Completed`
- ข้อมูลเดิมถูกย้ายไป FL_CTQ_Import_LOG
- ข้อมูลใหม่ถูก INSERT เข้า FL_CTQ_Import

---

## โค้ดสำคัญ (Key Code)

### FileService.cs - ProcessDuplicatesAsync

```csharp
private async Task<List<CtqRisk>> ProcessDuplicatesAsync(List<CtqRisk> newRisks)
{
    // 1. สร้าง list ของ WORKING_NO + SEASON จากข้อมูลใหม่
    var newKeys = newRisks
        .Where(r => !string.IsNullOrEmpty(r.WorkingNo) && !string.IsNullOrEmpty(r.Season))
        .Select(r => new { r.WorkingNo, r.Season })
        .Distinct()
        .ToList();

    // 2. หา records ที่ซ้ำในฐานข้อมูล
    var duplicateRecords = new List<CtqRisk>();
    foreach (var key in newKeys)
    {
        var existing = await _context.CtqRisks
            .Where(r => r.WorkingNo == key.WorkingNo && r.Season == key.Season)
            .ToListAsync();
        duplicateRecords.AddRange(existing);
    }

    // 3. ตรวจสอบว่าข้อมูลเหมือนกันหรือไม่
    var risksToImport = new List<CtqRisk>();
    foreach (var newRisk in newRisks)
    {
        var existingRecord = duplicateRecords.FirstOrDefault(r =>
            r.WorkingNo == newRisk.WorkingNo && r.Season == newRisk.Season);

        if (existingRecord == null)
        {
            // ไม่มีข้อมูลเดิม - นำเข้าได้
            risksToImport.Add(newRisk);
        }
        else if (!IsIdenticalRecord(existingRecord, newRisk))
        {
            // ข้อมูลแตกต่าง - นำเข้าและย้ายของเดิมไป LOG
            risksToImport.Add(newRisk);
        }
        // ถ้าข้อมูลเหมือนกัน - ข้ามไป (ป้องกันกดซ้ำ)
    }

    // 4. ย้าย records ที่จะถูกแทนที่ไป LOG
    // 5. ลบ records เดิมจาก Import table
    // 6. Return risksToImport สำหรับ INSERT
}
```

### FileService.cs - IsIdenticalRecord

```csharp
private static bool IsIdenticalRecord(CtqRisk existing, CtqRisk newRecord)
{
    // เปรียบเทียบทุก field (ยกเว้น CTQ_ID, CREATED_DT, MODIFIED_DT, DATEIMPORT)
    return existing.CtqStatus == newRecord.CtqStatus &&
           existing.ScprFlag == newRecord.ScprFlag &&
           existing.SourcingPriority == newRecord.SourcingPriority &&
           // ... เปรียบเทียบ fields อื่นๆ ทั้งหมด
           existing.OcptStatus == newRecord.OcptStatus;
}
```

---

## API Endpoints

### Authentication

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /api/auth/login | เข้าสู่ระบบด้วย AD |
| GET | /api/auth/me | ดึงข้อมูล User ปัจจุบัน |

### CTQ Data

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /api/ctq/preview | Preview ไฟล์ก่อนนำเข้า |
| POST | /api/ctq/upload | นำเข้าข้อมูลจากไฟล์ |
| GET | /api/ctq | ดึงข้อมูล CTQ Risk ทั้งหมด |
| GET | /api/ctq/{id} | ดึงข้อมูล CTQ Risk ตาม ID |
| GET | /api/ctq/summary | ดึงข้อมูลสรุป Dashboard |
| GET | /api/ctq/history | ดึงประวัติการ Upload |
| DELETE | /api/ctq/history/{id} | ลบประวัติการ Upload |

---

## สถานะการ Upload (Upload Status)

| Status | Description |
|--------|-------------|
| Processing | กำลังประมวลผล |
| Completed | นำเข้าสำเร็จ |
| Skipped | ข้ามการนำเข้า (ข้อมูลซ้ำทั้งหมด) |
| Failed | นำเข้าไม่สำเร็จ (มี error) |

---

## ไฟล์สำคัญในโปรเจค

```
ctq-backend/
├── Controllers/
│   ├── AuthController.cs      # Authentication API
│   └── CtqController.cs       # CTQ API endpoints
├── Data/
│   └── CtqDbContext.cs        # Entity Framework DbContext
├── Models/
│   ├── CtqRisk.cs             # Model สำหรับ FL_CTQ_Import
│   ├── CtqRiskLog.cs          # Model สำหรับ FL_CTQ_Import_LOG
│   ├── UploadHistory.cs       # Model สำหรับประวัติ Upload
│   ├── User.cs                # Model สำหรับ User
│   └── DTOs/
│       └── CtqRiskDto.cs      # Data Transfer Objects
└── Services/
    ├── AuthService.cs         # Authentication logic (ใช้ AD)
    ├── IAuthService.cs        # Interface
    ├── AdAuthService.cs       # AD API client
    ├── IAdAuthService.cs      # Interface
    ├── FileService.cs         # Logic การนำเข้าไฟล์
    ├── IFileService.cs        # Interface
    ├── CtqService.cs          # Business logic
    └── ICtqService.cs         # Interface
```

---

## หมายเหตุ

1. **DATEIMPORT**: บันทึกวันเวลาที่นำเข้าข้อมูลโดยอัตโนมัติ
2. **MOVED_DT**: บันทึกวันเวลาที่ย้ายข้อมูลไป LOG table
3. **การป้องกันกดซ้ำ**: ระบบจะเปรียบเทียบข้อมูลทุก field ถ้าเหมือนกันทุกประการจะไม่นำเข้าซ้ำ
4. **การ Rollback**: ข้อมูลเดิมถูกเก็บไว้ใน LOG table สามารถกู้คืนได้หากต้องการ

---

## AD Authentication (Active Directory)

### การตั้งค่า (Configuration)

ตั้งค่า AD API URL ใน `appsettings.json`:

```json
{
  "AdSettings": {
    "ApiUrl": "http://label.thongthaigroup.local:2002"
  }
}
```

### Flow การ Login

```
1. User กรอก Username + Password
         ↓
2. Backend ส่งข้อมูลไปยัง AD API
   POST http://label.thongthaigroup.local:2002/api/auth/validate
   Body: { "username": "xxx", "password": "xxx" }
         ↓
3. AD API ตรวจสอบและส่งผลกลับ
   {
     "success": true/false,
     "data": {
       "username": "xxx",
       "fullName": "ชื่อ-นามสกุล",
       "email": "xxx@thongthai.com",
       "department": "แผนก"
     }
   }
         ↓
4. ถ้า Login สำเร็จ
   - ถ้า User ไม่มีในฐานข้อมูล → สร้าง User ใหม่
   - ถ้า User มีอยู่แล้ว → อัพเดทข้อมูลจาก AD
   - สร้าง JWT Token
         ↓
5. ส่ง Token กลับไป Frontend
```

### AuthService.cs - Login with AD

```csharp
public async Task<LoginResponseDto?> LoginAsync(LoginDto loginDto)
{
    // เรียก AD API เพื่อตรวจสอบ username และ password
    var adResult = await _adAuthService.ValidateCredentialsAsync(
        loginDto.Username, loginDto.Password);

    if (adResult == null || !adResult.IsValid)
    {
        return null; // Login failed
    }

    // หา user ในฐานข้อมูล หรือสร้างใหม่
    var user = await _context.Users
        .FirstOrDefaultAsync(u => u.Username == loginDto.Username);

    if (user == null)
    {
        // สร้าง user ใหม่จากข้อมูล AD
        user = new User
        {
            Username = adResult.Username,
            FullName = adResult.FullName,
            Email = adResult.Email,
            IsActive = true
        };
        _context.Users.Add(user);
    }

    // Generate JWT Token
    var token = GenerateJwtToken(user.Id, user.Username);
    return new LoginResponseDto { Token = token, User = userDto };
}
```

### AdAuthService.cs - เรียก AD API

```csharp
public async Task<AdAuthResult?> ValidateCredentialsAsync(string username, string password)
{
    var requestBody = new { username, password };
    var json = JsonSerializer.Serialize(requestBody);
    var content = new StringContent(json, Encoding.UTF8, "application/json");

    var response = await _httpClient.PostAsync(
        $"{adApiUrl}/api/auth/validate", content);

    if (response.IsSuccessStatusCode)
    {
        var result = JsonSerializer.Deserialize<AdApiResponse>(
            await response.Content.ReadAsStringAsync());

        return new AdAuthResult
        {
            IsValid = result.Success,
            Username = result.Data?.Username,
            FullName = result.Data?.FullName,
            Email = result.Data?.Email
        };
    }
    return new AdAuthResult { IsValid = false };
}
```

### ข้อดีของการใช้ AD

1. **Single Sign-On**: ใช้ Username/Password เดียวกับระบบ Windows
2. **Centralized Management**: จัดการ User ที่ AD ที่เดียว
3. **Auto-Provisioning**: สร้าง User อัตโนมัติเมื่อ Login ครั้งแรก
4. **Data Sync**: อัพเดทข้อมูล FullName, Email จาก AD ทุกครั้งที่ Login
