using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinReport.API.Controllers
{
    [Route("api/companies")]
    [ApiController]
    [Authorize]
    public class CompaniesController : ControllerBase
    {
        private readonly ICompanyService _companyService;
        private readonly ICurrentUserService _currentUser;

        public CompaniesController(ICompanyService companyService, ICurrentUserService currentUser)
        {
            _companyService = companyService;
            _currentUser = currentUser;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] CompanyRequestParameters parameters)
        {
            var result = await _companyService.GetAllCompaniesAsync(parameters);

            return Ok(result);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(Guid id)
        {
            try
            {
                var result = await _companyService.GetCompanyByIdAsync(id);
                return Ok(result);
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpPost]
        // [Authorize(Roles = "Admin")] // Bỏ comment nếu muốn chặn quyền
        public async Task<IActionResult> Create([FromBody] CreateCompanyRequest request)
        {
            try
            {
                var id = await _companyService.CreateCompanyAsync(request, _currentUser.UserId);
                return Ok(new { message = "Create success", id });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        // [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCompanyRequest request)
        {
            try
            {
                await _companyService.UpdateCompanyAsync(id, request, _currentUser.UserId);
                return Ok(new { message = "Update success" });
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        [HttpDelete("{id}")]
        // [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            try
            {
                await _companyService.DeleteCompanyAsync(id, _currentUser.UserId);
                return Ok(new { message = "Delete success" });
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }
    }
}
