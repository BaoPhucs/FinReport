using AutoMapper; // 1. Thêm cái này
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel; // 2. Thêm cái này (nơi chứa AuditLogDto)
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Services
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IGenericRepository<AuditLog, Guid> _auditRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper; // 3. Khai báo Mapper

        // 4. Inject Mapper vào Constructor
        public AuditLogService(IGenericRepository<AuditLog, Guid> auditRepo, IUnitOfWork unitOfWork, IMapper mapper)
        {
            _auditRepo = auditRepo;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task LogAsync(Guid userId, string actionType, string description, Guid? reportId = null, string oldValue = null, string newValue = null)
        {
            var log = new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ActionType = actionType,
                Description = description,
                ReportId = reportId,
                OldValue = oldValue,
                NewValue = newValue,
                // THAY ĐỔI: Chuyển thành giờ VN (+7) và gỡ bỏ định dạng múi giờ để an toàn cho DB
                Timestamp = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified)
            };

            await _auditRepo.AddAsync(log);
            await _unitOfWork.SaveChangesAsync();
        }

        // 5. Sửa kiểu trả về thành AuditLogDto
        public async Task<PagedResult<AuditLogDTO>> GetAuditLogsAsync(AuditLogRequestParameters param)
        {
            // Vẫn giữ Include(x => x.User) để Mapper có thể lấy được Username
            var query = _auditRepo.Get(x => true).Include(x => x.User).AsQueryable();

            // --- 1. FILTER ---
            if (!string.IsNullOrWhiteSpace(param.SearchTerm))
            {
                var term = param.SearchTerm.Trim().ToLower();
                query = query.Where(x => (x.Description != null && x.Description.ToLower().Contains(term)) ||
                                         (x.ActionType != null && x.ActionType.ToLower().Contains(term)) ||
                                         (x.User != null && x.User.Username.ToLower().Contains(term)));
            }

            if (param.UserId.HasValue)
                query = query.Where(x => x.UserId == param.UserId.Value);

            if (param.ReportId.HasValue)
                query = query.Where(x => x.ReportId == param.ReportId.Value);

            if (!string.IsNullOrWhiteSpace(param.ActionType))
                query = query.Where(x => x.ActionType.ToLower().Contains(param.ActionType.Trim().ToLower()));

            if (param.FromDate.HasValue)
                query = query.Where(x => x.Timestamp >= param.FromDate.Value);

            if (param.ToDate.HasValue)
            {
                var toDate = param.ToDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(x => x.Timestamp <= toDate);
            }

            // --- 2. SORT ---
            if (string.IsNullOrWhiteSpace(param.SortBy))
            {
                query = query.OrderByDescending(x => x.Timestamp);
            }
            else
            {
                switch (param.SortBy.ToLower())
                {
                    case "actiontype":
                        query = param.IsDescending ? query.OrderByDescending(x => x.ActionType) : query.OrderBy(x => x.ActionType);
                        break;
                    case "username":
                        query = param.IsDescending ? query.OrderByDescending(x => x.User.Username) : query.OrderBy(x => x.User.Username);
                        break;
                    default:
                        query = param.IsDescending ? query.OrderByDescending(x => x.Timestamp) : query.OrderBy(x => x.Timestamp);
                        break;
                }
            }

            // --- 3. PAGING & MAPPING ---
            var totalCount = await query.CountAsync();
            var items = await query.Skip((param.PageNumber - 1) * param.PageSize)
                                   .Take(param.PageSize)
                                   .ToListAsync();

            var dtos = _mapper.Map<List<AuditLogDTO>>(items);

            return new PagedResult<AuditLogDTO>(dtos, totalCount, param.PageNumber, param.PageSize);
        }
    }
}