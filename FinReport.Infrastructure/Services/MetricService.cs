using AutoMapper;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Vml.Office;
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
    public class MetricService : IMetricService
    {
        private readonly IMetricDefinitionRepository _repo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IAuditLogService _auditLogService; 
        private readonly ICurrentUserService _currentUser;

        public MetricService(
            IMetricDefinitionRepository repo, 
            IUnitOfWork unitOfWork, 
            IMapper mapper,
            IAuditLogService auditLogService, 
            ICurrentUserService currentUser)
        {
            _repo = repo;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _auditLogService = auditLogService;
            _currentUser = currentUser;
        }

        public async Task<PagedResult<MetricDTO>> GetAllMetricsAsync(MetricRequestParameters param)
        {
            var query = _repo.Get(x => true)
                             .Include(x => x.Group)
                             .Include(x => x.Industry)
                             .AsQueryable();

            if (!string.IsNullOrWhiteSpace(param.SearchTerm))
            {
                var term = param.SearchTerm.ToLower();
                query = query.Where(x => x.MetricCode.ToLower().Contains(term) || x.MetricNameVi.ToLower().Contains(term));
            }

            if (param.GroupId.HasValue) query = query.Where(x => x.GroupId == param.GroupId.Value);
            if (param.IndustryId.HasValue) query = query.Where(x => x.IndustryId == param.IndustryId.Value || x.IndustryId == null); // null là chỉ số dùng chung cho mọi ngành
            if (param.IsAutoCalculated.HasValue) query = query.Where(x => x.IsAutoCalculated == param.IsAutoCalculated.Value);

            query = query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.MetricCode);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((param.PageNumber - 1) * param.PageSize).Take(param.PageSize).ToListAsync();

            var dtos = _mapper.Map<List<MetricDTO>>(items);
            return new PagedResult<MetricDTO>(dtos, totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<List<MetricDTO>> GetAllNoPagingAsync()
        {
            var list = await _repo.Get(x => true).Include(x => x.Group).OrderBy(x => x.DisplayOrder).ToListAsync();
            return _mapper.Map<List<MetricDTO>>(list);
        }

        public async Task<MetricDTO> GetMectricByIdAsync(Guid Id)
        {
            var item = await _repo.Get(x => x.Id == Id)
                                  .Include(x => x.Group)    
                                  .Include(x => x.Industry)  
                                  .FirstOrDefaultAsync();
            if (item == null) throw new KeyNotFoundException("Metric not found");
            return _mapper.Map<MetricDTO>(item);
        }

        public async Task<MetricDTO> GetMetricByIdAsync(Guid id)
        {
            var item = await _repo.GetByIdAsync(id);
            if (item == null) throw new KeyNotFoundException("Metric not found");
            return _mapper.Map<MetricDTO>(item);
        }

        public async Task<Guid> CreateMetricAsync(CreateMetricRequest request)
        {
            var exists = await _repo.Get(x => x.MetricCode == request.MetricCode).AnyAsync();
            if (exists) throw new Exception($"Metric Code '{request.MetricCode}' already exists.");

            var entity = new MetricDefinition
            {
                Id = Guid.NewGuid(),
                MetricCode = request.MetricCode.ToUpper(),
                MetricNameVi = request.MetricNameVi,
                MetricNameEn = request.MetricNameEn,
                Description = request.Description,
                GroupId = request.GroupId, 
                IndustryId = request.IndustryId, 
                Unit = request.Unit,
                DisplayOrder = request.DisplayOrder, 
                IsAutoCalculated = request.IsAutoCalculated, 
                Formula = request.Formula, 
                Explanation = request.Explanation 
            };

            await _repo.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            await _auditLogService.LogAsync(
                _currentUser.UserId,
                "CreateMetric",
                $"Tạo chỉ số mới: {entity.MetricCode}",
                null,
                null,
                JsonConvert.SerializeObject(request)
            );
            return entity.Id;
        }

        public async Task UpdateMetricAsync(Guid id, UpdateMetricRequest request)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Metric not found");

            var oldValue = JsonConvert.SerializeObject(entity);

            entity.MetricNameVi = request.MetricNameVi;
            entity.MetricNameEn = request.MetricNameEn;
            entity.Description = request.Description;
            entity.GroupId = request.GroupId;
            entity.IndustryId = request.IndustryId;
            entity.Unit = request.Unit;
            entity.DisplayOrder = request.DisplayOrder;
            entity.IsAutoCalculated = request.IsAutoCalculated;
            entity.Formula = request.Formula;
            entity.Explanation = request.Explanation;

            _repo.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            await _auditLogService.LogAsync(
                _currentUser.UserId,
                "UpdateMetric",
                $"Cập nhật chỉ số: {entity.MetricCode}",
                null,
                oldValue,
                JsonConvert.SerializeObject(request)
            );
        }

        public async Task DeleteMetricAsync(Guid id)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Metric not found");

            var oldValue = JsonConvert.SerializeObject(entity);
            var code = entity.MetricCode;

            _repo.Delete(entity);
            await _unitOfWork.SaveChangesAsync();

            await _auditLogService.LogAsync(
                _currentUser.UserId,
                "DeleteMetric",
                $"Xóa chỉ số: {code}",
                null,
                oldValue,
                "Deleted"
            );
        }
    }
}
