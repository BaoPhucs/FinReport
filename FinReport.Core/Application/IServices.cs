using FinReport.Core.Common;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace FinReport.Core.Application
{
    public interface IFinancialReportService
    {
        Task<FinancialReportDTO> UploadReportAsync(UploadReportDTO uploadDto);
        Task<ReportDetailDTO> GetReportDetailAsync(Guid reportId);
        // Thay đổi dòng này:
        Task<PagedResult<FinancialReportDTO>> GetAllReportsAsync(ReportRequestParameters parameters);
        Task UpdateReportDataAsync(Guid reportId, List<MetricUpdateItem> updates, Guid userId);
        Task DeleteReportAsync(Guid reportId);
        Task SubmitForApprovalAsync(Guid reportId, Guid userId);
        Task RejectReportAsync(Guid reportId, Guid userId, string reason);
        Task ApproveReportAsync(Guid reportId, Guid userId);
        Task<DashboardSummaryDTO> GetDashboardSummaryAsync(Guid companyId);
        Task<(Stream stream, string contentType, string fileName)> GetReportFileAsync(Guid reportId);
        Task<(byte[] fileContent, string fileName)> ExportReportToExcelAsync(Guid reportId);
    }

    public interface IOcrService
    {
        // Nhận vào Stream file PDF, trả về toàn bộ text đọc được
        Task<string> ExtractTextFromPdfAsync(Stream pdfStream);
    }

    public interface IFileStorageService
    {
        Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType);
        Task<Stream> GetFileAsync(string fileName);
        Task DeleteFileAsync(string fileName);
    }

    public interface IFinancialAnalyst
    {
        Task<List<ReportDetail>> AnalyzeReportAsync(byte[] fileContent, List<MetricDefinition> metricsToFind, Guid reportId);
    }

    public interface IPasswordHasher
    {
        string HashPassword(string password);
        bool VerifyPassword(string password, string passwordHash);
    }

    public interface ITokenService
    {
        string GenerateAccessToken(IEnumerable<Claim> claims);
        string GenerateRefreshToken();
        ClaimsPrincipal GetPrincipalFromExpiredToken(string token);
    }

    public interface IAuthService
    {
        Task<AuthResponse> LoginAsync(LoginRequest request);
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task<AuthResponse> RefreshTokenAsync(string accessToken, string refreshToken);
    }

    public interface ICurrentUserService
    {
        Guid UserId { get; }
        string Username { get; }
        bool IsAuthenticated { get; }
    }

    public interface IUserService
    {
        Task<UserViewModel> GetProfileAsync(Guid userId);
        Task<PagedResult<UserViewModel>> GetAllUsersAsync(UserRequestParameters parameters);
        Task<UserViewModel> GetUserByIdAsync(Guid userId);
        Task<Guid> CreateUserAsync(CreateUserRequest request);
        Task UpdateUserAsync(Guid userId, UpdateUserRequest request, Guid currentUserId, string currentUserRole);
        Task<bool> ToggleUserStatusAsync(Guid userId); // Trả về trạng thái mới (True/False)
    }

    public interface IAuditLogService
    {
        Task LogAsync(Guid userId, string actionType, string description, Guid? reportId = null, string oldValue = null, string newValue = null);
        Task<PagedResult<AuditLogDTO>> GetAuditLogsAsync(AuditLogRequestParameters param);
    }

    public interface ICompanyService
    {
        Task<PagedResult<CompanyDTO>> GetAllCompaniesAsync(CompanyRequestParameters parameters);
        Task<CompanyDTO> GetCompanyByIdAsync(Guid id);
        Task<Guid> CreateCompanyAsync(CreateCompanyRequest request, Guid userId);
        Task UpdateCompanyAsync(Guid id, UpdateCompanyRequest request, Guid userId);
        Task DeleteCompanyAsync(Guid id, Guid userId);
    }

    public interface IChatBotService
    {
        Task<ChatResponse> AskQuestionAsync(ChatRequest request);
    }

    public interface IReportValidationService
    {
        Task ValidateReportAsync(Guid reportId);
    }

    public interface IMetricService
    {
        Task<PagedResult<MetricDTO>> GetAllMetricsAsync(MetricRequestParameters param);
        Task<List<MetricDTO>> GetAllNoPagingAsync();
        Task<MetricDTO> GetMectricByIdAsync(Guid Id);
        Task<MetricDTO> GetMetricByIdAsync(Guid id);
        Task<Guid> CreateMetricAsync(CreateMetricRequest request);
        Task UpdateMetricAsync(Guid id, UpdateMetricRequest request);
        Task DeleteMetricAsync(Guid id);
    }

    public interface IAnalysisService
    {
        Task<AnalysisReportDTO> GenerateReportAsync(GenerateAnalysisRequest request, Guid userId);
        Task<PagedResult<AnalysisReportDTO>> GetHistoryAsync(AnalysisReportRequestParameters param, Guid? userId = null);
        Task<AnalysisReportDTO> GetDetailAsync(Guid id);
    }

    public interface IIndustryService
    {
        Task<PagedResult<IndustryDTO>> GetAllAsync(IndustryRequestParameters param);
        Task<List<IndustryDTO>> GetAllNoPagingAsync(); // Dùng cho Dropdown FE
        Task<IndustryDTO> GetByIdAsync(Guid id);
        Task<Guid> CreateAsync(CreateIndustryRequest req, Guid userId);
        Task UpdateAsync(Guid id, UpdateIndustryRequest req, Guid userId);
        Task DeleteAsync(Guid id, Guid userId);
    }

    public interface IMetricGroupService
    {
        Task<PagedResult<MetricGroupDTO>> GetAllAsync(MetricGroupRequestParameters param);
        Task<List<MetricGroupDTO>> GetAllNoPagingAsync(); // Dùng cho Dropdown FE
        Task<MetricGroupDTO> GetByIdAsync(Guid id);
        Task<Guid> CreateAsync(CreateMetricGroupRequest req, Guid userId);
        Task UpdateAsync(Guid id, UpdateMetricGroupRequest req, Guid userId);
        Task DeleteAsync(Guid id, Guid userId);
    }

    public interface INotificationService
    {
        Task SaveDeviceTokenAsync(Guid userId, string token);
        Task SendToUserAsync(Guid userId, string title, string body, Guid? reportId = null);
        Task SendToRoleAsync(string roleName, string title, string body, Guid? reportId = null);

        Task<List<NotificationDTO>> GetMyNotificationsAsync(Guid userId);
        Task MarkAsReadAsync(Guid notificationId);
    }
}
