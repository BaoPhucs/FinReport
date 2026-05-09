using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class UpdateReportDataRequest
    {
        public Guid ReportId { get; set; }
        public List<MetricUpdateItem> Items { get; set; }
    }

    public class MetricUpdateItem
    {
        public string MetricCode { get; set; }
        public decimal NewValue { get; set; }
    }
}
