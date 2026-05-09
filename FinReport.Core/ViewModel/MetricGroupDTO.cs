using System.ComponentModel.DataAnnotations;

namespace FinReport.Core.ViewModel
{
    public class MetricGroupDTO
    {
        public Guid Id { get; set; }
        public string GroupName { get; set; } = null!;
        public int? DisplayOrder { get; set; }
    }

    public class CreateMetricGroupRequest
    {
        [Required] public string GroupName { get; set; } = null!;
        public int? DisplayOrder { get; set; }
    }

    public class UpdateMetricGroupRequest
    {
        [Required] public string GroupName { get; set; } = null!;
        public int? DisplayOrder { get; set; }
    }
}