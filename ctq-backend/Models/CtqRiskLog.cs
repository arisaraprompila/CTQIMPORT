using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CtqApi.Models;

[Table("FL_CTQ_Import_LOG")]
public class CtqRiskLog
{
    [Key]
    [Column("LOG_ID")]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long LogId { get; set; }

    [Column("CTQ_ID")]
    public long? OriginalCtqId { get; set; }

    [Column("CTQ_STATUS")]
    [MaxLength(255)]
    public string? CtqStatus { get; set; }

    [Column("SCPR_FLAG")]
    [MaxLength(255)]
    public string? ScprFlag { get; set; }

    [Column("SOURCING_PRIORITY")]
    [MaxLength(255)]
    public string? SourcingPriority { get; set; }

    [Column("WORKING_NO")]
    [MaxLength(255)]
    public string? WorkingNo { get; set; }

    [Column("CTQ_RISK_LEVEL")]
    [MaxLength(255)]
    public string? CtqRiskLevel { get; set; }

    [Column("EXTERNAL_COMPLIANCE")]
    [MaxLength(255)]
    public string? ExternalCompliance { get; set; }

    [Column("DIM_SAFETY")]
    [MaxLength(255)]
    public string? DimSafety { get; set; }

    [Column("DIM_FUNCTION")]
    [MaxLength(255)]
    public string? DimFunction { get; set; }

    [Column("DIM_DURABILITY")]
    [MaxLength(255)]
    public string? DimDurability { get; set; }

    [Column("DIM_APPEARANCE")]
    [MaxLength(255)]
    public string? DimAppearance { get; set; }

    [Column("DIM_COLOR")]
    [MaxLength(255)]
    public string? DimColor { get; set; }

    [Column("DIM_FIT_COMFORT")]
    [MaxLength(255)]
    public string? DimFitComfort { get; set; }

    [Column("AUTO_CTQ_RISK_LEVEL")]
    [MaxLength(255)]
    public string? AutoCtqRiskLevel { get; set; }

    [Column("BRAND_PRIORITY")]
    [MaxLength(255)]
    public string? BrandPriority { get; set; }

    [Column("DIVISION")]
    [MaxLength(255)]
    public string? Division { get; set; }

    [Column("SEASON")]
    [MaxLength(255)]
    public string? Season { get; set; }

    [Column("MILESTONE")]
    [MaxLength(255)]
    public string? Milestone { get; set; }

    [Column("CTQ_APPLIED_LEVEL")]
    [MaxLength(255)]
    public string? CtqAppliedLevel { get; set; }

    [Column("ARTICLE_NO")]
    [MaxLength(255)]
    public string? ArticleNo { get; set; }

    [Column("MODEL_NAME_SHORT")]
    [MaxLength(255)]
    public string? ModelNameShort { get; set; }

    [Column("PRODUCT_GROUP")]
    [MaxLength(255)]
    public string? ProductGroup { get; set; }

    [Column("DEVELOPMENT_TYPE")]
    [MaxLength(255)]
    public string? DevelopmentType { get; set; }

    [Column("SPORT_CATEGORY")]
    [MaxLength(255)]
    public string? SportCategory { get; set; }

    [Column("BRAND_PARTNER")]
    [MaxLength(255)]
    public string? BrandPartner { get; set; }

    [Column("RETAIL_INTRO_DATE")]
    public DateTime? RetailIntroDate { get; set; }

    [Column("BUY_READY_DATE")]
    public DateTime? BuyReadyDate { get; set; }

    [Column("DEV_FACTORY_CODE")]
    [MaxLength(255)]
    public string? DevFactoryCode { get; set; }

    [Column("DEV_FACTORY_NAME")]
    [MaxLength(255)]
    public string? DevFactoryName { get; set; }

    [Column("DEV_FACTORY_COUNTRY")]
    [MaxLength(255)]
    public string? DevFactoryCountry { get; set; }

    [Column("LO_DEV")]
    [MaxLength(255)]
    public string? LoDev { get; set; }

    [Column("PROD_FACTORY_CODE")]
    [MaxLength(255)]
    public string? ProdFactoryCode { get; set; }

    [Column("PROD_FACTORY_NAME")]
    [MaxLength(255)]
    public string? ProdFactoryName { get; set; }

