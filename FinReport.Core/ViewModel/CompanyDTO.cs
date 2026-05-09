using System.ComponentModel.DataAnnotations;

namespace FinReport.Core.ViewModel
{
    public class CompanyDTO
    {
        public Guid Id { get; set; }
        public Guid? IndustryId { get; set; } // Thay đổi ở đây
        public string? IndustryName { get; set; } // Tên ngành để hiển thị FE
        public string Ticker { get; set; } = null!;
        public string CompanyName { get; set; } = null!;
        public string? StockExchange { get; set; }
        public string? Website { get; set; }
        public string? Description { get; set; }
    }

    public class CreateCompanyRequest
    {
        [Required, StringLength(10)] public string Ticker { get; set; } = null!;
        [Required, StringLength(255)] public string CompanyName { get; set; } = null!;
        public Guid? IndustryId { get; set; } // Thay đổi ở đây
        public string? StockExchange { get; set; }
        public string? Website { get; set; }
        public string? Description { get; set; }
    }

    public class UpdateCompanyRequest
    {
        public string CompanyName { get; set; } = null!;
        public Guid? IndustryId { get; set; } // Thay đổi ở đây
        public string? StockExchange { get; set; }
        public string? Website { get; set; }
        public string? Description { get; set; }
    }
}