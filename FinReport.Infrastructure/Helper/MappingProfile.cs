using AutoMapper;
using FinReport.Core.Entity;
using FinReport.Core.ViewModel;

namespace FinReport.API.Helper
{
    public class MappingProfile : Profile
    {
        public MappingProfile() 
        {
            CreateMap<FinancialReport, FinancialReportDTO>()
            .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.Company.CompanyName))
            .ForMember(dest => dest.Ticker, opt => opt.MapFrom(src => src.Company.Ticker))
            .ForMember(dest => dest.UploadedByUsername, opt => opt.MapFrom(src => src.UploadedByNavigation.Username)) // Giả sử navigation property tên là UploadedByNavigation
            .ForMember(dest => dest.RejectionReason, opt => opt.MapFrom(src => src.RejectionReason))
            .ForMember(dest => dest.UploadedBy, opt => opt.MapFrom(src => src.UploadedByNavigation.Id)); // Hoặc lấy tên hiển thị tùy ý

            // 2. Map cho chi tiết báo cáo (GetReportDetailAsync)
            // Lưu ý: MetricName sẽ xử lý riêng hoặc cần Join bảng, ở đây map cơ bản trước
            CreateMap<ReportDetail, ExtractedDataDTO>()
                .ForMember(dest => dest.MetricCode, opt => opt.MapFrom(src => src.MetricCode))
                .ForMember(dest => dest.AiValue, opt => opt.MapFrom(src => src.AiExtractedValue))
                .ForMember(dest => dest.Confidence, opt => opt.MapFrom(src => src.ConfidenceScore))
                .ForMember(dest => dest.FinalValue, opt => opt.MapFrom(src => src.FinalValue ?? src.AiExtractedValue))
                .ForMember(dest => dest.IsVerified, opt => opt.MapFrom(src => src.IsVerified))
                .ForMember(dest => dest.ValidationMessage, otp => otp.MapFrom(src => src.ValidationMessage))
                .ForMember(dest => dest.BoundingBox, opt => opt.MapFrom(src => src.BoundingBoxJson))
                .ForMember(dest => dest.PageNumber, opt => opt.MapFrom(src => src.PageNumber));

            CreateMap<AppUser, UserViewModel>();

            CreateMap<CreateUserRequest, AppUser>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore()) 
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.Now))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true));

            // Mapping mới cho Industry & MetricGroup
            CreateMap<Industry, IndustryDTO>();
            CreateMap<CreateIndustryRequest, Industry>();

            CreateMap<MetricGroup, MetricGroupDTO>();
            CreateMap<CreateMetricGroupRequest, MetricGroup>();

            // Sửa Mapping của Company (Lấy thêm tên Industry)
            CreateMap<Company, CompanyDTO>()
                .ForMember(dest => dest.IndustryName, opt => opt.MapFrom(src => src.Industry != null ? src.Industry.NameVi : null));
            CreateMap<CreateCompanyRequest, Company>();

            // Cập nhật Mapping Metric
            CreateMap<MetricDefinition, MetricDTO>()
                .ForMember(dest => dest.GroupName, opt => opt.MapFrom(src => src.Group != null ? src.Group.GroupName : null))
                .ForMember(dest => dest.IndustryCode, opt => opt.MapFrom(src => src.Industry != null ? src.Industry.Code : null));
            CreateMap<CreateMetricRequest, MetricDefinition>();

            CreateMap<AuditLog, AuditLogDTO>()
            .ForMember(dest => dest.Username, opt => opt.MapFrom(src => src.User.Username));

            CreateMap<AnalysisReport, AnalysisReportDTO>()
                .ForMember(dest => dest.ReportIdsJson, opt => opt.MapFrom(src => src.Config != null ? src.Config.ReportIdsJson : null))
                .ForMember(dest => dest.MetricCodesJson, opt => opt.MapFrom(src => src.Config != null ? src.Config.MetricCodesJson : null))
                .ForMember(dest => dest.UserPrompt, opt => opt.MapFrom(src => src.Config != null ? src.Config.UserPrompt : null));

            CreateMap<Notification, NotificationDTO>();
        }
    }
}
