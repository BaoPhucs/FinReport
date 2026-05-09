using FinReport.Core.Application;
using FinReport.Core.Entity;
using FinReport.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Infrastructure.Repositories
{
    public class AuditLogRepository : BaseRepository<AuditLog, Guid>, IAuditLogRepository
    {
        public AuditLogRepository(FinReportContext context) : base(context)
        {
        }

    }
}
