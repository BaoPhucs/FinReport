using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;

namespace FinReport.Infrastructure.Services
{
    public class ChatBotService : IChatBotService
    {
        private readonly IReportDetailRepository _detailRepo; // ĐỔI Repo
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string MODEL_ID = "gemini-2.5-flash";

        public ChatBotService(
            IReportDetailRepository detailRepo,
            HttpClient httpClient,
            IConfiguration config)
        {
            _detailRepo = detailRepo;
            _httpClient = httpClient;
            _apiKey = config["Gemini:ApiKey"];
        }

        public async Task<ChatResponse> AskQuestionAsync(ChatRequest request)
        {
            // 1. CHỈ lấy dữ liệu từ báo cáo đã APPROVED
            var query = _detailRepo.Get(x => x.Report.Status == "Approved")
                                   .Include(x => x.Report)
                                   .ThenInclude(r => r.Company)
                                   .AsQueryable();

            if (request.CompanyId.HasValue)
            {
                query = query.Where(x => x.Report.CompanyId == request.CompanyId.Value);
            }

            var financialData = await query.OrderByDescending(x => x.Report.ReportYear)
                                           .ThenByDescending(x => x.Report.ReportPeriod)
                                           .Take(200)
                                           .ToListAsync();

            if (!financialData.Any())
            {
                return new ChatResponse { Answer = "Tôi chưa có dữ liệu tài chính phù hợp trong hệ thống.", Sources = new List<string>() };
            }

            var contextBuilder = new StringBuilder();
            contextBuilder.AppendLine("DỮ LIỆU TÀI CHÍNH (Đã được xác thực):");
            contextBuilder.AppendLine("| Công ty | Năm | Kỳ | Mã Chỉ số | Tên Chỉ số | Giá trị |");
            contextBuilder.AppendLine("|---|---|---|---|---|---|");

            foreach (var item in financialData)
            {
                // Ưu tiên lấy số FinalValue, nếu null lấy số AI
                var val = item.FinalValue ?? item.AiExtractedValue ?? 0;
                contextBuilder.AppendLine($"| {item.Report.Company.CompanyName} | {item.Report.ReportYear} | {item.Report.ReportPeriod} | {item.MetricCode} | {item.MetricCode} | {val:N0} |");
            }

            var prompt = $@"
                Bạn là một Trợ lý Phân tích Tài chính chuyên nghiệp (AI Financial Analyst).
    
                NHIỆM VỤ:
                Trả lời câu hỏi của người dùng dựa trên CHÍNH XÁC dữ liệu được cung cấp dưới đây.
    
                QUY TẮC:
                1. Chỉ dùng dữ liệu trong phần [DỮ LIỆU TÀI CHÍNH]. Không bịa ra số liệu.
                2. Nếu dữ liệu không có trong bảng, hãy nói ""Xin lỗi, tôi không tìm thấy thông tin này trong cơ sở dữ liệu"".
                3. Khi trả lời, hãy phân tích xu hướng (tăng/giảm) nếu có đủ số liệu nhiều năm.
                4. Trình bày câu trả lời ngắn gọn, chuyên nghiệp, có thể dùng Markdown (Bold, List) để đẹp mắt.
                5. Luôn trích dẫn nguồn (Ví dụ: Số liệu từ báo cáo Năm 2024 Kỳ 1).

                [DỮ LIỆU TÀI CHÍNH]
                {contextBuilder}

                [CÂU HỎI NGƯỜI DÙNG]
                {request.Message}
            ";

            var answer = await CallGeminiAsync(prompt);

            return new ChatResponse
            {
                Answer = answer,
                Sources = financialData.Select(x => $"{x.Report.Company.CompanyName} {x.Report.ReportYear}-Q{x.Report.ReportPeriod}").Distinct().Take(5).ToList()
            };
        }

        private async Task<string> CallGeminiAsync(string prompt)
        {
            if (string.IsNullOrEmpty(_apiKey)) return "Lỗi: Chưa cấu hình Gemini API Key.";
            var requestBody = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };
            var jsonContent = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{MODEL_ID}:generateContent?key={_apiKey}";

            try
            {
                var response = await _httpClient.PostAsync(url, jsonContent);
                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    return $"Gemini API Error ({response.StatusCode}): {errorBody}";
                }
                var jsonResponse = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(jsonResponse);
                string result = json["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();
                return result ?? "Không có phản hồi từ AI.";
            }
            catch (Exception ex)
            {
                return $"Lỗi Server: {ex.Message}";
            }
        }
    }
}