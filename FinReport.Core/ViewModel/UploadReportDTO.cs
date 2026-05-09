using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class UploadReportDTO
    {
        [Required(ErrorMessage = "Company ID is required")]
        public Guid CompanyId { get; set; }

        [Required(ErrorMessage = "Year is required")]
        [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100")]
        public int Year { get; set; }

        [Required(ErrorMessage = "Period is required")]
        [Range(0, 4, ErrorMessage = "Period must be 1-4 (Quarter) or 0 (Yearly)")]
        public int Period { get; set; }

        [Required(ErrorMessage = "Period Type is required")]
        [RegularExpression("^(Quarterly|Yearly)$", ErrorMessage = "PeriodType must be 'Quarterly' or 'Yearly'")]
        public string PeriodType { get; set; } = "Quarterly"; 

        [Required(ErrorMessage = "File is required")]
        public IFormFile File { get; set; } = null!;
    }
}
