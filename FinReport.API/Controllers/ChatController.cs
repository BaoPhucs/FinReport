using FinReport.Core.Application;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/chat")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly IChatBotService _chatService;

        public ChatController(IChatBotService chatService)
        {
            _chatService = chatService;
        }

        [HttpPost("messages")]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request)
        {
            if (string.IsNullOrEmpty(request.Message))
            {
                return BadRequest("Vui lòng nhập câu hỏi.");
            }

            try
            {
                var result = await _chatService.AskQuestionAsync(request);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi xử lý Chatbot", error = ex.Message });
            }
        }
    }
}
