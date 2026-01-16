using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using CtqApi.Data;
using CtqApi.Models;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace CtqApi.Services;

public class FileService : IFileService
{
    private readonly CtqDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public FileService(CtqDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    public async Task<object> PreviewFileAsync(Stream fileStream, string fileName)
    {
        var headers = new List<string>();
        var rows = new List<Dictionary<string, object?>>();

        if (fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(fileStream);
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                HeaderValidated = null,
                MissingFieldFound = null
            };

            using var csv = new CsvReader(reader, config);
            await csv.ReadAsync();
            csv.ReadHeader();
            headers = csv.HeaderRecord?.ToList() ?? new List<string>();

            while (await csv.ReadAsync())
            {
                var row = new Dictionary<string, object?>();
                foreach (var header in headers)
                {
                    row[header] = csv.GetField(header);
                }
                rows.Add(row);
            }
        }
        else if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                 fileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
        {
            using var package = new ExcelPackage(fileStream);
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();

            if (worksheet == null)
                throw new InvalidOperationException("No worksheet found in Excel file");

            var rowCount = worksheet.Dimension?.Rows ?? 0;
            var colCount = worksheet.Dimension?.Columns ?? 0;

            if (rowCount < 1)
                throw new InvalidOperationException("Excel file is empty");

            // Get headers from first row
            for (int col = 1; col <= colCount; col++)
            {
                var header = worksheet.Cells[1, col].Value?.ToString()?.Trim();
                headers.Add(header ?? $"Column{col}");
            }

            // Get all data rows for preview
            for (int row = 2; row <= rowCount; row++)
            {
                var rowData = new Dictionary<string, object?>();
                for (int col = 1; col <= colCount; col++)
                {
                    var cell = worksheet.Cells[row, col];
                    object? value = cell.Value;

                    // Handle date values
                    if (value is double doubleValue && cell.Style.Numberformat.Format.Contains("d"))
                    {
                        try
                        {
                            value = DateTime.FromOADate(doubleValue).ToString("yyyy-MM-dd");
                        }
                        catch { }
                    }

                    rowData[headers[col - 1]] = value?.ToString();
                }
                rows.Add(rowData);
            }
        }

        return new { headers, rows, totalRows = rows.Count };
    }

    public async Task<UploadHistory> ProcessUploadAsync(Stream fileStream, string fileName, string uploadedBy)
    {
        var uploadHistory = new UploadHistory
        {
            Filename = fileName,
            UploadedBy = uploadedBy,
            Status = "Processing",
            VersionTime = DateTime.UtcNow
        };

        _context.UploadHistories.Add(uploadHistory);
        await _context.SaveChangesAsync();

        try
        {
            List<CtqRisk> risks;

            if (fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                risks = await ProcessCsvAsync(fileStream, uploadedBy);
            }
            else if (fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                     fileName.EndsWith(".xls", StringComparison.OrdinalIgnoreCase))
            {
                risks = await ProcessExcelAsync(fileStream, uploadedBy);
            }
            else
            {
                throw new InvalidOperationException("Unsupported file format");
            }

            // 1. ลบ record ซ้ำภายใน Excel (เก็บเฉพาะ record สุดท้าย)
            risks = RemoveDuplicatesInFile(risks);

            // 2. ตรวจสอบ WORKING_NO + SEASON ซ้ำกับฐานข้อมูล และย้ายไป LOG table
            // ถ้าข้อมูลเหมือนเดิมทุกประการจะข้ามไม่นำเข้า (ป้องกันกดซ้ำ)
            risks = await ProcessDuplicatesAsync(risks);

            if (risks.Any())
            {
                _context.CtqRisks.AddRange(risks);
                uploadHistory.TotalRows = risks.Count;
                uploadHistory.Status = "Completed";
            }
            else
            {
                uploadHistory.TotalRows = 0;
                uploadHistory.Status = "Skipped";
                uploadHistory.ErrorMessage = "ข้อมูลซ้ำกับที่มีอยู่ในระบบแล้ว ไม่มีการนำเข้า";
            }
        }
        catch (Exception ex)
        {
            uploadHistory.Status = "Failed";
            uploadHistory.ErrorMessage = ex.Message;
        }

        await _context.SaveChangesAsync();
        return uploadHistory;
    }

