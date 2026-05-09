using FinReport.Core.Entity;
using Microsoft.EntityFrameworkCore;

namespace FinReport.Infrastructure.Data;

public partial class FinReportContext : DbContext
{
    public FinReportContext(DbContextOptions<FinReportContext> options) : base(options) { }

    public virtual DbSet<AppUser> AppUsers { get; set; }
    public virtual DbSet<AuditLog> AuditLogs { get; set; }
    public virtual DbSet<Company> Companies { get; set; }
    public virtual DbSet<Industry> Industries { get; set; }
    public virtual DbSet<MetricGroup> MetricGroups { get; set; }
    public virtual DbSet<MetricDefinition> MetricDefinitions { get; set; }
    public virtual DbSet<FinancialReport> FinancialReports { get; set; }
    public virtual DbSet<ReportDetail> ReportDetails { get; set; }
    public virtual DbSet<AnalysisReport> AnalysisReports { get; set; }
    public virtual DbSet<AnalysisReportConfig> AnalysisReportConfigs { get; set; }

    // --- 2 BẢNG MỚI CHO PUSH NOTIFICATION ---
    public virtual DbSet<Notification> Notifications { get; set; }
    public virtual DbSet<UserDevice> UserDevices { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("uuid-ossp");

        // AppUser
        modelBuilder.Entity<AppUser>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("LOCALTIMESTAMP");
        });

        // AuditLog
        modelBuilder.Entity<AuditLog>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.Property(e => e.Timestamp).HasDefaultValueSql("LOCALTIMESTAMP");
        });

        // Industry
        modelBuilder.Entity<Industry>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.HasIndex(e => e.Code).IsUnique();
        });

        // Company
        modelBuilder.Entity<Company>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.HasIndex(e => e.Ticker).IsUnique();
        });

        // MetricGroup
        modelBuilder.Entity<MetricGroup>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
        });

        // MetricDefinition
        modelBuilder.Entity<MetricDefinition>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.HasIndex(e => e.MetricCode).IsUnique();
        });

        // FinancialReport
        modelBuilder.Entity<FinancialReport>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.Property(e => e.Status).HasDefaultValue("Draft");
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("LOCALTIMESTAMP");
        });

        // ReportDetail
        modelBuilder.Entity<ReportDetail>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.HasOne(d => d.MetricCodeNavigation)
                  .WithMany(p => p.ReportDetails)
                  .HasPrincipalKey(p => p.MetricCode)
                  .HasForeignKey(d => d.MetricCode);
        });

        // Analysis Reports
        modelBuilder.Entity<AnalysisReport>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("LOCALTIMESTAMP");
        });

        modelBuilder.Entity<AnalysisReportConfig>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
        });

        // --- CẤU HÌNH CHO BẢNG NOTIFICATION ---
        modelBuilder.Entity<Notification>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("LOCALTIMESTAMP");

            // Ràng buộc khóa ngoại với AppUser (Xóa User thì xóa luôn thông báo)
            entity.HasOne(d => d.User)
                  .WithMany()
                  .HasForeignKey(d => d.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // --- CẤU HÌNH CHO BẢNG USER_DEVICE ---
        modelBuilder.Entity<UserDevice>(entity => {
            entity.Property(e => e.Id).HasDefaultValueSql("uuid_generate_v4()");
            entity.Property(e => e.LastUsedAt).HasDefaultValueSql("LOCALTIMESTAMP");

            entity.HasOne(d => d.User)
                  .WithMany()
                  .HasForeignKey(d => d.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        OnModelCreatingPartial(modelBuilder);
    }
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}