using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class ReportDetail
{
    [Key]
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    [StringLength(50)]
    public string MetricCode { get; set; } = null!;

    public decimal? FinalValue { get; set; }
    public string? TextValue { get; set; }
    public bool? IsMathMatched { get; set; }

    public decimal? AiExtractedValue { get; set; }
    public double? ConfidenceScore { get; set; }
    public string? BoundingBoxJson { get; set; }
    public int? PageNumber { get; set; }

    public decimal? ToolCalculatedValue { get; set; }
    public string? ValidationMessage { get; set; }
    public bool? IsVerified { get; set; }
    public string? StaffNote { get; set; }

    [ForeignKey("MetricCode")]
    [InverseProperty("ReportDetails")]
    public virtual MetricDefinition MetricCodeNavigation { get; set; } = null!;

    [ForeignKey("ReportId")]
    [InverseProperty("ReportDetails")]
    public virtual FinancialReport Report { get; set; } = null!;
}