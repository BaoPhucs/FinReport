using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Infrastructure.Data;
using System;

namespace FinReport.Infrastructure.Repositories
{
    public class IndustryRepository : BaseRepository<Industry, Guid>, IIndustryRepository
    {
        public IndustryRepository(FinReportContext context) : base(context) { }
    }
}