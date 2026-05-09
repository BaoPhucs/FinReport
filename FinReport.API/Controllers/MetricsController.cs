using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/metrics")]
    [ApiController]
    [Authorize(Roles = "Admin, Staff")] 
    public class MetricsController : ControllerBase
    {
        private readonly IMetricService _service;

        public MetricsController(IMetricService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] MetricRequestParameters param)
            => Ok(await _service.GetAllMetricsAsync(param));

        [HttpGet("all")]
        public async Task<IActionResult> GetAllNoPaging()
            => Ok(await _service.GetAllNoPagingAsync());

        [HttpGet("{Id}")]
        public async Task<IActionResult> GetById(Guid Id)
        {
            try
            {
                var result = await _service.GetMetricByIdAsync(Id);
                return Ok(result);
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateMetricRequest req)
            => Ok(await _service.CreateMetricAsync(req));

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMetricRequest req)
        {
            await _service.UpdateMetricAsync(id, req);
            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _service.DeleteMetricAsync(id);
            return Ok();
        }
    }
}
