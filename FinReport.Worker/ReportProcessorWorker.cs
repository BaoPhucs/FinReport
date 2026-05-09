using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Core.Enum;
using FinReport.Core.ViewModel;
using FinReport.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Worker
{
    public class ReportProcessorWorker : BackgroundService
    {
        private readonly ILogger<ReportProcessorWorker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ReportProcessorWorker(ILogger<ReportProcessorWorker> logger, IServiceProvider serviceProvider, IHubContext<NotificationHub> hubContext)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _hubContext = hubContext;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Worker started looking for jobs...");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var jobQueue = scope.ServiceProvider.GetRequiredService<IBackgroundJobQueue>();
                        var job = await jobQueue.DequeueAsync();

                        if (job != null)
                        {
                            _logger.LogInformation($"Processing Report: {job.ReportId}");
                            await ProcessJobAsync(job, scope);
                        }
                        else
                        {
                            await Task.Delay(1000, stoppingToken);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing job");
                }
            }
        }

        private async Task ProcessJobAsync(ReportAnalysisJob job, IServiceScope scope)
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var reportRepo = scope.ServiceProvider.GetRequiredService<IFinancialReportRepository>();
            var fileService = scope.ServiceProvider.GetRequiredService<IFileStorageService>();
            var ocrService = scope.ServiceProvider.GetRequiredService<IOcrService>();
            var analystService = scope.ServiceProvider.GetRequiredService<IFinancialAnalyst>();
            var metricRepo = scope.ServiceProvider.GetRequiredService<IMetricDefinitionRepository>();
            var detailRepo = scope.ServiceProvider.GetRequiredService<IReportDetailRepository>();
            var validationService = scope.ServiceProvider.GetRequiredService<IReportValidationService>();

            // THAY ĐỔI TẠI ĐÂY: Dùng INotificationService thay cho IFcmService
            var notiService = scope.ServiceProvider.GetRequiredService<INotificationService>();

            FinancialReport? report = null;

            try
            {
                report = await reportRepo.GetByIdAsync(job.ReportId);
                if (report != null)
                {
                    report.Status = ReportStatus.Processing.ToString();
                    reportRepo.Update(report);
                    await unitOfWork.SaveChangesAsync();
                }

                _logger.LogInformation($"1. Downloading file: {job.FileUrl}");
                using var fileStream = await fileService.GetFileAsync(job.FileUrl);

                using var memoryStream = new MemoryStream();
                await fileStream.CopyToAsync(memoryStream);
                var fileBytes = memoryStream.ToArray();

                _logger.LogInformation("3. Getting Metrics Definition...");
                var metrics = await metricRepo.Get(m => m.IsAutoCalculated == false || m.IsAutoCalculated == null).ToListAsync();

                _logger.LogInformation("4. Sending to Gemini AI...");
                var details = await analystService.AnalyzeReportAsync(fileBytes, metrics, job.ReportId);

                _logger.LogInformation($"5. Saving {details.Count} data points...");

                foreach (var detail in details)
                {
                    await detailRepo.AddAsync(detail);
                }

                report = await reportRepo.GetByIdAsync(job.ReportId);
                if (report != null)
                {
                    report.Status = ReportStatus.Draft.ToString();
                    reportRepo.Update(report);
                }

                await unitOfWork.SaveChangesAsync();

                _logger.LogInformation("6. Validating Math Logic...");
                await validationService.ValidateReportAsync(job.ReportId);

                _logger.LogInformation("Done! Report is ready for review.");

                if (report != null && report.UploadedBy.HasValue)
                {
                    // Gửi qua Web (SignalR) - GIỮ NGUYÊN
                    var userIdStr = report.UploadedBy.Value.ToString();
                    await _hubContext.Clients.User(userIdStr).SendAsync("ReceiveNotification", new
                    {
                        Type = "Success",
                        Message = $"Báo cáo {report.FileName} đã xử lý và kiểm tra logic xong!",
                        ReportId = job.ReportId
                    });

                    // Gửi qua INotificationService (Lưu vào DB và gọi Expo)
                    await notiService.SendToUserAsync(
                        report.UploadedBy.Value,
                        "Phân tích Báo cáo hoàn tất! 📊",
                        $"Báo cáo {report.FileName} của bạn đã được AI phân tích xong. Vui lòng kiểm tra lại số liệu.",
                        job.ReportId
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error processing job: {ex.Message}");
                if (report == null)
                {
                    try { report = await reportRepo.GetByIdAsync(job.ReportId); } catch { }
                }

                if (report != null)
                {
                    try
                    {
                        report.Status = ReportStatus.Failed.ToString();
                        reportRepo.Update(report);
                        await unitOfWork.SaveChangesAsync();
                    }
                    catch (Exception dbEx) { _logger.LogError("Lỗi update Failed: " + dbEx.Message); }
                }

                if (report != null && report.UploadedBy.HasValue)
                {
                    var userIdStr = report.UploadedBy.Value.ToString();
                    await _hubContext.Clients.User(userIdStr).SendAsync("ReceiveNotification", new
                    {
                        Type = "Error",
                        Message = $"Lỗi xử lý file {report.FileName}: {ex.Message}",
                        ReportId = job.ReportId
                    });

                    // Gửi lỗi qua INotificationService
                    await notiService.SendToUserAsync(
                        report.UploadedBy.Value,
                        "Phân tích Báo cáo thất bại ❌",
                        $"Có lỗi xảy ra khi xử lý file {report.FileName}. Vui lòng kiểm tra lại định dạng file hoặc thử lại sau.",
                        job.ReportId
                    );
                }
            }
        }
    }
}