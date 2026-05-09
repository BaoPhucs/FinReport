using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class AnalysisReport
{
    [Key]
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    [StringLength(500)]
    public string Title { get; set; } = null!;
    public string? Content { get; set; }
    public DateTime? CreatedAt { get; set; }

    [ForeignKey("UserId")]
    public virtual AppUser? User { get; set; }

    [InverseProperty("AnalysisReport")]
    public virtual AnalysisReportConfig? Config { get; set; }
}
