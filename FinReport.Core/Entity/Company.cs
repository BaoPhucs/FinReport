using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinReport.Core.Entity;

public partial class Company
{
    [Key]
    public Guid Id { get; set; }
    public Guid? IndustryId { get; set; } // THÊM MỚI
    [StringLength(10)]
    public string Ticker { get; set; } = null!;
    [StringLength(255)]
    public string CompanyName { get; set; } = null!;
    [StringLength(10)]
    public string? StockExchange { get; set; }
    [StringLength(255)]
    public string? Website { get; set; }
    public string? Description { get; set; }

    [ForeignKey("IndustryId")]
    [InverseProperty("Companies")]
    public virtual Industry? Industry { get; set; } // THÊM MỚI

    [InverseProperty("Company")]
    public virtual ICollection<FinancialReport> FinancialReports { get; set; } = new List<FinancialReport>();
}