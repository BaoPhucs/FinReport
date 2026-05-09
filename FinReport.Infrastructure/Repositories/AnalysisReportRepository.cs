using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Infrastructure.Data;
using System;

namespace FinReport.Infrastructure.Repositories
{
    public class AnalysisReportRepository : BaseRepository<AnalysisReport, Guid>, IAnalysisReportRepository
    {
        public AnalysisReportRepository(FinReportContext context) : base(context) { }
    }
}