using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Entity
{
    public class UserDevice
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid UserId { get; set; }
        public string PushToken { get; set; } = null!;
        public DateTime LastUsedAt { get; set; } = DateTime.Now;
        public AppUser User { get; set; } = null!;
    }
}
