using AutoMapper;
using FinReport.Core.Application;
using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;

namespace FinReport.Infrastructure.Services
{
    public class AnalysisService : IAnalysisService
    {
        private readonly IAnalysisReportRepository _analysisRepo;
        private readonly IAnalysisReportConfigRepository _configRepo;
        private readonly IReportDetailRepository _reportDetailRepo;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string MODEL_ID = "gemini-2.5-flash"; // Model chuyên xử lý text nhanh

        public AnalysisService(
            IAnalysisReportRepository analysisRepo,
            IAnalysisReportConfigRepository configRepo,
            IReportDetailRepository reportDetailRepo,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            HttpClient httpClient,
            IConfiguration config)
        {
            _analysisRepo = analysisRepo;
            _configRepo = configRepo;
            _reportDetailRepo = reportDetailRepo;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _httpClient = httpClient;
            _apiKey = config["Gemini:ApiKey"];
        }

        public async Task<AnalysisReportDTO> GenerateReportAsync(GenerateAnalysisRequest request, Guid userId)
        {
            var query = _reportDetailRepo.Get(x => x.Report.Status == "Approved");

            // 1. Nếu có CompanyId -> Lọc cứng theo công ty đó luôn
            if (request.CompanyId.HasValue)
            {
                query = query.Where(x => x.Report.CompanyId == request.CompanyId.Value);
            }

            // 2. Nếu có ReportIds -> Lọc tiếp theo các ID báo cáo này
            if (request.ReportIds != null && request.ReportIds.Any())
            {
                query = query.Where(x => request.ReportIds.Contains(x.ReportId));
            }

            // 3. Nếu có MetricCodes -> Lọc tiếp theo chỉ số
            if (request.MetricCodes != null && request.MetricCodes.Any())
            {
                query = query.Where(x => request.MetricCodes.Contains(x.MetricCode));
            }

            // Execute Query xuống DB
            var reportData = await query
                .Include(x => x.Report)
                .ThenInclude(r => r.Company)
                .Include(x => x.MetricCodeNavigation)
                .ToListAsync();

            if (!reportData.Any())
                throw new Exception("Không tìm thấy dữ liệu hợp lệ để phân tích (Có thể báo cáo chưa được duyệt hoặc công ty chưa có dữ liệu).");

            // 2. Xây dựng Prompt (Ngữ cảnh) gửi cho AI
            var contextBuilder = new StringBuilder();
            contextBuilder.AppendLine("DỮ LIỆU TÀI CHÍNH:");
            foreach (var item in reportData.OrderBy(x => x.Report.ReportYear).ThenBy(x => x.Report.ReportPeriod))
            {
                var val = item.FinalValue ?? item.AiExtractedValue ?? 0;
                var metricName = item.MetricCodeNavigation?.MetricNameVi ?? item.MetricCode;
                var period = item.Report.PeriodType == "Quarterly" ? $"Q{item.Report.ReportPeriod}/{item.Report.ReportYear}" : $"Năm {item.Report.ReportYear}";

                contextBuilder.AppendLine($"- {item.Report.Company.CompanyName} ({period}) | {metricName}: {val:N0} VNĐ");
            }

            var prompt = $@"
                Bạn là một chuyên gia phân tích tài chính cao cấp.
                Dựa trên [DỮ LIỆU TÀI CHÍNH] bên dưới, hãy thực hiện yêu cầu sau của người dùng:
                '{request.UserPrompt}'

                [DỮ LIỆU TÀI CHÍNH]:
                {contextBuilder}

                YÊU CẦU ĐẦU RA:
                1. Trả về định dạng Markdown chuyên nghiệp (có Heading, Bullet points).
                2. Phân tích rõ xu hướng (tăng/giảm) và đưa ra nhận xét, lý do (nếu suy luận được từ số liệu).
                3. Chỉ dùng số liệu cung cấp, không bịa đặt số liệu khác.
            ";

            // 3. Gọi Gemini API
            var contentResponse = await CallGeminiAsync(prompt);

            var vietnamTime = DateTime.UtcNow.AddHours(7);
            var timestampForDb = DateTime.SpecifyKind(vietnamTime, DateTimeKind.Unspecified);

            // Trích xuất danh sách mã chứng khoán (Ticker) từ dữ liệu
            var tickers = reportData.Select(x => x.Report.Company.Ticker).Distinct().ToList();
            string companyNames = tickers.Count > 3
                ? string.Join(", ", tickers.Take(3)) + "..."
                : string.Join(", ", tickers);

            // Trích xuất một đoạn ngắn từ câu hỏi của User để làm chủ đề
            string topic = string.IsNullOrWhiteSpace(request.UserPrompt)
                ? "Phân tích tài chính"
                : (request.UserPrompt.Length > 50 ? request.UserPrompt.Substring(0, 50) + "..." : request.UserPrompt);

            // 4. Lưu kết quả vào DB
            var reportId = Guid.NewGuid();
            var title = $"{companyNames} - {topic} ({vietnamTime:dd/MM/yyyy HH:mm})";

            var analysisReport = new AnalysisReport
            {
                Id = reportId,  
                UserId = userId,
                Title = title,
                Content = contentResponse,
                CreatedAt = timestampForDb
            };

            var analysisConfig = new AnalysisReportConfig
            {
                Id = Guid.NewGuid(),
                AnalysisReportId = reportId,
                ReportIdsJson = JsonConvert.SerializeObject(request.ReportIds),
                MetricCodesJson = JsonConvert.SerializeObject(request.MetricCodes),
                UserPrompt = request.UserPrompt
            };

            await _analysisRepo.AddAsync(analysisReport);
            await _configRepo.AddAsync(analysisConfig);
            await _unitOfWork.SaveChangesAsync();

            // 5. Trả về kết quả
            return new AnalysisReportDTO
            {
                Id = reportId,
                Title = title,
                Content = contentResponse,
                CreatedAt = analysisReport.CreatedAt,
                ReportIdsJson = analysisConfig.ReportIdsJson,
                MetricCodesJson = analysisConfig.MetricCodesJson,
                UserPrompt = analysisConfig.UserPrompt
            };
        }

