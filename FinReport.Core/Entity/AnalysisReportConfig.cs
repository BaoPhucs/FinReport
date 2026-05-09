using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class AnalysisReportConfig
{
    [Key]
    public Guid Id { get; set; }
    public Guid AnalysisReportId { get; set; }
    public string? ReportIdsJson { get; set; }
    public string? MetricCodesJson { get; set; }
    public string? UserPrompt { get; set; }

    [ForeignKey("AnalysisReportId")]
    [InverseProperty("Config")]
    public virtual AnalysisReport AnalysisReport { get; set; } = null!;
}