using FinReport.Core.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/dashboard")]
    [ApiController]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IFinancialReportService _reportService;

        public DashboardController(IFinancialReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(Guid companyId)
        {
            // Nếu chưa có bảng Company, bạn có thể lấy tạm companyId từ 1 report nào đó trong DB để test
            var result = await _reportService.GetDashboardSummaryAsync(companyId);
            return Ok(result);
        }
    }
}
