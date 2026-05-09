using System.ComponentModel.DataAnnotations;

namespace FinReport.Core.ViewModel
{
    public class MetricDTO
    {
        public Guid Id { get; set; }
        public Guid? GroupId { get; set; }
        public string? GroupName { get; set; }
        public Guid? IndustryId { get; set; }
        public string? IndustryCode { get; set; }
        public string MetricCode { get; set; } = null!;
        public string MetricNameVi { get; set; } = null!; // Đổi tên cho chuẩn DB
        public string? MetricNameEn { get; set; }
        public string? Description { get; set; }
        public string? Unit { get; set; }
        public int? DisplayOrder { get; set; }
        public bool? IsAutoCalculated { get; set; }
        public string? Formula { get; set; }
        public string? Explanation { get; set; }
    }

    public class CreateMetricRequest
    {
        [Required] public string MetricCode { get; set; } = null!;
        [Required] public string MetricNameVi { get; set; } = null!;
        public string? MetricNameEn { get; set; }
        public string? Description { get; set; }
        public Guid? GroupId { get; set; }
        public Guid? IndustryId { get; set; }
        public string Unit { get; set; } = "VND";
        public int? DisplayOrder { get; set; }
        public bool IsAutoCalculated { get; set; } = false;
        public string? Formula { get; set; }
        public string? Explanation { get; set; }
    }

    public class UpdateMetricRequest
    {
        [Required] public string MetricNameVi { get; set; } = null!;
        public string? MetricNameEn { get; set; }
        public string? Description { get; set; }
        public Guid? GroupId { get; set; }
        public Guid? IndustryId { get; set; }
        public string? Unit { get; set; }
        public int? DisplayOrder { get; set; }
        public bool IsAutoCalculated { get; set; }
        public string? Formula { get; set; }
        public string? Explanation { get; set; }
    }
}