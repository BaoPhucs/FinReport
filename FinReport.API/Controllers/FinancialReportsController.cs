using FinReport.API.Services;
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using FinReport.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace FinReport.API.Controllers
{
    [ApiController]
    [Route("api/financial-reports")]
    [Authorize]
    public class FinancialReportsController : ControllerBase
    {
        private readonly IFinancialReportService _reportService;
        private readonly ICurrentUserService _currentUser;
        public FinancialReportsController(IFinancialReportService reportService, ICurrentUserService currentUser)
        {
            _reportService = reportService;
            _currentUser = currentUser;
        }

        [HttpPost]
        [EnableRateLimiting("UploadPolicy")]
        [Authorize(Roles = "Admin, Staff")]
        public async Task<IActionResult> Upload([FromForm] UploadReportDTO uploadDto)
        {
            if (uploadDto.File == null || uploadDto.File.Length == 0)
                return BadRequest("File is required");

            try
            {
                var result = await _reportService.UploadReportAsync(uploadDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllReports([FromQuery] ReportRequestParameters param)
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                param.Status = "Approved";
            }

            var result = await _reportService.GetAllReportsAsync(param);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetReportDetail(Guid id)
        {
            try
            {
                var result = await _reportService.GetReportDetailAsync(id);
                return Ok(result);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin, Staff")]
        public async Task<IActionResult> UpdateDetails(Guid id, [FromBody] List<MetricUpdateItem> updates)
        {
            if (updates == null || updates.Count == 0)
                return BadRequest("The updated data is invalid.");

            var userId = _currentUser.UserId;

            try
            {
                await _reportService.UpdateReportDataAsync(id, updates, userId);
                return Ok(new { message = "Data update successful!" });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "No report found" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin, Staff")]
        public async Task<IActionResult> DeleteReport(Guid id)
        {
            try
            {
                await _reportService.DeleteReportAsync(id);
                return Ok(new { message = "Xóa báo cáo thành công." });
            }
            catch (KeyNotFoundException)
            {
                return NotFound("Không tìm thấy báo cáo.");
            }
            catch (Exception ex)
            {
                return BadRequest($"Lỗi xóa báo cáo: {ex.Message}");
            }
        }

        [HttpPatch("{id}/status")] // status là danh từ (Trạng thái)
        [Authorize(Roles = "Admin, Staff")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateReportStatusRequest request)
        {
            var userId = _currentUser.UserId;
            // Kiểm tra Role của User hiện tại
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            try
            {
                switch (request.TargetStatus?.ToUpper())
                {
                    case "PENDINGAPPROVAL": // Thay cho Submit
                        await _reportService.SubmitForApprovalAsync(id, userId);
                        return Ok(new { message = "Đã gửi yêu cầu duyệt thành công." });

                    case "APPROVED": // Thay cho Approve
                        if (userRole != "Admin") return Forbid("Chỉ Admin mới có quyền duyệt báo cáo.");
                        await _reportService.ApproveReportAsync(id, userId);
                        return Ok(new { message = "Báo cáo đã được duyệt thành công!" });

                    case "REJECTED": // Thay cho Reject
                        if (userRole != "Admin") return Forbid("Chỉ Admin mới có quyền từ chối báo cáo.");
                        if (string.IsNullOrWhiteSpace(request.Reason)) return BadRequest("Vui lòng cung cấp lý do từ chối.");
                        await _reportService.RejectReportAsync(id, userId, request.Reason);
                        return Ok(new { message = "Đã từ chối báo cáo." });

                    default:
                        return BadRequest("Trạng thái (TargetStatus) không hợp lệ. Chỉ chấp nhận: PendingApproval, Approved, Rejected.");
                }
            }
            catch (KeyNotFoundException) { return NotFound(new { message = "Không tìm thấy báo cáo." }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
            catch (Exception ex) { return StatusCode(500, new { message = ex.Message }); }
        }

        [HttpGet("{id}/excel")]
        [AllowAnonymous]
        public async Task<IActionResult> ExportExcel(Guid id)
        {
            try
            {
                var (fileContent, fileName) = await _reportService.ExportReportToExcelAsync(id);

                return File(fileContent, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet("{id}/file")]
        [AllowAnonymous]
        public async Task<IActionResult> GetReportFile(Guid id)
        {
            try
            {
                var result = await _reportService.GetReportFileAsync(id);

                return File(result.stream, result.contentType, result.fileName);
            }
            catch (KeyNotFoundException)
            {
                return NotFound("Không tìm thấy báo cáo.");
            }
            catch (Exception ex)
            {
                return BadRequest($"Lỗi lấy file: {ex.Message}");
            }
        }
    }
}
