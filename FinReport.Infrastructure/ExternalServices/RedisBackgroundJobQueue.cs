using FinReport.Core.Application;
using FinReport.Core.ViewModel;
using Microsoft.Extensions.Configuration;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.ExternalServices
{
    public class RedisBackgroundJobQueue : IBackgroundJobQueue
    {
        private readonly IConnectionMultiplexer _redis;
        private readonly string _queueName = "report_analysis_queue";

        public RedisBackgroundJobQueue(IConfiguration configuration)
        {
            // Kết nối Redis (Lấy từ appsettings)
            var redisConnectionString = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            _redis = ConnectionMultiplexer.Connect(redisConnectionString);
        }

        public async Task EnqueueAsync(ReportAnalysisJob job)
        {
            var db = _redis.GetDatabase();
            var json = JsonSerializer.Serialize(job);

            // Đẩy vào bên trái hàng đợi (Push Left)
            await db.ListLeftPushAsync(_queueName, json);
        }

        public async Task<ReportAnalysisJob?> DequeueAsync()
        {
            var db = _redis.GetDatabase();

            // Lấy từ bên phải hàng đợi (Pop Right) -> Cơ chế FIFO (Vào trước ra trước)
            var json = await db.ListRightPopAsync(_queueName);

            if (json.IsNullOrEmpty) return null;

            return JsonSerializer.Deserialize<ReportAnalysisJob>(json.ToString());
        }
    }
}
