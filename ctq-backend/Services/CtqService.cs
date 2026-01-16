using CtqApi.Data;
using CtqApi.Models.DTOs;
using Microsoft.EntityFrameworkCore;

namespace CtqApi.Services;

public class CtqService : ICtqService
{
    private readonly CtqDbContext _context;

    public CtqService(CtqDbContext context)
    {
        _context = context;
    }

    public async Task<List<CtqRiskDto>> GetAllRisksAsync()
    {
        return await _context.CtqRisks
            .OrderByDescending(r => r.CreatedDt)
            .Select(r => new CtqRiskDto
            {
                CtqId = r.CtqId,
                CtqStatus = r.CtqStatus,
                ScprFlag = r.ScprFlag,
                CtqRiskLevel = r.CtqRiskLevel,
                ArticleNo = r.ArticleNo,
                ModelNameShort = r.ModelNameShort,
                Season = r.Season,
                DevFactoryName = r.DevFactoryName,
                RetailIntroDate = r.RetailIntroDate,
                Division = r.Division,
                ProductGroup = r.ProductGroup,
                DevelopmentType = r.DevelopmentType,
                BrandPartner = r.BrandPartner,
                CtqUploadStatus = r.CtqUploadStatus,
                CreatedDt = r.CreatedDt,
                CreatedBy = r.CreatedBy
            })
            .ToListAsync();
    }

    public async Task<CtqRiskDetailDto?> GetRiskByIdAsync(long id)
    {
        var risk = await _context.CtqRisks.FindAsync(id);
        if (risk == null) return null;

        return new CtqRiskDetailDto
        {
            CtqId = risk.CtqId,
            CtqStatus = risk.CtqStatus,
            ScprFlag = risk.ScprFlag,
            SourcingPriority = risk.SourcingPriority,
            WorkingNo = risk.WorkingNo,
            CtqRiskLevel = risk.CtqRiskLevel,
            ExternalCompliance = risk.ExternalCompliance,
            DimSafety = risk.DimSafety,
            DimFunction = risk.DimFunction,
            DimDurability = risk.DimDurability,
            DimAppearance = risk.DimAppearance,
            DimColor = risk.DimColor,
            DimFitComfort = risk.DimFitComfort,
            AutoCtqRiskLevel = risk.AutoCtqRiskLevel,
            BrandPriority = risk.BrandPriority,
            Division = risk.Division,
            Season = risk.Season,
            Milestone = risk.Milestone,
            CtqAppliedLevel = risk.CtqAppliedLevel,
            ArticleNo = risk.ArticleNo,
            ModelNameShort = risk.ModelNameShort,
            ProductGroup = risk.ProductGroup,
            DevelopmentType = risk.DevelopmentType,
            SportCategory = risk.SportCategory,
            BrandPartner = risk.BrandPartner,
            RetailIntroDate = risk.RetailIntroDate,
            BuyReadyDate = risk.BuyReadyDate,
            DevFactoryCode = risk.DevFactoryCode,
            DevFactoryName = risk.DevFactoryName,
            DevFactoryCountry = risk.DevFactoryCountry,
            LoDev = risk.LoDev,
            ProdFactoryCode = risk.ProdFactoryCode,
            ProdFactoryName = risk.ProdFactoryName,
            ProdFactoryCountry = risk.ProdFactoryCountry,
            LoProd = risk.LoProd,
            CtqNo = risk.CtqNo,
            CreatedDt = risk.CreatedDt,
            CreatedBy = risk.CreatedBy,
            ModifiedDt = risk.ModifiedDt,
            ModifiedBy = risk.ModifiedBy,
            CtqUploadStatus = risk.CtqUploadStatus,
            StyleStatus = risk.StyleStatus
        };
    }

    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync()
    {
        var risks = await _context.CtqRisks.ToListAsync();

        return new DashboardSummaryDto
        {
            Total = risks.Count,
            HighRisk = risks.Count(r => r.CtqRiskLevel?.ToUpper() == "HIGH"),
            MediumRisk = risks.Count(r => r.CtqRiskLevel?.ToUpper() == "MEDIUM"),
            LowRisk = risks.Count(r => r.CtqRiskLevel?.ToUpper() == "LOW")
        };
    }

    public async Task<List<UploadHistoryDto>> GetUploadHistoryAsync()
    {
        return await _context.UploadHistories
            .OrderByDescending(h => h.VersionTime)
            .Select(h => new UploadHistoryDto
            {
                Id = h.Id,
                Filename = h.Filename,
                UploadedBy = h.UploadedBy,
                TotalRows = h.TotalRows,
                Status = h.Status,
                VersionTime = h.VersionTime
            })
            .ToListAsync();
    }

    public async Task<UploadHistoryDto?> GetUploadHistoryByIdAsync(int id)
    {
        var history = await _context.UploadHistories.FindAsync(id);
        if (history == null) return null;

        return new UploadHistoryDto
        {
            Id = history.Id,
            Filename = history.Filename,
            UploadedBy = history.UploadedBy,
            TotalRows = history.TotalRows,
            Status = history.Status,
            VersionTime = history.VersionTime
        };
    }

    public async Task<bool> DeleteUploadHistoryAsync(int id)
    {
        var history = await _context.UploadHistories.FindAsync(id);
        if (history == null) return false;

        _context.UploadHistories.Remove(history);
        await _context.SaveChangesAsync();
        return true;
    }
}
