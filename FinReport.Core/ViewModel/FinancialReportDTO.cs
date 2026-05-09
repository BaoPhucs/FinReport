using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class FinancialReportDTO
    {
        public Guid Id { get; set; }
        public Guid CompanyId { get; set; }

        public string? CompanyName { get; set; }
        public string? Ticker { get; set; } 

        public int ReportYear { get; set; }
        public int ReportPeriod { get; set; }
        public string PeriodType { get; set; } = string.Empty;

        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty; 

        public int TotalPages { get; set; }

        public DateTime UploadedAt { get; set; }
        public Guid? UploadedBy { get; set; }

        public string? UploadedByUsername { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class RejectRequest
    {
        public string Reason { get; set; }
    }

    public class UpdateReportStatusRequest
    {
        [Required]
        // Giá trị nhận vào: "PendingApproval", "Approved", "Rejected"
        public string TargetStatus { get; set; } = null!;

        // Chỉ bắt buộc khi TargetStatus = "Rejected"
        public string? Reason { get; set; }
    }
}
