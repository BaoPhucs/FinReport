using AutoMapper;
using ClosedXML.Excel;
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.Enum;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;

namespace FinReport.Infrastructure.Services
{
    public class FinancialReportService : IFinancialReportService
    {
        private readonly IFinancialReportRepository _reportRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IBackgroundJobQueue _jobQueue;

        // THAY THẾ: 2 Repo cũ bằng 1 Repo Mới
        private readonly IReportDetailRepository _reportDetailRepository;
        private readonly IMetricDefinitionRepository _metricDefinitionRepository;

        private readonly INotificationService _notiService;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditLogService _auditLogService;
        private readonly IReportValidationService _validationService;
        private readonly IDistributedCache _cache;
        private readonly IMapper _mapper;

        public FinancialReportService(
            IFinancialReportRepository reportRepository,
            IFileStorageService fileStorageService,
            IUnitOfWork unitOfWork,
            IBackgroundJobQueue jobQueue,
            IReportDetailRepository reportDetailRepository, // Mới
            IMetricDefinitionRepository metricDefinitionRepository,
            ICurrentUserService currentUser,
            IAuditLogService auditLogService,
            IReportValidationService validationService,
            IDistributedCache cache,
            IMapper mapper,
            INotificationService notiService)
        {
            _reportRepository = reportRepository;
            _fileStorageService = fileStorageService;
            _unitOfWork = unitOfWork;
            _jobQueue = jobQueue;
            _reportDetailRepository = reportDetailRepository; // Mới
            _metricDefinitionRepository = metricDefinitionRepository;
            _currentUser = currentUser;
            _auditLogService = auditLogService;
            _validationService = validationService;
            _cache = cache;
            _mapper = mapper;
            _notiService = notiService;
        }

        public async Task<FinancialReportDTO> UploadReportAsync(UploadReportDTO uploadDto)
        {
            using var stream = uploadDto.File.OpenReadStream();
            var savedFileName = await _fileStorageService.UploadFileAsync(stream, uploadDto.File.FileName, uploadDto.File.ContentType);

            var report = new FinancialReport
            {
                Id = Guid.NewGuid(),
                CompanyId = uploadDto.CompanyId,
                ReportYear = uploadDto.Year,
                ReportPeriod = uploadDto.Period,
                PeriodType = uploadDto.PeriodType,
                FileUrl = savedFileName,
                FileName = uploadDto.File.FileName,
                Status = ReportStatus.Uploaded.ToString(),
                UploadedBy = _currentUser.UserId,
                UploadedAt = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified)
            };

            await _reportRepository.AddAsync(report);
            await _unitOfWork.SaveChangesAsync();

            var job = new ReportAnalysisJob
            {
                ReportId = report.Id,
                FileUrl = report.FileUrl,
                CompanyId = report.CompanyId,
                Year = report.ReportYear,
                Period = report.ReportPeriod
            };

            await _jobQueue.EnqueueAsync(job);

            // Gửi cho TOÀN BỘ Admin
            await _notiService.SendToRoleAsync("Admin", "Báo cáo mới tải lên", $"Nhân viên vừa tải lên báo cáo {report.FileName}.", report.Id);

            await _auditLogService.LogAsync(_currentUser.UserId, "UploadReport", $"Upload báo cáo mới: {report.FileName}", report.Id, null, "Uploaded");

            return new FinancialReportDTO { Id = report.Id, FileName = report.FileName, Status = report.Status };
        }

