using AutoMapper;
using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationRepository _notiRepo;
        private readonly IUserDeviceRepository _deviceRepo;
        private readonly IAppUserRepository _userRepo;
        private readonly HttpClient _httpClient; // Dùng để gọi sang server Expo
        private readonly IMapper _mapper;

        public NotificationService(IUnitOfWork uow, INotificationRepository notiRepo, IUserDeviceRepository deviceRepo, IAppUserRepository userRepo, HttpClient httpClient, IMapper mapper)
        {
            _unitOfWork = uow; _notiRepo = notiRepo; _deviceRepo = deviceRepo; _userRepo = userRepo;
            _httpClient = httpClient;
            _mapper = mapper;
        }

        // HÀM 1: Lưu token điện thoại từ Mobile gửi lên
        public async Task SaveDeviceTokenAsync(Guid userId, string token)
        {
            var existing = await _deviceRepo.Get(d => d.PushToken == token).FirstOrDefaultAsync();
            if (existing == null)
            {
                await _deviceRepo.AddAsync(new UserDevice { UserId = userId, PushToken = token });
            }
            else
            {
                existing.UserId = userId; // Gán lại user mới nếu token bị trùng
                existing.LastUsedAt = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);
                _deviceRepo.Update(existing);
            }
            await _unitOfWork.SaveChangesAsync();
        }

        // HÀM 2: GỬI THÔNG BÁO CHO 1 USER
        public async Task SendToUserAsync(Guid userId, string title, string body, Guid? reportId = null)
        {
            // 1. Lưu vào Database (Để làm quả chuông trên Web/App)
            var noti = new Notification { UserId = userId, Title = title, Content = body, RelatedReportId = reportId };
            await _notiRepo.AddAsync(noti);
            await _unitOfWork.SaveChangesAsync();

            // 2. Lấy danh sách điện thoại của User này
            var devices = await _deviceRepo.Get(d => d.UserId == userId).ToListAsync();
            if (!devices.Any()) return;

            // 3. Đóng gói gửi sang máy chủ Expo
            var pushTickets = devices.Select(d => new
            {
                to = d.PushToken,
                title = title,
                body = body,
                data = new { reportId = reportId }
            });

            var jsonPayload = JsonSerializer.Serialize(pushTickets);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            try
            {
                await _httpClient.PostAsync("https://exp.host/--/api/v2/push/send", content);
            }
            catch
            {
                
            }
        }

        // HÀM 3: GỬI THÔNG BÁO CHO NHIỀU NGƯỜI (Gửi cho Admin)
        public async Task SendToRoleAsync(string roleName, string title, string body, Guid? reportId = null)
        {
            var users = await _userRepo.Get(u => u.Role == roleName && u.IsActive == true).ToListAsync();
            foreach (var user in users)
            {
                await SendToUserAsync(user.Id, title, body, reportId);
            }
        }

        public async Task<List<NotificationDTO>> GetMyNotificationsAsync(Guid userId)
        {
            var notifications = await _notiRepo.Get(n => n.UserId == userId)
                                               .OrderByDescending(n => n.CreatedAt)
                                               .ToListAsync();

            return _mapper.Map<List<NotificationDTO>>(notifications);
        }

        public async Task MarkAsReadAsync(Guid notificationId)
        {
            var noti = await _notiRepo.GetByIdAsync(notificationId);
            if (noti != null && !noti.IsRead)
            {
                noti.IsRead = true;
                _notiRepo.Update(noti);
                await _unitOfWork.SaveChangesAsync();
            }
        }
    }
}
