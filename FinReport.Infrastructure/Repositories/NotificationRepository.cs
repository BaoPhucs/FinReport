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
    public class NotificationRepository : BaseRepository<Notification, Guid>, INotificationRepository
    {
        public NotificationRepository(FinReportContext context) : base(context) { }
    }
}
