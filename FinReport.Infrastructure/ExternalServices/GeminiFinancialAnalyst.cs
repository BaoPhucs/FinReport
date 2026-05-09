using FinReport.Core.Application;
using FinReport.Core.Entity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json; // Dùng System.Text.Json cho nhẹ
using System.Text;
using System.Net.Http.Json; // Cần thiết cho PostAsJsonAsync

namespace FinReport.Infrastructure.ExternalServices
{
    public class GeminiFinancialAnalyst : IFinancialAnalyst
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly ILogger<GeminiFinancialAnalyst> _logger;

        public GeminiFinancialAnalyst(HttpClient httpClient, IConfiguration config, ILogger<GeminiFinancialAnalyst> logger)
        {
            _httpClient = httpClient;
            _apiKey = config["Gemini:ApiKey"];
            _logger = logger;
        }

        public async Task<List<ReportDetail>> AnalyzeReportAsync(byte[] fileContent, List<MetricDefinition> metricsToFind, Guid reportId)
        {
            if (string.IsNullOrEmpty(_apiKey))
            {
                _logger.LogError("Gemini API Key is missing.");
                return new List<ReportDetail>();
            }

            // 1. CHUẨN BỊ INPUT
            var metricsJson = JsonSerializer.Serialize(metricsToFind.Select(m => new
            {
                Code = m.MetricCode,
                Keyword = m.Description
            }));

            // Chuyển file sang Base64
            string base64File = Convert.ToBase64String(fileContent);

            // 2. PROMPT SIÊU ĐA NĂNG (MERGE CŨ + MỚI)
            var prompt = $@"
                You are an expert AI Financial Analyst specialized in Vietnamese Financial Statements (VAS).
                Analyze the provided FINANCIAL REPORT DOCUMENT (PDF/Image) to extract financial metrics.

                ### STEP 1: IDENTIFY ENTITY TYPE (Bank vs Enterprise)
                Look at the visual content and text to determine if it is a **BANK** (Ngân hàng) or a **STANDARD ENTERPRISE**.
                - Bank Keywords: ""Ngân hàng"", ""Tín dụng"", ""Thu nhập lãi thuần"", ""Dư nợ"".
                - Enterprise Keywords: ""Doanh thu bán hàng"", ""Giá vốn hàng bán"", ""Hàng tồn kho"".

                ### STEP 2: DYNAMIC MAPPING RULES
                Map the requested Metric Codes to the correct Vietnamese terms based on the identified Entity Type:

                1. **REV_NET** (Net Revenue):
                   - BANK: Map to ""Thu nhập lãi thuần"" OR ""Tổng thu nhập hoạt động"".
                   - STANDARD: Map to ""Doanh thu thuần"" (Net Revenue).

                2. **COGS** (Cost of Goods Sold):
                   - BANK: Map to ""Chi phí lãi và các chi phí tương tự"" (Interest Expenses).
                   - STANDARD: Map to ""Giá vốn hàng bán"".

                3. **PROFIT_GROSS** (Gross Profit):
                   - BANK: Map to ""Lợi nhuận thuần từ hoạt động kinh doanh trước chi phí dự phòng"".
                   - STANDARD: Map to ""Lợi nhuận gộp"".

                4. **PROFIT_NET**: Map to ""Lợi nhuận sau thuế"" (All types).

                5. **OTHER METRICS**: Use the provided Vietnamese 'Keyword' in the Input List.

                ### STEP 3: DATA EXTRACTION RULES (CRITICAL)
                - **Column Priority:** Look for columns labeled **""Lũy kế"" (Accumulated)** or **""Năm nay"" (Current Year)**.
                  -> IGNORE columns labeled ""Năm trước"" or ""Đầu năm"".
                - **Missing Data:** If a metric is not found, DO NOT include it.
                - **Page Number**: Identify the physical page number (starting from 1) where this value is located.

                - **BOUNDING BOX RULES (VERY IMPORTANT):**
                  For every value found, return the bounding box coordinates using this EXACT format:
                  1. **Format:** [ymin, xmin, ymax, xmax]
                  2. **Origin:** TOP-LEFT corner (0,0 is top-left).
                  3. **Scale:** Normalize coordinates to a 0-1000 scale.
                     - ymin: Top edge (0-1000)
                     - xmin: Left edge (0-1000)
                     - ymax: Bottom edge (0-1000)
                     - xmax: Right edge (0-1000)

                ### METRICS TO FIND
                {metricsJson}

                ### OUTPUT FORMAT
                Return ONLY a raw JSON array (no markdown):
                [
                    {{
                        ""MetricCode"": ""REV_NET"",
                        ""Value"": 1500000000,
                        ""Confidence"": 0.95,
                        ""BoundingBox"": [150, 100, 180, 200] 
                        ""Page"": 5
                    }}
                ]
            ";

            // 3. CẤU HÌNH REQUEST MULTIMODAL
            // Dùng gemini-2.0-flash hoặc 1.5-flash mới nhất để hỗ trợ Vision tốt
            var modelName = "gemini-2.5-flash";
            var requestUrl = $"https://generativelanguage.googleapis.com/v1beta/models/{modelName}:generateContent?key={_apiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new { text = prompt }, // Prompt chữ
                            new {
                                inline_data = new {
                                    mime_type = "application/pdf", // Hoặc image/png tùy file upload
                                    data = base64File // File PDF
                                }
                            }
                        }
                    }
                }
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(requestUrl, requestBody);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError($"Gemini API Error: {response.StatusCode} - {errorContent}");
                    throw new HttpRequestException($"Gemini API Failed: {response.StatusCode}");
                }

                var responseString = await response.Content.ReadAsStringAsync();

                // 4. PARSE KẾT QUẢ
                var resultList = ParseGeminiResponse(responseString);

                // 5. MAP SANG ENTITY
                var details = resultList.Select(item => new ReportDetail
                {
                    Id = Guid.NewGuid(),
                    ReportId = reportId,
                    MetricCode = item.MetricCode,
                    AiExtractedValue = item.Value,
                    ConfidenceScore = item.Confidence,
                    TextValue = item.Value.ToString(), // ĐỔI TÊN: AiRawText -> TextValue
                    IsVerified = false,
                    BoundingBoxJson = item.BoundingBox != null ? JsonSerializer.Serialize(item.BoundingBox) : null,
                    PageNumber = item.Page > 0 ? item.Page : 1,
                }).ToList();

                return details;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception in GeminiAnalysis: {ex.Message}");
                return new List<ReportDetail>();
            }
        }

        private List<ExtractedMetricDto> ParseGeminiResponse(string jsonResponse)
        {
            try
            {
                using var doc = JsonDocument.Parse(jsonResponse);

                // Trích xuất phần text trả lời của AI
                if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                    return new List<ExtractedMetricDto>();

                var text = candidates[0]
                            .GetProperty("content")
                            .GetProperty("parts")[0]
                            .GetProperty("text").GetString();

                if (string.IsNullOrEmpty(text)) return new List<ExtractedMetricDto>();

                _logger.LogInformation($"AI RAW RESPONSE: {text}");

                // Clean Markdown (nếu AI trả về ```json ... ```)
                text = text.Replace("```json", "").Replace("```", "").Trim();

                // Deserialize
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                return JsonSerializer.Deserialize<List<ExtractedMetricDto>>(text, options) ?? new List<ExtractedMetricDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error parsing Gemini JSON: {ex.Message}");
                return new List<ExtractedMetricDto>();
            }
        }

        // DTO nội bộ để hứng dữ liệu từ JSON
        private class ExtractedMetricDto
        {
            public string MetricCode { get; set; }
            public decimal Value { get; set; }
            public float Confidence { get; set; }
            public List<int> BoundingBox { get; set; }
            public int Page { get; set; }
        }
    }
}