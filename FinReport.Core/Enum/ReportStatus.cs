using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Enum
{
    public enum ReportStatus
    {
        Uploaded = 1,   // Mới upload, chưa làm gì cả
        Processing = 2, // Worker đang đọc (OCR/AI đang chạy)
        Draft = 3,      // AI đọc xong, đang chờ người dùng kiểm tra/sửa (Bản nháp)
        Approved = 4,   // Người dùng đã chốt số liệu (Bản chính thức)
        Failed = 5,     // Lỗi (File hỏng, AI không đọc được)
        Rejected = 6,    // Người dùng từ chối/Hủy bỏ báo cáo này
        PendingApproval = 7 // Đã gửi yêu cầu, đang chờ Sếp duyệt
    }
}