        public async Task<PagedResult<FinancialReportDTO>> GetAllReportsAsync(ReportRequestParameters param)
        {
            var query = _reportRepository.Get(x => true).Include(x => x.Company).Include(x => x.UploadedByNavigation).AsQueryable();

            if (!string.IsNullOrWhiteSpace(param.SearchTerm))
            {
                var term = param.SearchTerm.Trim().ToLower();
                query = query.Where(x => x.FileName.ToLower().Contains(term) || (x.Company != null && x.Company.CompanyName.ToLower().Contains(term)));
            }

            if (param.Year.HasValue) query = query.Where(x => x.ReportYear == param.Year.Value);
            if (param.Period.HasValue) query = query.Where(x => x.ReportPeriod == param.Period.Value);
            if (!string.IsNullOrWhiteSpace(param.Status)) query = query.Where(x => x.Status == param.Status);
            if (param.CompanyId.HasValue) query = query.Where(x => x.CompanyId == param.CompanyId.Value);
            if (param.UploadedBy.HasValue) query = query.Where(x => x.UploadedBy == param.UploadedBy.Value);

            query = string.IsNullOrWhiteSpace(param.SortBy)
                ? query.OrderByDescending(x => x.UploadedAt)
                : param.SortBy.ToLower() switch
                {
                    "filename" => param.IsDescending ? query.OrderByDescending(x => x.FileName) : query.OrderBy(x => x.FileName),
                    "year" => param.IsDescending ? query.OrderByDescending(x => x.ReportYear) : query.OrderBy(x => x.ReportYear),
                    "status" => param.IsDescending ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),
                    "company" => param.IsDescending ? query.OrderByDescending(x => x.Company.CompanyName) : query.OrderBy(x => x.Company.CompanyName),
                    _ => param.IsDescending ? query.OrderByDescending(x => x.UploadedAt) : query.OrderBy(x => x.UploadedAt),
                };

            var totalCount = await query.CountAsync();
            var items = await query.Skip((param.PageNumber - 1) * param.PageSize).Take(param.PageSize).ToListAsync();

            var dtos = _mapper.Map<List<FinancialReportDTO>>(items);
            return new PagedResult<FinancialReportDTO>(dtos, totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<ReportDetailDTO> GetReportDetailAsync(Guid reportId)
        {
            var report = await _reportRepository.Get(x => x.Id == reportId).Include(x => x.Company).FirstOrDefaultAsync();
            if (report == null) throw new KeyNotFoundException("Report not found");

            // THAY ĐỔI: Lấy từ bảng ReportDetail
            var details = await _reportDetailRepository.Get(d => d.ReportId == reportId).ToListAsync();
            var detailsDto = _mapper.Map<List<ExtractedDataDTO>>(details);

            if (detailsDto.Any())
            {
                var metricCodes = detailsDto.Select(x => x.MetricCode).Distinct().ToList();
                var metrics = await _metricDefinitionRepository.Get(m => metricCodes.Contains(m.MetricCode)).ToListAsync();

                foreach (var item in detailsDto)
                {
                    var metricInfo = metrics.FirstOrDefault(m => m.MetricCode == item.MetricCode);
                    item.MetricName = metricInfo?.MetricNameVi ?? item.MetricCode;
                }
            }

            return new ReportDetailDTO
            {
                ReportId = report.Id,
                Ticker = report.Company.Ticker,
                FileName = report.FileName,
                CompanyName = report.Company?.CompanyName ?? "Unknown",
                Year = report.ReportYear,
                Period = report.ReportPeriod,
                PeriodType = report.PeriodType,
                Status = report.Status,
                UploadedAt = report.UploadedAt,
                UploadedBy = report.UploadedBy,
                RejectionReason = report.RejectionReason,
                Details = detailsDto.OrderBy(x => x.MetricCode).ToList()
            };
        }

        public async Task UpdateReportDataAsync(Guid reportId, List<MetricUpdateItem> updates, Guid userId)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");

            if (report.Status == ReportStatus.Approved.ToString())
                throw new InvalidOperationException("Không thể sửa báo cáo đã được duyệt!");

            // Cập nhật dữ liệu vào ReportDetail
            var details = await _reportDetailRepository.Get(d => d.ReportId == reportId).ToListAsync();

            foreach (var updateItem in updates)
            {
                var detail = details.FirstOrDefault(d => d.MetricCode == updateItem.MetricCode);
                if (detail != null)
                {
                    detail.FinalValue = updateItem.NewValue;
                    detail.IsVerified = true;
                    _reportDetailRepository.Update(detail);
                }
            }

            if (report.Status == ReportStatus.Rejected.ToString())
            {
                report.Status = ReportStatus.Draft.ToString();
            }

            _reportRepository.Update(report);
            await _unitOfWork.SaveChangesAsync();

            await _validationService.ValidateReportAsync(reportId);

            await _auditLogService.LogAsync(userId, "EditReportDetail", $"Cập nhật {updates.Count} chỉ số", reportId, null, JsonConvert.SerializeObject(updates));
        }

