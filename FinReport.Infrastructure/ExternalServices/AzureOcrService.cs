using Azure;
//using Azure.AI.DocumentIntelligence;
using Azure.AI.FormRecognizer.DocumentAnalysis;
using FinReport.Core.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.ExternalServices
{
    public class AzureOcrService : IOcrService
    {
        private readonly string _endpoint;
        private readonly string _apiKey;
        private readonly ILogger<AzureOcrService> _logger;

        public AzureOcrService(IConfiguration config, ILogger<AzureOcrService> logger)
        {
            _endpoint = config["AzureAi:Endpoint"];
            _apiKey = config["AzureAi:ApiKey"];
            _logger = logger;
        }

        public async Task<string> ExtractTextFromPdfAsync(Stream fileStream)
        {
            try
            {
                _logger.LogInformation($"Connecting to Azure OCR at: {_endpoint}");

                var credential = new AzureKeyCredential(_apiKey);
                var client = new DocumentAnalysisClient(new Uri(_endpoint), credential);

                // Dùng model "prebuilt-read" để đọc toàn bộ văn bản (tối ưu cho text dày đặc)
                AnalyzeDocumentOperation operation = await client.AnalyzeDocumentAsync(WaitUntil.Completed, "prebuilt-read", fileStream);
                AnalyzeResult result = operation.Value;

                var sb = new StringBuilder();

                // --- QUAN TRỌNG: LẶP QUA TẤT CẢ CÁC TRANG ---
                foreach (var page in result.Pages)
                {
                    // Lặp qua tất cả các dòng trong trang đó
                    foreach (var line in page.Lines)
                    {
                        sb.AppendLine(line.Content);
                    }
                    // Thêm dấu ngắt trang để AI hiểu ngữ cảnh tốt hơn
                    sb.AppendLine("--- END OF PAGE ---");
                }

                var finalText = sb.ToString();
                _logger.LogInformation($"Azure OCR Success! Extracted {finalText.Length} chars from {result.Pages.Count} pages.");

                return finalText;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Azure OCR Failed: {ex.Message}");
                throw;
            }
        }
    }
}
