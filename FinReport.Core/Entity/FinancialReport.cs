using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class FinancialReport
{
    [Key]
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public int ReportYear { get; set; }
    public int ReportPeriod { get; set; }
    [StringLength(20)]
    public string? PeriodType { get; set; }
    [StringLength(500)]
    public string FileUrl { get; set; } = null!;
    [StringLength(255)]
    public string? FileName { get; set; }
    public int? TotalPages { get; set; }
    [StringLength(50)]
    public string? Status { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? UploadedBy { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTime? UploadedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }

    [ForeignKey("ApprovedBy")]
    public virtual AppUser? ApprovedByNavigation { get; set; }
    [ForeignKey("CompanyId")]
    [InverseProperty("FinancialReports")]
    public virtual Company Company { get; set; } = null!;
    [ForeignKey("UploadedBy")]
    public virtual AppUser? UploadedByNavigation { get; set; }

    [InverseProperty("Report")]
    public virtual ICollection<ReportDetail> ReportDetails { get; set; } = new List<ReportDetail>();
}