using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class ReportDetailDTO
    {
        public Guid ReportId { get; set; }
        public string Ticker { get; set; }
        public string FileName { get; set; }
        public string CompanyName { get; set; } // Lấy từ bảng Company
        public int Year { get; set; }
        public string Status { get; set; }
        public DateTime? UploadedAt { get; set; }
        public Guid? UploadedBy { get; set; }
        public int Period { get; set; }
        public string PeriodType { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }

        // Danh sách các chỉ số AI bóc tách được
        public List<ExtractedDataDTO> Details { get; set; }
    }

    public class ExtractedDataDTO
    {
        public string MetricCode { get; set; }
        public string MetricName { get; set; }
        public decimal? AiValue { get; set; }
        public float? Confidence { get; set; }
        public decimal? FinalValue {get; set;}
        public bool? IsVerified { get; set; }
        public string ValidationMessage { get; set; }
        public string BoundingBox { get; set; }
        public int PageNumber { get; set; }
    }

    public class RejectReportRequest
    {
        public string Reason { get; set; }
    }
}
