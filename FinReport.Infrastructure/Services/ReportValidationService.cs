using FinReport.Core.Application;
using Microsoft.EntityFrameworkCore;
using NCalc;

namespace FinReport.Infrastructure.Services
{
    public class ReportValidationService : IReportValidationService
    {
        private readonly IReportDetailRepository _detailRepo;
        private readonly IMetricDefinitionRepository _metricRepo;
        private readonly IUnitOfWork _unitOfWork;

        public ReportValidationService(
            IReportDetailRepository detailRepo,
            IMetricDefinitionRepository metricRepo,
            IUnitOfWork unitOfWork)
        {
            _detailRepo = detailRepo;
            _metricRepo = metricRepo;
            _unitOfWork = unitOfWork;
        }

        public async Task ValidateReportAsync(Guid reportId)
        {
            // 1. Lấy dữ liệu chi tiết của báo cáo
            var details = await _detailRepo.Get(d => d.ReportId == reportId).ToListAsync();
            if (!details.Any()) return;

            // Dictionary tra cứu: [MetricCode] -> Value
            var valuesMap = details.ToDictionary(
                d => d.MetricCode,
                d => (double)(d.FinalValue ?? d.AiExtractedValue ?? 0)
            );

            // 2. Chỉ lấy những Metric có cấu hình TỰ ĐỘNG TÍNH TOÁN và có Công thức
            var autoMetrics = await _metricRepo.Get(m => m.IsAutoCalculated == true && !string.IsNullOrEmpty(m.Formula)).ToListAsync();

            // 3. Duyệt và kiểm tra
            foreach (var metric in autoMetrics)
            {
                var targetDetail = details.FirstOrDefault(d => d.MetricCode == metric.MetricCode);
                if (targetDetail == null) continue; // Báo cáo này ko chứa chỉ số đích thì bỏ qua

                try
                {
                    // Chạy thư viện NCalc để tính toán chuỗi công thức
                    var expression = new Expression(metric.Formula);
                    expression.EvaluateParameter += (name, args) =>
                    {
                        if (valuesMap.ContainsKey(name)) args.Result = valuesMap[name];
                        else args.Result = 0.0;
                    };

                    var calculatedValue = Convert.ToDecimal(expression.Evaluate());
                    var actualValue = targetDetail.FinalValue ?? targetDetail.AiExtractedValue ?? 0;
                    var tolerance = 1.0m; // Cho phép sai số 1 đơn vị

                    if (Math.Abs(actualValue - calculatedValue) <= tolerance)
                    {
                        targetDetail.IsMathMatched = true;
                        targetDetail.ValidationMessage = "OK";
                        targetDetail.ToolCalculatedValue = calculatedValue;
                    }
                    else
                    {
                        targetDetail.IsMathMatched = false;
                        targetDetail.ValidationMessage = $"Sai lệch: Máy tính ra {calculatedValue:N0}, báo cáo ghi {actualValue:N0}";
                        targetDetail.ToolCalculatedValue = calculatedValue;
                    }
                }
                catch (Exception ex)
                {
                    targetDetail.IsMathMatched = false;
                    targetDetail.ValidationMessage = $"Lỗi công thức: {ex.Message}";
                }

                _detailRepo.Update(targetDetail);
            }

            await _unitOfWork.SaveChangesAsync();
        }
    }
}