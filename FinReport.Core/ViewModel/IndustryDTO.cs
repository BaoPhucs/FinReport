using System.ComponentModel.DataAnnotations;

namespace FinReport.Core.ViewModel
{
    public class IndustryDTO
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = null!;
        public string NameVi { get; set; } = null!;
        public string? NameEn { get; set; }
        public string? Description { get; set; }
    }

    public class CreateIndustryRequest
    {
        [Required] public string Code { get; set; } = null!;
        [Required] public string NameVi { get; set; } = null!;
        public string? NameEn { get; set; }
        public string? Description { get; set; }
    }

    public class UpdateIndustryRequest
    {
        public string NameVi { get; set; } = null!;
        public string? NameEn { get; set; }
        public string? Description { get; set; }
    }
}