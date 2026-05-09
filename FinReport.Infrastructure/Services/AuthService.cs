using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly IGenericRepository<AppUser, Guid> _userRepo;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly IUnitOfWork _unitOfWork;

        public AuthService(
            IGenericRepository<AppUser, Guid> userRepo,
            IPasswordHasher passwordHasher,
            ITokenService tokenService,
            IUnitOfWork unitOfWork)
        {
            _userRepo = userRepo;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _unitOfWork = unitOfWork;
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var user = await _userRepo.Get(u => u.Username == request.Username).FirstOrDefaultAsync();
            if (user == null) throw new Exception("The account does not exist.");

            if (!_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
                throw new Exception("Wrong Username or Password");

            // Tạo Claims
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role)
            };

            // Tạo cặp Token
            var accessToken = _tokenService.GenerateAccessToken(claims);
            var refreshToken = _tokenService.GenerateRefreshToken();

            // Lưu Refresh Token vào DB
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7); // Sống 7 ngày
            _userRepo.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponse
            {
                UserId = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Role = user.Role,
                Token = accessToken,
                RefreshToken = refreshToken
            };
        }

        public async Task<AuthResponse> RefreshTokenAsync(string accessToken, string refreshToken)
        {
            // 1. Giải mã Access Token cũ (lấy từ Header truyền xuống)
            var principal = _tokenService.GetPrincipalFromExpiredToken(accessToken);
            if (principal == null) throw new Exception("Invalid access token");

            var username = principal.Identity?.Name;

            // 2. Tìm User
            var user = await _userRepo.Get(u => u.Username == username).FirstOrDefaultAsync();

            // 3. Kiểm tra Refresh Token (Khớp chuỗi và Còn hạn)
            // LƯU Ý: Dùng DateTime.UtcNow để so sánh chuẩn PostgreSQL
            if (user == null || user.RefreshToken != refreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                throw new Exception("Invalid or expired refresh token");
            }

            // 4. Tạo cặp Token mới
            var newAccessToken = _tokenService.GenerateAccessToken(principal.Claims);
            var newRefreshToken = _tokenService.GenerateRefreshToken();

            // 5. Cập nhật User (Revoke token cũ)
            user.RefreshToken = newRefreshToken;

            // QUAN TRỌNG: Cập nhật thời hạn mới (Sửa lỗi DateTime.Now -> UtcNow)
            // Code cũ của bạn bị thiếu dòng này nên token mới tạo ra sẽ bị lỗi hạn cũ hoặc null
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);

            _userRepo.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponse
            {
                UserId = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Role = user.Role,
                Token = newAccessToken,
                RefreshToken = newRefreshToken
            };
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            // 1. Kiểm tra tồn tại
            var existingUser = await _userRepo.Get(u => u.Username == request.Username).FirstOrDefaultAsync();
            if (existingUser != null) throw new Exception("Username đã tồn tại");

            // 2. Chuẩn bị dữ liệu định danh (ID & Role) trước để tạo Claims
            var newUserId = Guid.NewGuid();
            var defaultRole = "Staff";

            // 3. Tạo danh sách Claims (Dùng để sinh Access Token)
            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, newUserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, request.Email),
                new Claim(ClaimTypes.Name, request.Username),
                new Claim(ClaimTypes.Role, defaultRole)
            };

            // 4. Sinh cặp Token (Access & Refresh)
            var accessToken = _tokenService.GenerateAccessToken(claims);
            var refreshToken = _tokenService.GenerateRefreshToken();

            // 5. Khởi tạo Entity User (Lưu luôn Refresh Token vào đây)
            var newUser = new AppUser
            {
                Id = newUserId,
                Username = request.Username,
                Email = request.Email,
                FullName = request.FullName,
                Role = defaultRole,
                PasswordHash = _passwordHasher.HashPassword(request.Password),
                IsActive = true, 
                RefreshToken = refreshToken,
                RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7)
            };

            // 6. Lưu xuống Database
            await _userRepo.AddAsync(newUser);
            await _unitOfWork.SaveChangesAsync();

            // 7. Trả về kết quả (Bao gồm cả 2 token)
            return new AuthResponse
            {
                UserId = newUser.Id,
                Username = newUser.Username,
                FullName = newUser.FullName,
                Role = newUser.Role,
                Token = accessToken,       
                RefreshToken = refreshToken 
            };
        }
    }
}
