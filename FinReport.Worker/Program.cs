using FinReport.API.Helper;
using FinReport.Core.Application;
using FinReport.Infrastructure;
using FinReport.Worker;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((hostContext, services) =>
    {
        // 1. Tái sử dụng toàn bộ cấu hình của Infrastructure
        services.AddInfrastructure(hostContext.Configuration);

        // 2. AutoMapper
        services.AddAutoMapper(cfg => { }, typeof(MappingProfile).Assembly);

        // 3. Lấy chuỗi kết nối Redis (Chuẩn: Lấy từ ConnectionStrings)
        var redisConn = hostContext.Configuration.GetConnectionString("Redis");

        if (string.IsNullOrEmpty(redisConn))
        {
            throw new InvalidOperationException("Redis Connection String is missing! Please check 'ConnectionStrings:Redis' in appsettings or docker-compose.");
        }

        Console.WriteLine($"Worker is connecting to Redis at: {redisConn}"); // Log ra để dễ debug

        // 4. Redis Cache
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConn;
            options.InstanceName = "FinReport_";
        });

        // 5. SignalR Backplane
        services.AddSignalR()
                .AddStackExchangeRedis(redisConn, options => {
                    options.Configuration.ChannelPrefix = "FinReport_SignalR";
                });

        // 6. Đăng ký Worker
        services.AddHostedService<ReportProcessorWorker>();

        // [SỬA ĐỔI] Dùng Singleton cho System User (Vì worker chỉ có 1 user hệ thống duy nhất, không thay đổi)
        services.AddSingleton<ICurrentUserService, WorkerCurrentUserService>();

        var firebaseKeyPath = Path.Combine(Directory.GetCurrentDirectory(), "firebase-adminsdk.json");
        if (File.Exists(firebaseKeyPath) && FirebaseApp.DefaultInstance == null)
        {
            FirebaseApp.Create(new AppOptions()
            {
                Credential = GoogleCredential.FromFile(firebaseKeyPath)
            });
        }
    })
    .Build();

await host.RunAsync();

// Class này giữ nguyên, không cần sửa
public class WorkerCurrentUserService : ICurrentUserService
{
    public Guid UserId => Guid.Parse("a0eebc04-9c0b-4ef8-bb6d-6bb9bd380a11"); 
    public string Username => "SystemWorker";
    public bool IsAuthenticated => true;
}