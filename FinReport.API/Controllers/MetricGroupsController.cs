using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace FinReport.API.Controllers
{
    [Route("api/metric-groups")]
    [ApiController]
    [Authorize]
    public class MetricGroupsController : ControllerBase
    {
        private readonly IMetricGroupService _service;
        private readonly ICurrentUserService _currentUser;

        public MetricGroupsController(IMetricGroupService metricGroupService, ICurrentUserService currentUserService)
        {
            _service = metricGroupService;
            _currentUser = currentUserService;
        }

        [HttpGet] public async Task<IActionResult> GetAll([FromQuery] MetricGroupRequestParameters param) => Ok(await _service.GetAllAsync(param));
        [HttpGet("all")] public async Task<IActionResult> GetAllNoPaging() => Ok(await _service.GetAllNoPagingAsync());
        [HttpGet("{id}")] public async Task<IActionResult> GetById(Guid id) => Ok(await _service.GetByIdAsync(id));

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] CreateMetricGroupRequest req) => Ok(await _service.CreateAsync(req, _currentUser.UserId));

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMetricGroupRequest req) { await _service.UpdateAsync(id, req, _currentUser.UserId); return Ok(); }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id) { await _service.DeleteAsync(id, _currentUser.UserId); return Ok(); }
    }
}
