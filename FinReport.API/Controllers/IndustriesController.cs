using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/industries")]
    [ApiController]
    [Authorize]
    public class IndustriesController : ControllerBase
    {
        private readonly IIndustryService _service;
        private readonly ICurrentUserService _currentUser;

        public IndustriesController(IIndustryService service, ICurrentUserService currentUser)
        {
            _service = service; _currentUser = currentUser;
        }

        [HttpGet]
        [AllowAnonymous] 
        public async Task<IActionResult> GetAll([FromQuery] IndustryRequestParameters param) => Ok(await _service.GetAllAsync(param));

        [HttpGet("all")]
        [AllowAnonymous] 
        public async Task<IActionResult> GetAllNoPaging() => Ok(await _service.GetAllNoPagingAsync());

        [HttpGet("{id}")]
        [AllowAnonymous] 
        public async Task<IActionResult> GetById(Guid id) => Ok(await _service.GetByIdAsync(id));

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] CreateIndustryRequest req) => Ok(await _service.CreateAsync(req, _currentUser.UserId));

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateIndustryRequest req) { await _service.UpdateAsync(id, req, _currentUser.UserId); return Ok(); }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id) { await _service.DeleteAsync(id, _currentUser.UserId); return Ok(); }
    }
}