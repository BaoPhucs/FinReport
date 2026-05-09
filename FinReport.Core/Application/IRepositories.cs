using FinReport.Core.Entity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Application
{
    public interface IAppUserRepository : IGenericRepository<AppUser, Guid> { }
    public interface IAuditLogRepository : IGenericRepository<AuditLog, Guid> { }
    public interface ICompanyRepository : IGenericRepository<Company, Guid> { }
    public interface IFinancialReportRepository : IGenericRepository<FinancialReport, Guid> { }
    public interface IMetricDefinitionRepository : IGenericRepository<MetricDefinition, Guid> { }
    public interface IIndustryRepository : IGenericRepository<Industry, Guid> { }
    public interface IMetricGroupRepository : IGenericRepository<MetricGroup, Guid> { }
    public interface IReportDetailRepository : IGenericRepository<ReportDetail, Guid> { }
    public interface IAnalysisReportRepository : IGenericRepository<AnalysisReport, Guid> { }
    public interface IAnalysisReportConfigRepository : IGenericRepository<AnalysisReportConfig, Guid> { }
    public interface INotificationRepository : IGenericRepository<Notification, Guid> { }
    public interface IUserDeviceRepository : IGenericRepository<UserDevice, Guid> { }
}
