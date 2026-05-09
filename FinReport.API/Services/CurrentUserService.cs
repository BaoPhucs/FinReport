using FinReport.Core.Application;
using System.Security.Claims;

namespace FinReport.API.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Guid UserId
        {
            get
            {
                var idClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier) // Hoặc JwtRegisteredClaimNames.Sub
                              ?? _httpContextAccessor.HttpContext?.User?.FindFirst("sub");

                return idClaim != null ? Guid.Parse(idClaim.Value) : Guid.Empty;
            }
        }

        public string Username => _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
    }
}
