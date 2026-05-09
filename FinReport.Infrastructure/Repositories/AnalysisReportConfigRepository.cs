using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Infrastructure.Data;
using System;

namespace FinReport.Infrastructure.Repositories
{
    public class AnalysisReportConfigRepository : BaseRepository<AnalysisReportConfig, Guid>, IAnalysisReportConfigRepository
    {
        public AnalysisReportConfigRepository(FinReportContext context) : base(context) { }
    }
}