using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace FinReport.Core.Entity;

public partial class AppUser
{
    [Key]
    public Guid Id { get; set; }

    [StringLength(50)]
    public string Username { get; set; } = null!;

    [StringLength(255)]
    public string PasswordHash { get; set; } = null!;

    [StringLength(100)]
    public string? Email { get; set; }

    [StringLength(100)]
    public string? FullName { get; set; }

    [StringLength(20)]
    public string Role { get; set; } = null!;

    public bool? IsActive { get; set; }

    [Column(TypeName = "timestamp without time zone")]
    public DateTime? CreatedAt { get; set; }

    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    [InverseProperty("ApprovedByNavigation")]
    public virtual ICollection<FinancialReport> FinancialReportApprovedByNavigations { get; set; } = new List<FinancialReport>();

    [InverseProperty("UploadedByNavigation")]
    public virtual ICollection<FinancialReport> FinancialReportUploadedByNavigations { get; set; } = new List<FinancialReport>();
}
