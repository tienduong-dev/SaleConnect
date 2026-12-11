using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Interfaces;
using SaleConnect.Core.Specifications;
using SaleConnect.Web.ViewModels;

namespace SaleConnect.Web.Services;

/// <summary>Tổng hợp số liệu cho trang Tổng quan.</summary>
public class DashboardService
{
    private readonly IRepository<Lead> _leads;
    private readonly IRepository<Customer> _customers;
    private readonly IRepository<Deal> _deals;
    private readonly IRepository<Activity> _activities;

    public DashboardService(IRepository<Lead> leads, IRepository<Customer> customers,
                            IRepository<Deal> deals, IRepository<Activity> activities)
    {
        _leads = leads;
        _customers = customers;
        _deals = deals;
        _activities = activities;
    }

    public async Task<DashboardViewModel> BuildAsync(string? ownerFilter, string currentUserId)
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var deals = await _deals.ListAsync(new DealsForStatsSpec(ownerFilter));
        var open = deals.Where(d => !d.IsClosed).ToList();
        var won = deals.Where(d => d.Stage == DealStage.Won).ToList();
        var lost = deals.Count(d => d.Stage == DealStage.Lost);

        var vm = new DashboardViewModel
        {
            IsTeamView = ownerFilter == null,
            NewLeadsThisMonth = await _leads.CountAsync(new LeadsCreatedSinceSpec(monthStart, ownerFilter)),
            TotalCustomers = await _customers.CountAsync(new CustomerFilterSpec(null, null, ownerFilter)),
            OpenDeals = open.Count,
            PipelineValue = open.Sum(d => d.Value),
            WonThisMonth = won.Where(d => d.ClosedAt >= monthStart).Sum(d => d.Value),
            // Tỉ lệ thắng = số cơ hội thành công / tổng số cơ hội đã đóng
            WinRate = won.Count + lost == 0 ? 0 : won.Count * 100.0 / (won.Count + lost),
            Stages = Enum.GetValues<DealStage>()
                .Select(s => new StageStat(s, deals.Count(d => d.Stage == s), deals.Where(d => d.Stage == s).Sum(d => d.Value)))
                .ToList(),
            ClosingSoon = open.Where(d => d.ExpectedCloseDate.HasValue)
                .OrderBy(d => d.ExpectedCloseDate).Take(5).ToList(),
            Upcoming = await _activities.ListAsync(new UpcomingActivitiesSpec(ownerFilter == null ? null : currentUserId))
        };

        // Doanh số thành công 6 tháng gần nhất
        for (var i = 5; i >= 0; i--)
        {
            var start = monthStart.AddMonths(-i);
            var end = start.AddMonths(1);
            var value = won.Where(d => d.ClosedAt >= start && d.ClosedAt < end).Sum(d => d.Value);
            vm.WonByMonth.Add(new MonthStat($"T{start.Month}/{start:yy}", value));
        }

        return vm;
    }
}
