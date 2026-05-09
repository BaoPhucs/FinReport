using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/analysis-reports")]
    [ApiController]
    public class AnalysisReportsController : ControllerBase
    {
        private readonly IAnalysisService _analysisService;
        private readonly ICurrentUserService _currentUser;

        public AnalysisReportsController(IAnalysisService analysisService, ICurrentUserService currentUser)
        {
            _analysisService = analysisService;
            _currentUser = currentUser;
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> GenerateReport([FromBody] GenerateAnalysisRequest request)
        {
            if (request.CompanyId == null && (request.ReportIds == null || !request.ReportIds.Any()))
            {
                return BadRequest("Vui lòng cung cấp CompanyId hoặc chọn ít nhất 1 ReportId để hệ thống có dữ liệu phân tích.");
            }

            try
            {
                var result = await _analysisService.GenerateReportAsync(request, _currentUser.UserId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
        [HttpGet]
        [AllowAnonymous] 
        public async Task<IActionResult> GetHistory([FromQuery] AnalysisReportRequestParameters param)
        {
            Guid? currentUserId = User.Identity != null && User.Identity.IsAuthenticated
                                  ? _currentUser.UserId
                                  : null;

            var result = await _analysisService.GetHistoryAsync(param, currentUserId);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [AllowAnonymous] 
        public async Task<IActionResult> GetDetail(Guid id)
        {
            try
            {
                var result = await _analysisService.GetDetailAsync(id);
                return Ok(result);
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Không tìm thấy báo cáo." });
            }
        }
    }
}