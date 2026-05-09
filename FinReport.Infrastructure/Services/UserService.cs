using AutoMapper;
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly IAppUserRepository _userRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IMapper _mapper;
        private readonly IAuditLogService _auditLogService;
        private readonly ICurrentUserService _currentUser;

        public UserService(
            IAppUserRepository userRepo,
            IUnitOfWork unitOfWork,
            IPasswordHasher passwordHasher,
            IMapper mapper,
            IAuditLogService auditLogService,
            ICurrentUserService currentUser)
        {
            _userRepo = userRepo;
            _unitOfWork = unitOfWork;
            _passwordHasher = passwordHasher;
            _mapper = mapper;
            _auditLogService = auditLogService;
            _currentUser = currentUser;
        }

        public async Task<UserViewModel> GetProfileAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) throw new KeyNotFoundException("User does not exist");
            return _mapper.Map<UserViewModel>(user);
        }

        public async Task<PagedResult<UserViewModel>> GetAllUsersAsync(UserRequestParameters param)
        {
            var query = _userRepo.Get(x => true);

            // 1. FILTER
            if (!string.IsNullOrWhiteSpace(param.SearchTerm))
            {
                var term = param.SearchTerm.Trim().ToLower();
                query = query.Where(x => x.Username.ToLower().Contains(term) ||
                                         x.FullName.ToLower().Contains(term) ||
                                         x.Email.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(param.Username))
                query = query.Where(x => x.Username.ToLower().Contains(param.Username.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(param.Email))
                query = query.Where(x => x.Email.ToLower().Contains(param.Email.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(param.FullName))
                query = query.Where(x => x.FullName.ToLower().Contains(param.FullName.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(param.Role))
                query = query.Where(x => x.Role.ToLower().Contains(param.Role.Trim().ToLower()));

            if (param.IsActive.HasValue)
                query = query.Where(x => x.IsActive == param.IsActive.Value);

            // 2. SORT
            if (string.IsNullOrWhiteSpace(param.SortBy))
            {
                query = query.OrderBy(x => x.Username);
            }
            else
            {
                switch (param.SortBy.ToLower())
                {
                    case "fullname":
                        query = param.IsDescending ? query.OrderByDescending(x => x.FullName) : query.OrderBy(x => x.FullName);
                        break;
                    case "email":
                        query = param.IsDescending ? query.OrderByDescending(x => x.Email) : query.OrderBy(x => x.Email);
                        break;
                    case "role":
                        query = param.IsDescending ? query.OrderByDescending(x => x.Role) : query.OrderBy(x => x.Role);
                        break;
                    default:
                        query = param.IsDescending ? query.OrderByDescending(x => x.Username) : query.OrderBy(x => x.Username);
                        break;
                }
            }

            // 3. PAGING
            var totalCount = await query.CountAsync();
            var items = await query.Skip((param.PageNumber - 1) * param.PageSize)
                                   .Take(param.PageSize)
                                   .ToListAsync();

            var viewModels = _mapper.Map<List<UserViewModel>>(items);
            return new PagedResult<UserViewModel>(viewModels, totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<UserViewModel> GetUserByIdAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) throw new KeyNotFoundException("User does not exist");
            return _mapper.Map<UserViewModel>(user);
        }

        public async Task<Guid> CreateUserAsync(CreateUserRequest request)
        {
            var exist = await _userRepo.Get(u => u.Username == request.Username).AnyAsync();
            if (exist) throw new InvalidOperationException("The username already exists.");

            string roleToSave = "Staff"; 

            if (!string.IsNullOrEmpty(request.Role))
            {
                var roleLower = request.Role.Trim().ToLower();

                if (roleLower == "admin")
                {
                    roleToSave = "Admin"; 
                }
                else
                {
                    roleToSave = "Staff";
                }
            }
            var newUser = _mapper.Map<AppUser>(request);

            newUser.Id = Guid.NewGuid();
            newUser.PasswordHash = _passwordHasher.HashPassword(request.Password);
            newUser.Role = roleToSave;
            newUser.IsActive = true;

            await _userRepo.AddAsync(newUser);
            await _unitOfWork.SaveChangesAsync();

            var logData = new { request.Username, request.Email, request.FullName, request.Role };
            await _auditLogService.LogAsync(
                _currentUser.UserId,
                "CreateUser",
                $"Tạo user mới: {newUser.Username}",
                null, null, JsonConvert.SerializeObject(logData));

            return newUser.Id;
        }

        public async Task UpdateUserAsync(Guid userId, UpdateUserRequest request, Guid currentUserId, string currentUserRole)
        {
            if (currentUserRole != "Admin" && userId != currentUserId)
            {
                throw new UnauthorizedAccessException("You do not have the right to edit other people's information.");
            }

            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) throw new KeyNotFoundException("User does not exist");

            var oldInfo = new { user.FullName, user.Email, user.Role };
            string oldJson = JsonConvert.SerializeObject(oldInfo);

            if (!string.IsNullOrEmpty(request.FullName))
            {
                user.FullName = request.FullName;
            }

            if (!string.IsNullOrEmpty(request.Email))
            {
                user.Email = request.Email;
            }

            if (!string.IsNullOrEmpty(request.Role))
            {
                var roleLower = request.Role.Trim().ToLower();
                if (roleLower == "admin")
                {
                    user.Role = "Admin";
                }
                else if (roleLower == "staff")
                {
                    user.Role = "Staff";
                }
                else
                {
                    throw new InvalidOperationException("Quyền (Role) không hợp lệ. Chỉ chấp nhận 'Admin' hoặc 'Staff'.");
                }

            }

            if (!string.IsNullOrEmpty(request.NewPassword))
            {
                user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
            }

            _userRepo.Update(user);
            await _unitOfWork.SaveChangesAsync();

            string actionDesc = $"Cập nhật thông tin user: {user.Username}";
            if (!string.IsNullOrEmpty(request.NewPassword)) actionDesc += " (Có đổi mật khẩu)";

            var newInfo = new { request.FullName, request.Email, request.Role };

            await _auditLogService.LogAsync(
                currentUserId,
                "UpdateUser",
                actionDesc,
                null, oldJson, JsonConvert.SerializeObject(newInfo));
        }

        public async Task<bool> ToggleUserStatusAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) throw new KeyNotFoundException("User does not exist");

            if (user.Role == "Admin") throw new InvalidOperationException("It is not possible to lock the Admin account.");

            bool oldStatus = user.IsActive ?? true;
            user.IsActive = !oldStatus;

            _userRepo.Update(user);
            await _unitOfWork.SaveChangesAsync();

            await _auditLogService.LogAsync(
                _currentUser.UserId,
                "ToggleUser",
                $"{(user.IsActive.Value ? "Mở khóa" : "Khóa")} user: {user.Username}",
                null,
                oldStatus.ToString(),
                user.IsActive.ToString()
            );

            return user.IsActive.Value;
        }
    }
}