        public async Task<PagedResult<AnalysisReportDTO>> GetHistoryAsync(AnalysisReportRequestParameters param, Guid? userId = null)
        {
            var query = _analysisRepo.Get(x => true).Include(x => x.Config).AsQueryable();

            //if (userId.HasValue)
            //{
            //    query = query.Where(x => x.UserId == userId.Value);
            //}

            if (!string.IsNullOrWhiteSpace(param.Title))
            {
                query = query.Where(x => x.Title.ToLower().Contains(param.Title.Trim().ToLower()));
            }

            var totalCount = await query.CountAsync();
            var items = await query.OrderByDescending(x => x.CreatedAt)
                                   .Skip((param.PageNumber - 1) * param.PageSize)
                                   .Take(param.PageSize)
                                   .ToListAsync();

            var dtos = _mapper.Map<List<AnalysisReportDTO>>(items);
            return new PagedResult<AnalysisReportDTO>(dtos, totalCount, param.PageNumber, param.PageSize);
        }

        public async Task<AnalysisReportDTO> GetDetailAsync(Guid id)
        {
            var report = await _analysisRepo.Get(x => x.Id == id).Include(x => x.Config).FirstOrDefaultAsync();
            if (report == null) throw new KeyNotFoundException("Không tìm thấy báo cáo phân tích.");

            return _mapper.Map<AnalysisReportDTO>(report);
        }

        // Hàm phụ gọi API Gemini (Giống hệt ChatBot)
        private async Task<string> CallGeminiAsync(string prompt)
        {
            var requestBody = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };
            var jsonContent = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{MODEL_ID}:generateContent?key={_apiKey}";

            var response = await _httpClient.PostAsync(url, jsonContent);
            if (!response.IsSuccessStatusCode) throw new Exception("Lỗi kết nối tới AI: " + await response.Content.ReadAsStringAsync());

            var jsonResponse = await response.Content.ReadAsStringAsync();
            var json = JObject.Parse(jsonResponse);
            return json["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString() ?? "Không thể tạo báo cáo.";
        }
    }
}