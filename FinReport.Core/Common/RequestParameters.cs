using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Common
{
    public abstract class RequestParameters
    {
        const int MaxPageSize = 50;
        public int PageNumber { get; set; } = 1;

        private int _pageSize = 10;
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = (value > MaxPageSize) ? MaxPageSize : value;
        }

        public string? SearchTerm { get; set; } 
        public string? SortBy { get; set; }     
        public bool IsDescending { get; set; } = false; 
    }

    public class CompanyRequestParameters : RequestParameters
    {
        public string? Ticker { get; set; }
        public string? CompanyName { get; set; } 
        public string? IndustryCode { get; set; }  
        public string? StockExchange { get; set; } 
        public string? Website { get; set; }      
    }

    public class UserRequestParameters : RequestParameters
    {
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string? FullName { get; set; }
        public string? Role { get; set; }      // Admin, Staff...
        public bool? IsActive { get; set; }    // true: đang hoạt động, false: bị khóa
    }

    public class ReportRequestParameters : RequestParameters
    {
        public int? Year { get; set; }
        public int? Period { get; set; }
        public string? Status { get; set; }    // Uploaded, Processing, Approved...
        public Guid? CompanyId { get; set; }   // Lọc báo cáo của 1 công ty
        public Guid? UploadedBy { get; set; }  // Lọc báo cáo do ai up
    }

    public class AuditLogRequestParameters : RequestParameters
    {
        public Guid? UserId { get; set; }      // Ai làm?
        public string? ActionType { get; set; } // Create, Update, Delete...
        public Guid? ReportId { get; set; }     // Log của báo cáo nào
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class IndustryRequestParameters : RequestParameters
    {
        public string? Code { get; set; }
        public string? Name { get; set; }
    }

    public class MetricGroupRequestParameters : RequestParameters
    {
        public string? GroupName { get; set; }
    }

    public class MetricRequestParameters : RequestParameters
    {
        public Guid? GroupId { get; set; }
        public Guid? IndustryId { get; set; }
        public bool? IsAutoCalculated { get; set; }
    }

    public class AnalysisReportRequestParameters : RequestParameters
    {
        public string? Title { get; set; }
    }
}
