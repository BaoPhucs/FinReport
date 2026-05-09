using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Infrastructure.Data;
using System;

namespace FinReport.Infrastructure.Repositories
{
    public class ReportDetailRepository : BaseRepository<ReportDetail, Guid>, IReportDetailRepository
    {
        public ReportDetailRepository(FinReportContext context) : base(context) { }
    }
}