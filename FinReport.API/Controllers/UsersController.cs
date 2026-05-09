using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FinReport.API.Controllers
{
    [Route("api/users")]
    [ApiController]
    [Authorize] 
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ICurrentUserService _currentUser;

        public UsersController(IUserService userService, ICurrentUserService currentUser)
        {
            _userService = userService;
            _currentUser = currentUser;
        }

        // 1. GET: api/Users/me
        [HttpGet("me")]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var result = await _userService.GetProfileAsync(_currentUser.UserId);
                return Ok(result);
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        // 2. GET: api/Users (Admin only)
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAll([FromQuery] UserRequestParameters param)
        {
            var result = await _userService.GetAllUsersAsync(param);
            return Ok(result);
        }

        // 3. GET: api/Users/{id} (Admin only)
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetUserById(Guid id)
        {
            try
            {
                var result = await _userService.GetUserByIdAsync(id);
                return Ok(result);
            }
            catch (KeyNotFoundException) { return NotFound(); }
        }

        // 4. POST: api/Users (Create - Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            try
            {
                var userId = await _userService.CreateUserAsync(request);
                return Ok(new { message = "Create user successfully", userId });
            }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        }

        // 5. PUT: api/Users/{id} (Update info)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request)
        {
            try
            {
                // Lấy Role từ Token để Service check quyền
                var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "Staff";

                await _userService.UpdateUserAsync(id, request, _currentUser.UserId, role);
                return Ok(new { message = "Update successfully" });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        // 6. PATCH: api/Users/{id}/status (Soft Delete - Admin only)
        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleStatus(Guid id)
        {
            try
            {
                var isActive = await _userService.ToggleUserStatusAsync(id);
                return Ok(new { message = isActive ? "Unlocked user" : "User locked", isActive });
            }
            catch (KeyNotFoundException) { return NotFound(); }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
        }
    }
}
