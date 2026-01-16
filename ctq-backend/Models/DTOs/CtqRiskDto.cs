namespace CtqApi.Models.DTOs;

public class CtqRiskDto
{
    public long CtqId { get; set; }
    public string? CtqStatus { get; set; }
    public string? ScprFlag { get; set; }
    public string? CtqRiskLevel { get; set; }
    public string? ArticleNo { get; set; }
    public string? ModelNameShort { get; set; }
    public string? Season { get; set; }
    public string? DevFactoryName { get; set; }
    public DateTime? RetailIntroDate { get; set; }
    public string? Division { get; set; }
    public string? ProductGroup { get; set; }
    public string? DevelopmentType { get; set; }
    public string? BrandPartner { get; set; }
    public string? CtqUploadStatus { get; set; }
    public DateTime? CreatedDt { get; set; }
    public string? CreatedBy { get; set; }
}

public class CtqRiskDetailDto
{
    public long CtqId { get; set; }
    public string? CtqStatus { get; set; }
    public string? ScprFlag { get; set; }
    public string? SourcingPriority { get; set; }
    public string? WorkingNo { get; set; }
    public string? CtqRiskLevel { get; set; }
    public string? ExternalCompliance { get; set; }
    public string? DimSafety { get; set; }
    public string? DimFunction { get; set; }
    public string? DimDurability { get; set; }
    public string? DimAppearance { get; set; }
    public string? DimColor { get; set; }
    public string? DimFitComfort { get; set; }
    public string? AutoCtqRiskLevel { get; set; }
    public string? BrandPriority { get; set; }
    public string? Division { get; set; }
    public string? Season { get; set; }
    public string? Milestone { get; set; }
    public string? CtqAppliedLevel { get; set; }
    public string? ArticleNo { get; set; }
    public string? ModelNameShort { get; set; }
    public string? ProductGroup { get; set; }
    public string? DevelopmentType { get; set; }
    public string? SportCategory { get; set; }
    public string? BrandPartner { get; set; }
    public DateTime? RetailIntroDate { get; set; }
    public DateTime? BuyReadyDate { get; set; }
    public string? DevFactoryCode { get; set; }
    public string? DevFactoryName { get; set; }
    public string? DevFactoryCountry { get; set; }
    public string? LoDev { get; set; }
    public string? ProdFactoryCode { get; set; }
    public string? ProdFactoryName { get; set; }
    public string? ProdFactoryCountry { get; set; }
    public string? LoProd { get; set; }
    public string? CtqNo { get; set; }
    public DateTime? CreatedDt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? ModifiedDt { get; set; }
    public string? ModifiedBy { get; set; }
    public string? CtqUploadStatus { get; set; }
    public string? StyleStatus { get; set; }
}

public class UploadHistoryDto
{
    public int Id { get; set; }
    public string Filename { get; set; } = string.Empty;
    public string? UploadedBy { get; set; }
    public int TotalRows { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime VersionTime { get; set; }
}

public class DashboardSummaryDto
{
    public int Total { get; set; }
    public int HighRisk { get; set; }
    public int MediumRisk { get; set; }
    public int LowRisk { get; set; }
}
