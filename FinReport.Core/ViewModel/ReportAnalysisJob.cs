using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class ReportAnalysisJob
    {
        public Guid ReportId { get; set; }
        public string FileUrl { get; set; } = string.Empty; 
        public Guid CompanyId { get; set; }
        public int Year { get; set; }
        public int Period { get; set; }
    }
}
