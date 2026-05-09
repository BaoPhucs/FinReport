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
    public class AppUserRepository : BaseRepository<AppUser, Guid>, IAppUserRepository
    {
        public AppUserRepository(FinReportContext context) : base(context)
        {
        }

    }
}
