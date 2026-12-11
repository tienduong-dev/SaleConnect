using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaleConnect.Web.Services;

namespace SaleConnect.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly DashboardService _dashboard;
    private readonly ICurrentUser _currentUser;

    public HomeController(DashboardService dashboard, ICurrentUser currentUser)
    {
        _dashboard = dashboard;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index()
        => View(await _dashboard.BuildAsync(_currentUser.OwnerFilter, _currentUser.Id));

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        ViewBag.RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        return View();
    }
}
