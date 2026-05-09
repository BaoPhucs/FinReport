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
    public class CompanyService : ICompanyService
    {
        private readonly ICompanyRepository _companyRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IAuditLogService _auditLogService; 

        public CompanyService(
            ICompanyRepository companyRepo,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IAuditLogService auditLogService)
        {
            _companyRepo = companyRepo;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _auditLogService = auditLogService;
        }

        public async Task<PagedResult<CompanyDTO>> GetAllCompaniesAsync(CompanyRequestParameters param)
        {
            // 1. Khởi tạo Query (Chưa chạy xuống DB)
            var query = _companyRepo.Get(x => true).Include(x => x.Industry).AsQueryable();

            // 2. FILTER (Lọc dữ liệu)
            if (!string.IsNullOrWhiteSpace(param.SearchTerm))
            {
                var term = param.SearchTerm.Trim().ToLower();
                query = query.Where(x => x.Ticker.ToLower().Contains(term) ||
                                         x.CompanyName.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(param.Ticker))
                query = query.Where(x => x.Ticker.ToLower().Contains(param.Ticker.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(param.CompanyName))
                query = query.Where(x => x.CompanyName.ToLower().Contains(param.CompanyName.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(param.StockExchange))
                query = query.Where(x => x.StockExchange.ToLower().Contains(param.StockExchange.Trim().ToLower()));

            if (!string.IsNullOrWhiteSpace(param.Website))
                query = query.Where(x => x.Website.ToLower().Contains(param.Website.Trim().ToLower()));

            // 3. SORTING (Sắp xếp)
            // Mặc định sắp xếp theo Ticker nếu không chọn gì
            if (string.IsNullOrWhiteSpace(param.SortBy))
            {
                query = query.OrderBy(x => x.Ticker);
            }
            else
            {
                switch (param.SortBy.ToLower())
                {
                    case "companyname":
                        query = param.IsDescending ? query.OrderByDescending(x => x.CompanyName) : query.OrderBy(x => x.CompanyName);
                        break;
                    case "industrycode":
                        query = param.IsDescending ? query.OrderByDescending(x => x.Industry.Code) : query.OrderBy(x => x.Industry.Code);
                        break;
                    case "stockexchange":
                        query = param.IsDescending ? query.OrderByDescending(x => x.StockExchange) : query.OrderBy(x => x.StockExchange);
                        break;
                    default: 
                        query = param.IsDescending ? query.OrderByDescending(x => x.Ticker) : query.OrderBy(x => x.Ticker);
                        break;
                }
            }

            // 4. PAGING (Phân trang)
            var totalCount = await query.CountAsync();

            // Thực hiện cắt trang (Skip/Take)
            var items = await query
                .Skip((param.PageNumber - 1) * param.PageSize)
                .Take(param.PageSize)
                .ToListAsync();

            // Map sang DTO
            var dtos = _mapper.Map<List<CompanyDTO>>(items);

            return new PagedResult<CompanyDTO>(dtos, totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<CompanyDTO> GetCompanyByIdAsync(Guid id)
        {
            var company = await _companyRepo.Get(x => x.Id == id)
                                            .Include(x => x.Industry)
                                            .FirstOrDefaultAsync();

            if (company == null) throw new KeyNotFoundException("Company not found");

            return _mapper.Map<CompanyDTO>(company);
        }

        public async Task<Guid> CreateCompanyAsync(CreateCompanyRequest request, Guid userId)
        {
            // Kiểm tra trùng Ticker
            var exists = await _companyRepo.Get(c => c.Ticker == request.Ticker).AnyAsync();
            if (exists) throw new Exception($"Ticker {request.Ticker} already exists!");

            var company = _mapper.Map<Company>(request);
            company.Id = Guid.NewGuid();

            await _companyRepo.AddAsync(company);
            await _unitOfWork.SaveChangesAsync();

            // GHI LOG: Create
            await _auditLogService.LogAsync(
                userId,
                "CreateCompany",
                $"Tạo mới công ty: {company.Ticker}",
                null,
                null,
                JsonConvert.SerializeObject(request));

            return company.Id;
        }

        public async Task UpdateCompanyAsync(Guid id, UpdateCompanyRequest request, Guid userId)
        {
            var company = await _companyRepo.GetByIdAsync(id);
            if (company == null) throw new KeyNotFoundException("Company not found");

            // Serialize dữ liệu cũ để lưu log
            var oldValue = JsonConvert.SerializeObject(new
            {
                company.CompanyName,
                company.IndustryId,
                company.StockExchange,
                company.Website
            });

            // Update các trường
            company.CompanyName = request.CompanyName;
            company.IndustryId = request.IndustryId;
            company.StockExchange = request.StockExchange;
            company.Website = request.Website;
            company.Description = request.Description;

            _companyRepo.Update(company);
            await _unitOfWork.SaveChangesAsync();

            // GHI LOG: Update
            var newValue = JsonConvert.SerializeObject(request);
            await _auditLogService.LogAsync(
                userId,
                "UpdateCompany",
                $"Cập nhật công ty: {company.Ticker}",
                null,
                oldValue,
                newValue);
        }

        public async Task DeleteCompanyAsync(Guid id, Guid userId)
        {
            var company = await _companyRepo.GetByIdAsync(id);
            if (company == null) throw new KeyNotFoundException("Company not found");

            // Lưu thông tin để log
            var companyInfo = JsonConvert.SerializeObject(company);
            var ticker = company.Ticker;

            _companyRepo.Delete(company);
            await _unitOfWork.SaveChangesAsync();

            // GHI LOG: Delete
            await _auditLogService.LogAsync(
                userId,
                "DeleteCompany",
                $"Xóa công ty: {ticker}",
                null,
                companyInfo,
                "Deleted");
        }
    }
}