        public async Task DeleteReportAsync(Guid reportId)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");

            // Xóa file vật lý
            try { await _fileStorageService.DeleteFileAsync(report.FileUrl); } catch { }

            // Chỉ cần xóa Report, các dữ liệu Detail sẽ bị Cascade Delete (nếu cấu hình DB) hoặc EF tự xóa.
            _reportRepository.Remove(report);
            await _unitOfWork.SaveChangesAsync();

            await _auditLogService.LogAsync(_currentUser.UserId, "DeleteReport", $"Deleted report: {report.FileName}", reportId, null, null);
        }

        public async Task SubmitForApprovalAsync(Guid reportId, Guid userId)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");

            if (report.Status != ReportStatus.Draft.ToString() && report.Status != ReportStatus.Rejected.ToString())
                throw new InvalidOperationException("Chỉ có thể gửi duyệt báo cáo ở trạng thái Nháp hoặc Bị từ chối.");

            report.Status = ReportStatus.PendingApproval.ToString();
            _reportRepository.Update(report);
            await _unitOfWork.SaveChangesAsync();

            await _notiService.SendToRoleAsync("Admin", "Yêu cầu duyệt", $"Báo cáo {report.FileName} đang chờ bạn phê duyệt.", report.Id);

            await _auditLogService.LogAsync(userId, "SubmitReport", $"Gửi duyệt báo cáo: {report.FileName}", reportId, "Draft", "PendingApproval");
        }

        public async Task RejectReportAsync(Guid reportId, Guid userId, string reason)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");

            if (report.Status != ReportStatus.PendingApproval.ToString())
                throw new InvalidOperationException("Chỉ có thể từ chối báo cáo đang chờ duyệt.");

            report.Status = ReportStatus.Rejected.ToString();
            report.RejectionReason = reason;

            _reportRepository.Update(report);
            await _unitOfWork.SaveChangesAsync();

            // Gửi ngược lại cho đúng cái ông đã Upload
            await _notiService.SendToUserAsync(report.UploadedBy.Value, "Báo cáo đã bị từ chối!", $"Báo cáo {report.FileName} đã bị từ chối.", report.Id);

            await _auditLogService.LogAsync(userId, "RejectReport", $"Từ chối báo cáo {report.FileName}", reportId, "PendingApproval", "Rejected");
        }

        // =========================================================
        // SỰ THAY ĐỔI LỚN NHẤT LÀ Ở HÀM NÀY: KHÔNG CẦN COPY SANG BẢNG FINAL NỮA
        // =========================================================
        public async Task ApproveReportAsync(Guid reportId, Guid userId)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");

            if (report.Status != ReportStatus.PendingApproval.ToString())
                throw new InvalidOperationException("Chỉ có thể duyệt báo cáo đang chờ duyệt.");

            var details = await _reportDetailRepository.Get(d => d.ReportId == reportId).ToListAsync();
            if (details.Any(d => d.IsVerified != true)) throw new Exception("Vui lòng kiểm tra hết các chỉ số trước khi duyệt.");

            // Chỉ việc bật Status sang Approved. Hệ thống Dashboard sẽ tự biết query những báo cáo này!
            report.Status = ReportStatus.Approved.ToString();
            report.ApprovedBy = userId;
            report.ApprovedAt = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(7), DateTimeKind.Unspecified);

            _reportRepository.Update(report);
            await _unitOfWork.SaveChangesAsync();

            // Xóa cache Dashboard của công ty này đi để nó cập nhật lại số liệu mới
            await _cache.RemoveAsync($"Dashboard_{report.CompanyId}");

            // Gửi ngược lại cho đúng cái ông đã Upload
            await _notiService.SendToUserAsync(report.UploadedBy.Value, "Báo cáo đã duyệt!", $"Báo cáo {report.FileName} đã được duyệt.", report.Id);

            await _auditLogService.LogAsync(userId, "ApproveReport", $"Đã duyệt báo cáo {report.FileName}", reportId, "PendingApproval", "Approved");
        }

        public async Task<DashboardSummaryDTO> GetDashboardSummaryAsync(Guid companyId)
        {
            string cacheKey = $"Dashboard_{companyId}";
            string? cachedData = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(cachedData))
                return JsonConvert.DeserializeObject<DashboardSummaryDTO>(cachedData);

            // THAY ĐỔI: Query thẳng từ ReportDetail, CHỈ lấy những Report có Status = "Approved"
            var data = await _reportDetailRepository
                .Get(x => x.Report.CompanyId == companyId && x.Report.Status == ReportStatus.Approved.ToString())
                .Include(x => x.Report)
                .ThenInclude(r => r.Company)
                .ToListAsync();

            if (!data.Any()) return new DashboardSummaryDTO();

            var revenueChart = data.Where(x => x.MetricCode == "REV_NET")
                .OrderBy(x => x.Report.ReportYear).ThenBy(x => x.Report.ReportPeriod)
                .Select(x => new ChartDataDTO { Label = $"{x.Report.ReportYear} - Q{x.Report.ReportPeriod}", Value = x.FinalValue ?? x.AiExtractedValue ?? 0 })
                .ToList();

            var profitChart = data.Where(x => x.MetricCode == "PROFIT_NET")
                .OrderBy(x => x.Report.ReportYear).ThenBy(x => x.Report.ReportPeriod)
                .Select(x => new ChartDataDTO { Label = $"{x.Report.ReportYear} - Q{x.Report.ReportPeriod}", Value = x.FinalValue ?? x.AiExtractedValue ?? 0 })
                .ToList();

            var realCompanyName = data.FirstOrDefault()?.Report.Company.CompanyName ?? "Unknown Company";

            var resultDto = new DashboardSummaryDTO
            {
                CompanyName = realCompanyName,
                RevenueTrend = revenueChart,
                ProfitTrend = profitChart
            };

            await _cache.SetStringAsync(cacheKey, JsonConvert.SerializeObject(resultDto), new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30) });
            return resultDto;
        }

        public async Task<(byte[] fileContent, string fileName)> ExportReportToExcelAsync(Guid reportId)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");

            // Đọc từ Detail
            var details = await _reportDetailRepository.Get(d => d.ReportId == reportId).ToListAsync();
            var metrics = await _metricDefinitionRepository.Get(m => true).ToListAsync();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Financial Report");

                worksheet.Cell(1, 1).Value = "MÃ BÁO CÁO:"; worksheet.Cell(1, 2).Value = report.FileName;
                worksheet.Cell(2, 1).Value = "NĂM:"; worksheet.Cell(2, 2).Value = report.ReportYear;
                worksheet.Cell(3, 1).Value = "KỲ:"; worksheet.Cell(3, 2).Value = report.ReportPeriod;

                var currentRow = 5;
                worksheet.Cell(currentRow, 1).Value = "Mã Chỉ Số";
                worksheet.Cell(currentRow, 2).Value = "Tên Chỉ Số";
                worksheet.Cell(currentRow, 3).Value = "Giá Trị";

                var headerRange = worksheet.Range(currentRow, 1, currentRow, 3);
                headerRange.Style.Font.Bold = true; headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;

                foreach (var item in details)
                {
                    currentRow++;
                    var metricName = metrics.FirstOrDefault(m => m.MetricCode == item.MetricCode)?.MetricNameVi ?? item.MetricCode;
                    worksheet.Cell(currentRow, 1).Value = item.MetricCode;
                    worksheet.Cell(currentRow, 2).Value = metricName;

                    // Ưu tiên số Final
                    worksheet.Cell(currentRow, 3).Value = item.FinalValue ?? item.AiExtractedValue ?? 0;
                    worksheet.Cell(currentRow, 3).Style.NumberFormat.Format = "#,##0";
                }
                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return (stream.ToArray(), $"Report_{report.ReportYear}_Q{report.ReportPeriod}.xlsx");
                }
            }
        }

        public async Task<(Stream stream, string contentType, string fileName)> GetReportFileAsync(Guid reportId)
        {
            var report = await _reportRepository.GetByIdAsync(reportId);
            if (report == null) throw new KeyNotFoundException("Report not found");
            var stream = await _fileStorageService.GetFileAsync(report.FileUrl);
            return (stream, "application/pdf", report.FileName);
        }
    }
}