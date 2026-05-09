using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class MetricGroup
{
    [Key]
    public Guid Id { get; set; }
    [StringLength(255)]
    public string GroupName { get; set; } = null!;
    public int? DisplayOrder { get; set; }

    [InverseProperty("Group")]
    public virtual ICollection<MetricDefinition> MetricDefinitions { get; set; } = new List<MetricDefinition>();
}