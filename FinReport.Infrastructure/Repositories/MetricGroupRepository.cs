using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Infrastructure.Data;
using System;

namespace FinReport.Infrastructure.Repositories
{
    public class MetricGroupRepository : BaseRepository<MetricGroup, Guid>, IMetricGroupRepository
    {
        public MetricGroupRepository(FinReportContext context) : base(context) { }
    }
}