using System.ComponentModel.DataAnnotations;
using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;

namespace SaleConnect.Web.ViewModels;

public class ActivityFormViewModel
{
    [Display(Name = "Loại")]
    public ActivityType Type { get; set; } = ActivityType.Call;

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề")]
    [StringLength(200)]
    [Display(Name = "Tiêu đề")]
    public string Subject { get; set; } = "";

    [StringLength(2000)]
    [Display(Name = "Nội dung")]
    public string? Description { get; set; }

    [Display(Name = "Hẹn lúc")]
    public DateTime? DueDate { get; set; }

    public int? CustomerId { get; set; }
    public int? LeadId { get; set; }
    public int? DealId { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ActivityListViewModel
{
    public string Filter { get; set; } = "pending";
    public List<Activity> Items { get; set; } = new();
    public int PendingCount { get; set; }
    public int OverdueCount { get; set; }
}

public class DashboardViewModel
{
    public int NewLeadsThisMonth { get; set; }
    public int TotalCustomers { get; set; }
    public int OpenDeals { get; set; }
    public decimal PipelineValue { get; set; }
    public decimal WonThisMonth { get; set; }
    public double WinRate { get; set; }
    public List<StageStat> Stages { get; set; } = new();
    public List<MonthStat> WonByMonth { get; set; } = new();
    public List<Activity> Upcoming { get; set; } = new();
    public List<Deal> ClosingSoon { get; set; } = new();
    public bool IsTeamView { get; set; }
}

public record StageStat(DealStage Stage, int Count, decimal Value);
public record MonthStat(string Label, decimal Value);
