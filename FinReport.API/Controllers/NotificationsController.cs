using FinReport.Core.Application;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/notifications")]
    [ApiController]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notiService;
        private readonly ICurrentUserService _currentUser;
        
        public NotificationsController(INotificationService notificationService, ICurrentUserService currentUserService)
        {
            _notiService = notificationService;
            _currentUser = currentUserService;
        }

        // FE gọi để lưu Push Token lúc đăng nhập
        [HttpPost("token")]
        public async Task<IActionResult> SaveToken([FromBody] SaveTokenRequest request)
        {
            await _notiService.SaveDeviceTokenAsync(_currentUser.UserId, request.Token);
            return Ok(new { message = "Token saved" });
        }

        // FE gọi để lấy danh sách đổ vào Quả Chuông
        [HttpGet]
        public async Task<IActionResult> GetMyLogs()
        {
            var logs = await _notiService.GetMyNotificationsAsync(_currentUser.UserId); // Cần viết hàm Get này trong Service
            return Ok(logs);
        }

        // FE gọi khi user bấm vào chuông để xóa dấu chấm đỏ
        [HttpPatch("{id}/read")]
        public async Task<IActionResult> MarkAsRead(Guid id)
        {
            await _notiService.MarkAsReadAsync(id); // Cần viết hàm update IsRead = true
            return Ok();
        }
    }
}