    [Column("PROD_FACTORY_COUNTRY")]
    [MaxLength(255)]
    public string? ProdFactoryCountry { get; set; }

    [Column("LO_PROD")]
    [MaxLength(255)]
    public string? LoProd { get; set; }

    [Column("CTQ_NO")]
    [MaxLength(255)]
    public string? CtqNo { get; set; }

    [Column("EMAIL_T1")]
    [MaxLength(255)]
    public string? EmailT1 { get; set; }

    [Column("EMAIL_LOD")]
    [MaxLength(255)]
    public string? EmailLod { get; set; }

    [Column("EMAIL_LOQ")]
    [MaxLength(255)]
    public string? EmailLoq { get; set; }

    [Column("EMAIL_DSO_DPC")]
    [MaxLength(255)]
    public string? EmailDsoDpc { get; set; }

    [Column("EMAIL_DQ")]
    [MaxLength(255)]
    public string? EmailDq { get; set; }

    [Column("EMAIL_SDSO")]
    [MaxLength(255)]
    public string? EmailSdso { get; set; }

    [Column("CREATED_DT")]
    public DateTime? CreatedDt { get; set; }

    [Column("CREATED_BY")]
    [MaxLength(255)]
    public string? CreatedBy { get; set; }

    [Column("MODIFIED_DT")]
    public DateTime? ModifiedDt { get; set; }

    [Column("MODIFIED_BY")]
    [MaxLength(255)]
    public string? ModifiedBy { get; set; }

    [Column("CTQ_INPUT_FULFILLMENT")]
    [MaxLength(255)]
    public string? CtqInputFulfillment { get; set; }

    [Column("CTQ_UPLOAD_STATUS")]
    [MaxLength(255)]
    public string? CtqUploadStatus { get; set; }

    [Column("FACTORY_ALLOCATE_STATUS")]
    [MaxLength(255)]
    public string? FactoryAllocateStatus { get; set; }

    [Column("FACTORY_DEVELOPER_STATUS")]
    [MaxLength(255)]
    public string? FactoryDeveloperStatus { get; set; }

    [Column("STYLE_STATUS")]
    [MaxLength(255)]
    public string? StyleStatus { get; set; }

    [Column("HANDOVER_PLAN_TEXT")]
    [MaxLength(255)]
    public string? HandoverPlanText { get; set; }

    [Column("ALL_MATERIAL_READY_PLAN_TEXT")]
    [MaxLength(255)]
    public string? AllMaterialReadyPlanText { get; set; }

    [Column("PRE_PRODUCTION_PLAN_DATE")]
    public DateTime? PreProductionPlanDate { get; set; }

    [Column("FIRST_PRODUCTION_PLAN_DATE")]
    public DateTime? FirstProductionPlanDate { get; set; }

    [Column("QM_REVIEW_PLAN_TEXT")]
    [MaxLength(255)]
    public string? QmReviewPlanText { get; set; }

    [Column("QM_REVIEW_RESULT")]
    [MaxLength(255)]
    public string? QmReviewResult { get; set; }

    [Column("LO_REVIEW_PLAN_TEXT")]
    [MaxLength(255)]
    public string? LoReviewPlanText { get; set; }

    [Column("LO_REVIEW_RESULT")]
    [MaxLength(255)]
    public string? LoReviewResult { get; set; }

    [Column("BU_REVIEW_PLAN_TEXT")]
    [MaxLength(255)]
    public string? BuReviewPlanText { get; set; }

    [Column("BU_REVIEW_RESULT")]
    [MaxLength(255)]
    public string? BuReviewResult { get; set; }

    [Column("FIRST_PRODUCTION_SHIPMENT_DATE")]
    public DateTime? FirstProductionShipmentDate { get; set; }

    [Column("ALL_TEST_REPORT_STATUS")]
    [MaxLength(255)]
    public string? AllTestReportStatus { get; set; }

    [Column("OCPT_STATUS")]
    [MaxLength(255)]
    public string? OcptStatus { get; set; }

    [Column("DATEIMPORT")]
    public DateTime? DateImport { get; set; }

    [Column("MOVED_DT")]
    public DateTime? MovedDt { get; set; }
}
