using FinReport.Core.Application;
using FinReport.Infrastructure.Data;
using FinReport.Infrastructure.ExternalServices;
using FinReport.Infrastructure.Repositories;
using FinReport.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // 1. Database Context
            services.AddDbContext<FinReportContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(FinReportContext).Assembly.FullName)));

            // 2. UnitOfWork & Generic Repository
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped(typeof(IGenericRepository<,>), typeof(BaseRepository<,>));

            // 3. Specific Repositories
            services.AddScoped<IAppUserRepository, AppUserRepository>();
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();
            services.AddScoped<ICompanyRepository, CompanyRepository>();
            services.AddScoped<IFinancialReportRepository, FinancialReportRepository>();
            services.AddScoped<IMetricDefinitionRepository, MetricDefinitionRepository>();
            services.AddScoped<IIndustryRepository, IndustryRepository>();
            services.AddScoped<IMetricGroupRepository, MetricGroupRepository>();
            services.AddScoped<IReportDetailRepository, ReportDetailRepository>();
            services.AddScoped<IAnalysisReportRepository, AnalysisReportRepository>();
            services.AddScoped<IAnalysisReportConfigRepository, AnalysisReportConfigRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();

            // 4. Infrastructure Services
            services.AddScoped<IFileStorageService, MinioStorageService>();
            services.AddSingleton<IBackgroundJobQueue, RedisBackgroundJobQueue>();
            services.AddScoped<IOcrService, AzureOcrService>();
            services.AddHttpClient<IFinancialAnalyst, GeminiFinancialAnalyst>();
            services.AddHttpClient<INotificationService, NotificationService>();

            // 5. Domain Services
            services.AddScoped<IFinancialReportService, FinancialReportService>();

            // 6. User & Auth Services (Moved from Program.cs to here for cleaner structure)
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<IChatBotService, ChatBotService>();
            services.AddScoped<IMetricService, MetricService>();
            services.AddScoped<IReportValidationService, ReportValidationService>();
            services.AddScoped<IAnalysisService, AnalysisService>();
            services.AddScoped<IIndustryService, IndustryService>();
            services.AddScoped<IMetricGroupService, MetricGroupService>();


            
            return services;
        }
    }
}
