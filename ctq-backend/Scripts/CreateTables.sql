-- =============================================
-- Script สร้างตาราง FL_CTQ_USER และ FL_CTQ_UPLOAD_HISTORY
-- Database: TTT_DB
-- =============================================

USE TTT_DB;
GO

-- =============================================
-- สร้างตาราง FL_CTQ_USER
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[FL_CTQ_USER]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[FL_CTQ_USER] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [Username] NVARCHAR(100) NOT NULL,
        [PasswordHash] NVARCHAR(500) NOT NULL,
        [FullName] NVARCHAR(200) NULL,
        [Email] NVARCHAR(200) NULL,
        [IsActive] BIT NOT NULL DEFAULT 1,
        [LastLoginAt] DATETIME2(7) NULL,
        [CreatedAt] DATETIME2(7) NOT NULL DEFAULT GETUTCDATE()
    );

    -- สร้าง Unique Index สำหรับ Username
    CREATE UNIQUE INDEX [IX_FL_CTQ_USER_Username] ON [dbo].[FL_CTQ_USER] ([Username]);

    PRINT 'Table FL_CTQ_USER created successfully.';
END
ELSE
BEGIN
    PRINT 'Table FL_CTQ_USER already exists.';
END
GO

-- =============================================
-- เพิ่ม Admin User (password: admin123)
-- =============================================
IF NOT EXISTS (SELECT * FROM [dbo].[FL_CTQ_USER] WHERE [Username] = 'admin')
BEGIN
    INSERT INTO [dbo].[FL_CTQ_USER] ([Username], [PasswordHash], [FullName], [Email], [IsActive], [CreatedAt])
    VALUES ('admin', '$2a$11$K5V5V5V5V5V5V5V5V5V5VuQzK5K5K5K5K5K5K5K5K5K5K5K5K5K5K5', 'Administrator', 'admin@thongthai.com', 1, GETUTCDATE());

    PRINT 'Admin user created successfully.';
END
ELSE
BEGIN
    PRINT 'Admin user already exists.';
END
GO

-- =============================================
-- สร้างตาราง FL_CTQ_UPLOAD_HISTORY
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[FL_CTQ_UPLOAD_HISTORY]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[FL_CTQ_UPLOAD_HISTORY] (
        [Id] INT IDENTITY(1,1) PRIMARY KEY,
        [Filename] NVARCHAR(500) NOT NULL,
        [UploadedBy] NVARCHAR(100) NULL,
        [TotalRows] INT NOT NULL DEFAULT 0,
        [Status] NVARCHAR(50) NOT NULL DEFAULT 'Processing',
        [VersionTime] DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        [FilePath] NVARCHAR(1000) NULL,
        [ErrorMessage] NVARCHAR(1000) NULL
    );

    PRINT 'Table FL_CTQ_UPLOAD_HISTORY created successfully.';
END
ELSE
BEGIN
    PRINT 'Table FL_CTQ_UPLOAD_HISTORY already exists.';
END
GO

-- =============================================
-- ตรวจสอบผลลัพธ์
-- =============================================
SELECT 'FL_CTQ_USER' AS TableName, COUNT(*) AS RecordCount FROM [dbo].[FL_CTQ_USER]
UNION ALL
SELECT 'FL_CTQ_UPLOAD_HISTORY' AS TableName, COUNT(*) AS RecordCount FROM [dbo].[FL_CTQ_UPLOAD_HISTORY];
GO

PRINT 'All tables created successfully!';
