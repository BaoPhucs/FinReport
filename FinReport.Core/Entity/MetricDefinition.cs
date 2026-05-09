using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class MetricDefinition
{
    [Key]
    public Guid Id { get; set; }
    public Guid? GroupId { get; set; }
    public Guid? IndustryId { get; set; }
    [StringLength(50)]
    public string MetricCode { get; set; } = null!;
    [StringLength(255)]
    public string MetricNameVi { get; set; } = null!;
    [StringLength(255)]
    public string? MetricNameEn { get; set; }
    [StringLength(50)]
    public string? Unit { get; set; }
    public string? Description { get; set; }
    public int? DisplayOrder { get; set; }

    // Gộp từ Validation Formula cũ
    public bool? IsAutoCalculated { get; set; }
    public string? Formula { get; set; }
    public string? Explanation { get; set; }

    [ForeignKey("GroupId")]
    [InverseProperty("MetricDefinitions")]
    public virtual MetricGroup? Group { get; set; }

    [ForeignKey("IndustryId")]
    [InverseProperty("MetricDefinitions")]
    public virtual Industry? Industry { get; set; }

    [InverseProperty("MetricCodeNavigation")]
    public virtual ICollection<ReportDetail> ReportDetails { get; set; } = new List<ReportDetail>();
}