    private async Task<List<CtqRisk>> ProcessCsvAsync(Stream stream, string uploadedBy)
    {
        var risks = new List<CtqRisk>();

        using var reader = new StreamReader(stream);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            HeaderValidated = null,
            MissingFieldFound = null
        };

        using var csv = new CsvReader(reader, config);

        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            var risk = CreateCtqRiskFromRecord(
                fieldGetter: (names) => GetFieldValue(csv, names),
                dateGetter: (names) => GetDateFieldValue(csv, names),
                uploadedBy: uploadedBy
            );

            if (HasRequiredData(risk))
            {
                risks.Add(risk);
            }
        }

        return risks;
    }

    private async Task<List<CtqRisk>> ProcessExcelAsync(Stream stream, string uploadedBy)
    {
        var risks = new List<CtqRisk>();

        using var package = new ExcelPackage(stream);
        var worksheet = package.Workbook.Worksheets.FirstOrDefault();

        if (worksheet == null)
            throw new InvalidOperationException("No worksheet found in Excel file");

        var rowCount = worksheet.Dimension?.Rows ?? 0;
        var colCount = worksheet.Dimension?.Columns ?? 0;

        if (rowCount < 2)
            throw new InvalidOperationException("Excel file has no data rows");

        // Get headers
        var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int col = 1; col <= colCount; col++)
        {
            var header = worksheet.Cells[1, col].Value?.ToString()?.Trim();
            if (!string.IsNullOrEmpty(header))
            {
                headers[header] = col;
            }
        }

        // Process data rows
        for (int row = 2; row <= rowCount; row++)
        {
            var currentRow = row;
            var risk = CreateCtqRiskFromRecord(
                fieldGetter: (names) => GetExcelValue(worksheet, currentRow, headers, names),
                dateGetter: (names) => GetExcelDateValue(worksheet, currentRow, headers, names),
                uploadedBy: uploadedBy
            );

            if (HasRequiredData(risk))
            {
                risks.Add(risk);
            }
        }

        return await Task.FromResult(risks);
    }

    private static CtqRisk CreateCtqRiskFromRecord(
        Func<string[], string?> fieldGetter,
        Func<string[], DateTime?> dateGetter,
        string uploadedBy)
    {
        return new CtqRisk
        {
            CtqStatus = fieldGetter(new[] { "CTQ_STATUS", "CTQ STATUS", "Status" }),
            ScprFlag = fieldGetter(new[] { "SCPR_FLAG", "SCPR FLAG", "SCPR (Y/N)", "SCPR" }),
            SourcingPriority = fieldGetter(new[] { "SOURCING_PRIORITY", "SOURCING PRIORITY" }),
            WorkingNo = fieldGetter(new[] { "Working#", "WORKING_NO", "WORKING NO", "WORKING#" }),
            CtqRiskLevel = fieldGetter(new[] { "CTQ_RISK_LEVEL", "CTQ RISK LEVEL", "CTQ Risk Level" }),
            ExternalCompliance = fieldGetter(new[] { "EXTERNAL_COMPLIANCE", "EXTERNAL COMPLIANCE" }),
            DimSafety = fieldGetter(new[] { "DIM_SAFETY", "DIM SAFETY" }),
            DimFunction = fieldGetter(new[] { "DIM_FUNCTION", "DIM FUNCTION" }),
            DimDurability = fieldGetter(new[] { "DIM_DURABILITY", "DIM DURABILITY" }),
            DimAppearance = fieldGetter(new[] { "DIM_APPEARANCE", "DIM APPEARANCE" }),
            DimColor = fieldGetter(new[] { "DIM_COLOR", "DIM COLOR" }),
            DimFitComfort = fieldGetter(new[] { "DIM_FIT_COMFORT", "DIM FIT COMFORT" }),
            AutoCtqRiskLevel = fieldGetter(new[] { "AUTO_CTQ_RISK_LEVEL", "AUTO CTQ RISK LEVEL" }),
            BrandPriority = fieldGetter(new[] { "BRAND_PRIORITY", "BRAND PRIORITY" }),
            Division = fieldGetter(new[] { "DIVISION" }),
            Season = fieldGetter(new[] { "SEASON" }),
            Milestone = fieldGetter(new[] { "MILESTONE" }),
            CtqAppliedLevel = fieldGetter(new[] { "CTQ_APPLIED_LEVEL", "CTQ APPLIED LEVEL" }),
            ArticleNo = fieldGetter(new[] { "ARTICLE_NO", "ARTICLE NO", "ARTICLE#", "Article#" }),
            ModelNameShort = fieldGetter(new[] { "MODEL_NAME_SHORT", "MODEL NAME SHORT" }),
            ProductGroup = fieldGetter(new[] { "PRODUCT_GROUP", "PRODUCT GROUP" }),
            DevelopmentType = fieldGetter(new[] { "DEVELOPMENT_TYPE", "DEVELOPMENT TYPE" }),
            SportCategory = fieldGetter(new[] { "SPORT_CATEGORY", "SPORT CATEGORY" }),
            BrandPartner = fieldGetter(new[] { "BRAND_PARTNER", "BRAND PARTNER" }),
            RetailIntroDate = dateGetter(new[] { "RETAIL_INTRO_DATE", "RETAIL INTRO DATE" }),
            BuyReadyDate = dateGetter(new[] { "BUY_READY_DATE", "BUY READY DATE" }),
            DevFactoryCode = fieldGetter(new[] { "DEV_FACTORY_CODE", "DEV FACTORY CODE" }),
            DevFactoryName = fieldGetter(new[] { "DEV_FACTORY_NAME", "DEV FACTORY NAME", "DEVELOPMENT FACTORY NAME" }),
            DevFactoryCountry = fieldGetter(new[] { "DEV_FACTORY_COUNTRY", "DEV FACTORY COUNTRY" }),
            LoDev = fieldGetter(new[] { "LO_DEV", "LO DEV" }),
            ProdFactoryCode = fieldGetter(new[] { "PROD_FACTORY_CODE", "PROD FACTORY CODE" }),
            ProdFactoryName = fieldGetter(new[] { "PROD_FACTORY_NAME", "PROD FACTORY NAME" }),
            ProdFactoryCountry = fieldGetter(new[] { "PROD_FACTORY_COUNTRY", "PROD FACTORY COUNTRY" }),
            LoProd = fieldGetter(new[] { "LO_PROD", "LO PROD" }),
            CtqNo = fieldGetter(new[] { "CTQ_NO", "CTQ NO" }),
            EmailT1 = fieldGetter(new[] { "EMAIL_T1", "EMAIL T1" }),
            EmailLod = fieldGetter(new[] { "EMAIL_LOD", "EMAIL LOD" }),
            EmailLoq = fieldGetter(new[] { "EMAIL_LOQ", "EMAIL LOQ" }),
            EmailDsoDpc = fieldGetter(new[] { "EMAIL_DSO_DPC", "EMAIL DSO DPC" }),
            EmailDq = fieldGetter(new[] { "EMAIL_DQ", "EMAIL DQ" }),
            EmailSdso = fieldGetter(new[] { "EMAIL_SDSO", "EMAIL SDSO" }),
            CreatedDt = DateTime.UtcNow,
            CreatedBy = uploadedBy,
            CtqInputFulfillment = fieldGetter(new[] { "CTQ_INPUT_FULFILLMENT", "CTQ INPUT FULFILLMENT" }),
            CtqUploadStatus = "NEW",
            FactoryAllocateStatus = fieldGetter(new[] { "FACTORY_ALLOCATE_STATUS", "FACTORY ALLOCATE STATUS" }),
            FactoryDeveloperStatus = fieldGetter(new[] { "FACTORY_DEVELOPER_STATUS", "FACTORY DEVELOPER STATUS" }),
            StyleStatus = fieldGetter(new[] { "STYLE_STATUS", "STYLE STATUS" }),
            HandoverPlanText = fieldGetter(new[] { "HANDOVER_PLAN_TEXT", "HANDOVER PLAN TEXT" }),
            AllMaterialReadyPlanText = fieldGetter(new[] { "ALL_MATERIAL_READY_PLAN_TEXT", "ALL MATERIAL READY PLAN TEXT" }),
            PreProductionPlanDate = dateGetter(new[] { "PRE_PRODUCTION_PLAN_DATE", "PRE PRODUCTION PLAN DATE" }),
            FirstProductionPlanDate = dateGetter(new[] { "FIRST_PRODUCTION_PLAN_DATE", "FIRST PRODUCTION PLAN DATE" }),
            QmReviewPlanText = fieldGetter(new[] { "QM_REVIEW_PLAN_TEXT", "QM REVIEW PLAN TEXT" }),
            QmReviewResult = fieldGetter(new[] { "QM_REVIEW_RESULT", "QM REVIEW RESULT" }),
            LoReviewPlanText = fieldGetter(new[] { "LO_REVIEW_PLAN_TEXT", "LO REVIEW PLAN TEXT" }),
            LoReviewResult = fieldGetter(new[] { "LO_REVIEW_RESULT", "LO REVIEW RESULT" }),
            BuReviewPlanText = fieldGetter(new[] { "BU_REVIEW_PLAN_TEXT", "BU REVIEW PLAN TEXT" }),
            BuReviewResult = fieldGetter(new[] { "BU_REVIEW_RESULT", "BU REVIEW RESULT" }),
            FirstProductionShipmentDate = dateGetter(new[] { "FIRST_PRODUCTION_SHIPMENT_DATE", "FIRST PRODUCTION SHIPMENT DATE" }),
            AllTestReportStatus = fieldGetter(new[] { "ALL_TEST_REPORT_STATUS", "ALL TEST REPORT STATUS" }),
            OcptStatus = fieldGetter(new[] { "OCPT_STATUS", "OCPT STATUS" }),
            DateImport = DateTime.Now
        };
    }

    private async Task<List<CtqRisk>> ProcessDuplicatesAsync(List<CtqRisk> newRisks)
    {
        // สร้าง list ของ WORKING_NO + SEASON จากข้อมูลใหม่
        var newKeys = newRisks
            .Where(r => !string.IsNullOrEmpty(r.WorkingNo) && !string.IsNullOrEmpty(r.Season))
            .Select(r => new { r.WorkingNo, r.Season })
            .Distinct()
            .ToList();

        if (!newKeys.Any()) return newRisks;

        // หา records ที่ซ้ำในฐานข้อมูล
        var duplicateRecords = new List<CtqRisk>();
        foreach (var key in newKeys)
        {
            var existing = await _context.CtqRisks
                .Where(r => r.WorkingNo == key.WorkingNo && r.Season == key.Season)
                .ToListAsync();
            duplicateRecords.AddRange(existing);
        }

        if (!duplicateRecords.Any()) return newRisks;

        // ตรวจสอบว่าข้อมูลเหมือนกันทุกประการหรือไม่ (ป้องกันกดซ้ำ)
        var risksToImport = new List<CtqRisk>();
        foreach (var newRisk in newRisks)
        {
            var existingRecord = duplicateRecords.FirstOrDefault(r =>
                r.WorkingNo == newRisk.WorkingNo && r.Season == newRisk.Season);

            if (existingRecord == null)
            {
                // ไม่มีข้อมูลเดิมในฐานข้อมูล - นำเข้าได้
                risksToImport.Add(newRisk);
            }
            else if (!IsIdenticalRecord(existingRecord, newRisk))
            {
                // ข้อมูลแตกต่างกัน - นำเข้าและย้ายของเดิมไป LOG
                risksToImport.Add(newRisk);
            }
            // ถ้าข้อมูลเหมือนกันทุกประการ จะไม่เพิ่มเข้า risksToImport (ข้ามไป)
        }

        // ถ้าไม่มีข้อมูลที่ต้องนำเข้า (กดซ้ำทั้งหมด)
        if (!risksToImport.Any()) return risksToImport;

        // หา records ที่ต้องย้ายไป LOG (เฉพาะที่มีข้อมูลใหม่จะแทนที่)
        var keysToReplace = risksToImport
            .Where(r => !string.IsNullOrEmpty(r.WorkingNo) && !string.IsNullOrEmpty(r.Season))
            .Select(r => new { r.WorkingNo, r.Season })
            .ToHashSet();

        var recordsToMove = duplicateRecords
            .Where(r => keysToReplace.Contains(new { r.WorkingNo, r.Season }))
            .ToList();

        if (!recordsToMove.Any()) return risksToImport;

        // ย้าย records ซ้ำไป LOG table
        var logRecords = recordsToMove.Select(r => new CtqRiskLog
        {
            OriginalCtqId = r.CtqId,
            CtqStatus = r.CtqStatus,
            ScprFlag = r.ScprFlag,
            SourcingPriority = r.SourcingPriority,
            WorkingNo = r.WorkingNo,
            CtqRiskLevel = r.CtqRiskLevel,
            ExternalCompliance = r.ExternalCompliance,
            DimSafety = r.DimSafety,
            DimFunction = r.DimFunction,
            DimDurability = r.DimDurability,
            DimAppearance = r.DimAppearance,
            DimColor = r.DimColor,
            DimFitComfort = r.DimFitComfort,
            AutoCtqRiskLevel = r.AutoCtqRiskLevel,
            BrandPriority = r.BrandPriority,
            Division = r.Division,
            Season = r.Season,
            Milestone = r.Milestone,
            CtqAppliedLevel = r.CtqAppliedLevel,
            ArticleNo = r.ArticleNo,
            ModelNameShort = r.ModelNameShort,
            ProductGroup = r.ProductGroup,
            DevelopmentType = r.DevelopmentType,
            SportCategory = r.SportCategory,
            BrandPartner = r.BrandPartner,
            RetailIntroDate = r.RetailIntroDate,
            BuyReadyDate = r.BuyReadyDate,
            DevFactoryCode = r.DevFactoryCode,
            DevFactoryName = r.DevFactoryName,
            DevFactoryCountry = r.DevFactoryCountry,
            LoDev = r.LoDev,
            ProdFactoryCode = r.ProdFactoryCode,
            ProdFactoryName = r.ProdFactoryName,
            ProdFactoryCountry = r.ProdFactoryCountry,
            LoProd = r.LoProd,
            CtqNo = r.CtqNo,
            EmailT1 = r.EmailT1,
            EmailLod = r.EmailLod,
            EmailLoq = r.EmailLoq,
            EmailDsoDpc = r.EmailDsoDpc,
            EmailDq = r.EmailDq,
            EmailSdso = r.EmailSdso,
            CreatedDt = r.CreatedDt,
            CreatedBy = r.CreatedBy,
            ModifiedDt = r.ModifiedDt,
            ModifiedBy = r.ModifiedBy,
            CtqInputFulfillment = r.CtqInputFulfillment,
            CtqUploadStatus = r.CtqUploadStatus,
            FactoryAllocateStatus = r.FactoryAllocateStatus,
            FactoryDeveloperStatus = r.FactoryDeveloperStatus,
            StyleStatus = r.StyleStatus,
            HandoverPlanText = r.HandoverPlanText,
            AllMaterialReadyPlanText = r.AllMaterialReadyPlanText,
            PreProductionPlanDate = r.PreProductionPlanDate,
            FirstProductionPlanDate = r.FirstProductionPlanDate,
            QmReviewPlanText = r.QmReviewPlanText,
            QmReviewResult = r.QmReviewResult,
            LoReviewPlanText = r.LoReviewPlanText,
            LoReviewResult = r.LoReviewResult,
            BuReviewPlanText = r.BuReviewPlanText,
            BuReviewResult = r.BuReviewResult,
            FirstProductionShipmentDate = r.FirstProductionShipmentDate,
            AllTestReportStatus = r.AllTestReportStatus,
            OcptStatus = r.OcptStatus,
            DateImport = r.DateImport,
            MovedDt = DateTime.Now
        }).ToList();

        // Insert ไป LOG table
        _context.CtqRiskLogs.AddRange(logRecords);

        // ลบ records ซ้ำจาก Import table
        _context.CtqRisks.RemoveRange(recordsToMove);

        await _context.SaveChangesAsync();

        return risksToImport;
    }

    private static bool IsIdenticalRecord(CtqRisk existing, CtqRisk newRecord)
    {
        // เปรียบเทียบ field สำคัญเพื่อตรวจสอบว่าข้อมูลเหมือนกันหรือไม่
        return existing.CtqStatus == newRecord.CtqStatus &&
               existing.ScprFlag == newRecord.ScprFlag &&
               existing.SourcingPriority == newRecord.SourcingPriority &&
               existing.CtqRiskLevel == newRecord.CtqRiskLevel &&
               existing.ExternalCompliance == newRecord.ExternalCompliance &&
               existing.DimSafety == newRecord.DimSafety &&
               existing.DimFunction == newRecord.DimFunction &&
               existing.DimDurability == newRecord.DimDurability &&
               existing.DimAppearance == newRecord.DimAppearance &&
               existing.DimColor == newRecord.DimColor &&
               existing.DimFitComfort == newRecord.DimFitComfort &&
               existing.AutoCtqRiskLevel == newRecord.AutoCtqRiskLevel &&
               existing.BrandPriority == newRecord.BrandPriority &&
               existing.Division == newRecord.Division &&
               existing.Milestone == newRecord.Milestone &&
               existing.CtqAppliedLevel == newRecord.CtqAppliedLevel &&
               existing.ArticleNo == newRecord.ArticleNo &&
               existing.ModelNameShort == newRecord.ModelNameShort &&
               existing.ProductGroup == newRecord.ProductGroup &&
               existing.DevelopmentType == newRecord.DevelopmentType &&
               existing.SportCategory == newRecord.SportCategory &&
               existing.BrandPartner == newRecord.BrandPartner &&
               existing.RetailIntroDate == newRecord.RetailIntroDate &&
               existing.BuyReadyDate == newRecord.BuyReadyDate &&
               existing.DevFactoryCode == newRecord.DevFactoryCode &&
               existing.DevFactoryName == newRecord.DevFactoryName &&
               existing.DevFactoryCountry == newRecord.DevFactoryCountry &&
               existing.LoDev == newRecord.LoDev &&
               existing.ProdFactoryCode == newRecord.ProdFactoryCode &&
               existing.ProdFactoryName == newRecord.ProdFactoryName &&
               existing.ProdFactoryCountry == newRecord.ProdFactoryCountry &&
               existing.LoProd == newRecord.LoProd &&
               existing.CtqNo == newRecord.CtqNo &&
               existing.EmailT1 == newRecord.EmailT1 &&
               existing.EmailLod == newRecord.EmailLod &&
               existing.EmailLoq == newRecord.EmailLoq &&
               existing.EmailDsoDpc == newRecord.EmailDsoDpc &&
               existing.EmailDq == newRecord.EmailDq &&
               existing.EmailSdso == newRecord.EmailSdso &&
               existing.CtqInputFulfillment == newRecord.CtqInputFulfillment &&
               existing.FactoryAllocateStatus == newRecord.FactoryAllocateStatus &&
               existing.FactoryDeveloperStatus == newRecord.FactoryDeveloperStatus &&
               existing.StyleStatus == newRecord.StyleStatus &&
               existing.HandoverPlanText == newRecord.HandoverPlanText &&
               existing.AllMaterialReadyPlanText == newRecord.AllMaterialReadyPlanText &&
               existing.PreProductionPlanDate == newRecord.PreProductionPlanDate &&
               existing.FirstProductionPlanDate == newRecord.FirstProductionPlanDate &&
               existing.QmReviewPlanText == newRecord.QmReviewPlanText &&
               existing.QmReviewResult == newRecord.QmReviewResult &&
               existing.LoReviewPlanText == newRecord.LoReviewPlanText &&
               existing.LoReviewResult == newRecord.LoReviewResult &&
               existing.BuReviewPlanText == newRecord.BuReviewPlanText &&
               existing.BuReviewResult == newRecord.BuReviewResult &&
               existing.FirstProductionShipmentDate == newRecord.FirstProductionShipmentDate &&
               existing.AllTestReportStatus == newRecord.AllTestReportStatus &&
               existing.OcptStatus == newRecord.OcptStatus;
    }

    private static List<CtqRisk> RemoveDuplicatesInFile(List<CtqRisk> risks)
    {
        // Group by WORKING_NO + SEASON แล้วเก็บเฉพาะ record สุดท้าย
        return risks
            .GroupBy(r => new { r.WorkingNo, r.Season })
            .Select(g => g.Last())
            .ToList();
    }

    private static bool HasRequiredData(CtqRisk risk)
    {
        return !string.IsNullOrEmpty(risk.ArticleNo) ||
               !string.IsNullOrEmpty(risk.ModelNameShort) ||
               !string.IsNullOrEmpty(risk.CtqStatus);
    }

    private static string? GetFieldValue(CsvReader csv, params string[] fieldNames)
    {
        foreach (var fieldName in fieldNames)
        {
            try
            {
                var value = csv.GetField(fieldName);
                if (!string.IsNullOrEmpty(value))
                    return value;
            }
            catch
            {
                // Field not found, try next
            }
        }
        return null;
    }

    private static DateTime? GetDateFieldValue(CsvReader csv, params string[] fieldNames)
    {
        var value = GetFieldValue(csv, fieldNames);
        if (string.IsNullOrEmpty(value)) return null;

        if (DateTime.TryParse(value, out var date))
            return date;

        return null;
    }

    private static string? GetExcelValue(ExcelWorksheet worksheet, int row, Dictionary<string, int> headers, params string[] fieldNames)
    {
        foreach (var fieldName in fieldNames)
        {
            if (headers.TryGetValue(fieldName, out int col))
            {
                var value = worksheet.Cells[row, col].Value?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(value))
                    return value;
            }
        }
        return null;
    }

    private static DateTime? GetExcelDateValue(ExcelWorksheet worksheet, int row, Dictionary<string, int> headers, params string[] fieldNames)
    {
        foreach (var fieldName in fieldNames)
        {
            if (headers.TryGetValue(fieldName, out int col))
            {
                var cell = worksheet.Cells[row, col];
                if (cell.Value != null)
                {
                    // Try to get date directly from Excel
                    if (cell.Value is DateTime dateValue)
                        return dateValue;

                    // Try to parse from OADate (Excel stores dates as double)
                    if (cell.Value is double doubleValue)
                    {
                        try
                        {
                            return DateTime.FromOADate(doubleValue);
                        }
                        catch { }
                    }

                    // Try to parse from string
                    var stringValue = cell.Value.ToString();
                    if (!string.IsNullOrEmpty(stringValue) && DateTime.TryParse(stringValue, out var parsedDate))
                        return parsedDate;
                }
            }
        }
        return null;
    }
}
