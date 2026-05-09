using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class Industry
{
    [Key]
    public Guid Id { get; set; }
    [StringLength(50)]
    public string Code { get; set; } = null!;
    [StringLength(255)]
    public string NameVi { get; set; } = null!;
    [StringLength(255)]
    public string? NameEn { get; set; }
    public string? Description { get; set; }

    [InverseProperty("Industry")]
    public virtual ICollection<Company> Companies { get; set; } = new List<Company>();
    [InverseProperty("Industry")]
    public virtual ICollection<MetricDefinition> MetricDefinitions { get; set; } = new List<MetricDefinition>();
}