using AutoMapper;
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace FinReport.Infrastructure.Services
{
    // ==========================================
    // INDUSTRY SERVICE
    // ==========================================
    public class IndustryService : IIndustryService
    {
        private readonly IIndustryRepository _repo;
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;
        private readonly IAuditLogService _auditLog;

        public IndustryService(IIndustryRepository repo, IUnitOfWork uow, IMapper mapper, IAuditLogService auditLog)
        {
            _repo = repo; _uow = uow; _mapper = mapper; _auditLog = auditLog;
        }

        public async Task<List<IndustryDTO>> GetAllNoPagingAsync()
        {
            var list = await _repo.Get(x => true).OrderBy(x => x.Code).ToListAsync();
            return _mapper.Map<List<IndustryDTO>>(list);
        }

        public async Task<PagedResult<IndustryDTO>> GetAllAsync(IndustryRequestParameters param)
        {
            var query = _repo.Get(x => true);

            if (!string.IsNullOrWhiteSpace(param.SearchTerm))
            {
                var term = param.SearchTerm.Trim().ToLower();
                query = query.Where(x => x.Code.ToLower().Contains(term) || x.NameVi.ToLower().Contains(term));
            }
            if (!string.IsNullOrWhiteSpace(param.Code)) query = query.Where(x => x.Code.Contains(param.Code));
            if (!string.IsNullOrWhiteSpace(param.Name)) query = query.Where(x => x.NameVi.Contains(param.Name));

            query = param.IsDescending ? query.OrderByDescending(x => x.Code) : query.OrderBy(x => x.Code);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((param.PageNumber - 1) * param.PageSize).Take(param.PageSize).ToListAsync();

            return new PagedResult<IndustryDTO>(_mapper.Map<List<IndustryDTO>>(items), totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<IndustryDTO> GetByIdAsync(Guid id)
        {
            var item = await _repo.GetByIdAsync(id);
            if (item == null) throw new KeyNotFoundException("Industry not found");
            return _mapper.Map<IndustryDTO>(item);
        }

        public async Task<Guid> CreateAsync(CreateIndustryRequest req, Guid userId)
        {
            if (await _repo.Get(x => x.Code == req.Code).AnyAsync()) throw new Exception("Mã Code đã tồn tại.");
            var entity = _mapper.Map<Industry>(req);
            entity.Id = Guid.NewGuid();
            await _repo.AddAsync(entity);
            await _uow.SaveChangesAsync();
            await _auditLog.LogAsync(userId, "CreateIndustry", $"Tạo ngành: {entity.Code}", null, null, JsonConvert.SerializeObject(req));
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, UpdateIndustryRequest req, Guid userId)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Not found");
            var oldVal = JsonConvert.SerializeObject(entity);

            entity.NameVi = req.NameVi;
            entity.NameEn = req.NameEn;
            entity.Description = req.Description;

            _repo.Update(entity);
            await _uow.SaveChangesAsync();
            await _auditLog.LogAsync(userId, "UpdateIndustry", $"Sửa ngành: {entity.Code}", null, oldVal, JsonConvert.SerializeObject(req));
        }

        public async Task DeleteAsync(Guid id, Guid userId)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException("Not found");
            var oldVal = JsonConvert.SerializeObject(entity);
            var code = entity.Code;
            _repo.Delete(entity);
            await _uow.SaveChangesAsync();
            await _auditLog.LogAsync(userId, "DeleteIndustry", $"Xóa ngành: {code}", null, oldVal, "Deleted");
        }
    }
}