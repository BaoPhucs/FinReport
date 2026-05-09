using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class ChartDataDTO
    {
        public string Label { get; set; } // Ví dụ: "Năm 2023", "Năm 2024"
        public decimal Value { get; set; } // Giá trị
    }

    public class DashboardSummaryDTO
    {
        public string CompanyName { get; set; }
        public List<ChartDataDTO> RevenueTrend { get; set; } // Biểu đồ doanh thu
        public List<ChartDataDTO> ProfitTrend { get; set; }  // Biểu đồ lợi nhuận
    }
}
