using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.ViewModel
{
    public class AuditLogDTO
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; } // Chỉ lấy UserId
        public string Username { get; set; } // Lấy thêm Username cho dễ nhìn (tùy chọn)
        public string ActionType { get; set; }
        public string Description { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
