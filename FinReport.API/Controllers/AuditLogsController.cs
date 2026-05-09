using FinReport.Core.Application;
using FinReport.Core.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/audit-logs")]
    [ApiController]
    [Authorize(Roles = "Admin")] 
    public class AuditLogsController : ControllerBase
    {
        private readonly IAuditLogService _auditLogService;

        public AuditLogsController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] AuditLogRequestParameters param)
        {
            var result = await _auditLogService.GetAuditLogsAsync(param);
            return Ok(result);
        }
    }
}
