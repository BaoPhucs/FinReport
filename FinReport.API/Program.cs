using AutoMapper;
using FinReport.API.Helper;
using FinReport.API.Services;
using FinReport.Core.Application;
using FinReport.Infrastructure; // Contains AddInfrastructure
using FinReport.Infrastructure.Hubs;
using FinReport.Infrastructure.Services; // Contains CurrentUserService
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace FinReport.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

            var builder = WebApplication.CreateBuilder(args);

            // 1. Add Controllers
            builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                // Dòng này giúp bỏ qua các object bị lặp vòng tròn
                options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;

                // (Tuỳ chọn) Định dạng ngày tháng, viết thường tên biến...
                // options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            });

            // 2. Swagger Configuration (With Authorize Lock)
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(option =>
            {
                option.SwaggerDoc("v1", new OpenApiInfo { Title = "FinReport API", Version = "v1" });

                // Configure Authorize Button
                option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    In = ParameterLocation.Header,
                    Description = "Please input token. For Example: Bearer {token}",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "Bearer"
                });

                option.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[]{}
                    }
                });
            });

            // 3. Register Infrastructure (DB, Repos, Domain Services)
            builder.Services.AddInfrastructure(builder.Configuration);

            // 4. Register AutoMapper
            // This scans the current assembly (FinReport.API) for any class inheriting from Profile
            // So your 'FinReport.API.Helper.MappingProfile' will be found automatically.
            builder.Services.AddAutoMapper(cfg => { }, typeof(MappingProfile).Assembly);

            // 5. Register CurrentUser Service (Must be in API layer due to HttpContext)
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

            // 6. JWT Authentication Configuration
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
                    };
                });

            builder.Services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = builder.Configuration.GetConnectionString("Redis");
                options.InstanceName = "FinReport_";
            });

            var redisConnection = builder.Configuration.GetConnectionString("Redis"); // "localhost:6379"

            builder.Services.AddSignalR()
                .AddStackExchangeRedis(redisConnection, options => {
                    options.Configuration.ChannelPrefix = "FinReport_SignalR"; // Prefix để không lẫn với cache
                });

            // Đăng ký Rate Limiter
            builder.Services.AddRateLimiter(options =>
            {
                // Trả về mã lỗi 429 khi bị chặn
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Định nghĩa Policy tên là "UploadPolicy"
                options.AddPolicy("UploadPolicy", context =>
                {
                    // Lấy UserId từ Token (User đã đăng nhập)
                    // Nếu User chưa đăng nhập (Anonymous) thì lấy IP Address làm key chặn
                    var username = context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: username, // Chặn theo từng User riêng biệt
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,              // Cho phép 5 request
                            Window = TimeSpan.FromMinutes(1), // Trong vòng 1 phút
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit = 0                // Không cho xếp hàng, quá là chặn luôn
                        });
                });
            });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.WithOrigins("http://localhost:3000", "http://localhost:4200") 
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials(); 
                });
            });

            var firebaseKeyPath = Path.Combine(Directory.GetCurrentDirectory(), "firebase-adminsdk.json");
            if (File.Exists(firebaseKeyPath) && FirebaseApp.DefaultInstance == null)
            {
                FirebaseApp.Create(new AppOptions()
                {
                    Credential = GoogleCredential.FromFile(firebaseKeyPath)
                });
            }

            var app = builder.Build();

            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "FinReport API V1");
                c.RoutePrefix = "swagger"; // Đảm bảo đường dẫn đúng
            });

            app.UseHttpsRedirection();

            app.UseCors("AllowAll");

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseRateLimiter();
            app.MapControllers();
            app.MapHub<NotificationHub>("/hubs/notifications");

            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<FinReport.Infrastructure.Data.FinReportContext>();
                    // Lệnh này tương đương với 'dotnet ef database update'
                    context.Database.Migrate();

                    // (Tùy chọn) Nếu bạn có hàm Seed data thì gọi ở đây luôn
                    // await FinReportContextSeed.SeedAsync(context); 
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An error occurred while migrating the database.");
                }
            }

            app.Run();
        }
    }
}