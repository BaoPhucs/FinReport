using AutoMapper;
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Services
{
    public class MetricGroupService : IMetricGroupService
    {
        private readonly IMetricGroupRepository _repo;
        private readonly IUnitOfWork _uow;
        private readonly IMapper _mapper;

        public MetricGroupService(IMetricGroupRepository repo, IUnitOfWork uow, IMapper mapper)
        {
            _repo = repo; _uow = uow; _mapper = mapper;
        }

        public async Task<List<MetricGroupDTO>> GetAllNoPagingAsync()
        {
            var list = await _repo.Get(x => true).OrderBy(x => x.DisplayOrder).ToListAsync();
            return _mapper.Map<List<MetricGroupDTO>>(list);
        }

        public async Task<PagedResult<MetricGroupDTO>> GetAllAsync(MetricGroupRequestParameters param)
        {
            var query = _repo.Get(x => true);
            if (!string.IsNullOrWhiteSpace(param.SearchTerm)) query = query.Where(x => x.GroupName.ToLower().Contains(param.SearchTerm.ToLower()));
            if (!string.IsNullOrWhiteSpace(param.GroupName)) query = query.Where(x => x.GroupName.ToLower().Contains(param.GroupName.ToLower()));

            query = query.OrderBy(x => x.DisplayOrder);

            var totalCount = await query.CountAsync();
            var items = await query.Skip((param.PageNumber - 1) * param.PageSize).Take(param.PageSize).ToListAsync();
            return new PagedResult<MetricGroupDTO>(_mapper.Map<List<MetricGroupDTO>>(items), totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<MetricGroupDTO> GetByIdAsync(Guid id)
        {
            var item = await _repo.GetByIdAsync(id);
            if (item == null) throw new KeyNotFoundException();
            return _mapper.Map<MetricGroupDTO>(item);
        }

        public async Task<Guid> CreateAsync(CreateMetricGroupRequest req, Guid userId)
        {
            var entity = _mapper.Map<MetricGroup>(req);
            entity.Id = Guid.NewGuid();
            await _repo.AddAsync(entity);
            await _uow.SaveChangesAsync();
            return entity.Id;
        }

        public async Task UpdateAsync(Guid id, UpdateMetricGroupRequest req, Guid userId)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException();
            entity.GroupName = req.GroupName;
            entity.DisplayOrder = req.DisplayOrder;
            _repo.Update(entity);
            await _uow.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id, Guid userId)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) throw new KeyNotFoundException();
            _repo.Delete(entity);
            await _uow.SaveChangesAsync();
        }
    }
}
