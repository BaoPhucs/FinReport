using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FinReport.Core.ViewModel
{
    // Dữ liệu User gửi lên để yêu cầu AI phân tích
    public class GenerateAnalysisRequest
    {
        public Guid? CompanyId { get; set; } 

        public List<Guid>? ReportIds { get; set; } = new List<Guid>();

        public List<string>? MetricCodes { get; set; } = new List<string>();

        [Required]
        public string UserPrompt { get; set; } = null!;
    }

    public class AnalysisReportDTO
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = null!;
        public string? Content { get; set; }
        public DateTime? CreatedAt { get; set; }

        public string? ReportIdsJson { get; set; }
        public string? MetricCodesJson { get; set; }
        public string? UserPrompt { get; set; }
    }
}