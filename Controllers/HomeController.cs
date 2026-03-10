using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Models.ViewModels;

namespace IT15_HotelSafe.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Dashboard");

        return RedirectToAction("Login", "Account");
    }

    [Authorize]
    public async Task<IActionResult> Dashboard()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        var today = DateTime.Today;
        var thisMonthStart = new DateTime(today.Year, today.Month, 1);

        var model = new DashboardViewModel
        {
            CurrentUserName = User.FindFirstValue("FullName") ?? User.Identity?.Name ?? "",
            CurrentUserRole = role,

            // ── Equipment ──
            TotalEquipment = await _context.Equipment.CountAsync(e => e.Status != "Retired"),
            ActiveEquipment = await _context.Equipment.CountAsync(e => e.Status == "Active"),
            EquipmentInMaintenance = await _context.Equipment.CountAsync(e => e.Status == "Under Maintenance"),
            DamagedEquipment = await _context.Equipment.CountAsync(e => e.Status == "Damaged"),
            RetiredEquipment = await _context.Equipment.CountAsync(e => e.Status == "Retired"),

            // ── Maintenance ──
            PendingMaintenance = await _context.Maintenance.CountAsync(m => m.Status == "Scheduled"),
            OverdueMaintenance = await _context.Maintenance.CountAsync(m => m.Status == "Scheduled" && m.ScheduledDate < today),
            CompletedMaintenanceThisMonth = await _context.Maintenance.CountAsync(m => m.Status == "Completed" && m.CompletedDate >= thisMonthStart),

            // ── Inspections ──
            UpcomingInspections = await _context.SafetyEquipment.CountAsync(se => se.NextInspectionDate <= today.AddDays(7) && se.NextInspectionDate >= today),
            TotalInspectionsThisMonth = await _context.Inspections.CountAsync(i => i.InspectionDate >= thisMonthStart),
            PassedInspections = await _context.Inspections.CountAsync(i => i.Result == "Pass"),
            FailedInspections = await _context.Inspections.CountAsync(i => i.Result == "Fail"),
            ConditionalInspections = await _context.Inspections.CountAsync(i => i.Result == "Conditional"),
            OverdueInspections = await _context.SafetyEquipment.CountAsync(se => se.NextInspectionDate < today),
            ActiveSafetyEquipment = await _context.SafetyEquipment.CountAsync(se => se.Status == "Active"),
            ExpiredSafetyEquipment = await _context.SafetyEquipment.CountAsync(se => se.Status == "Expired"),

            // ── Compliance ──
            ExpiringSoonCertificates = await _context.Certificates.CountAsync(c => c.ExpiryDate <= today.AddDays(30) && c.ExpiryDate >= today),
            TotalActiveCertificates = await _context.Certificates.CountAsync(c => c.Status == "Active"),
            ExpiredCertificates = await _context.Certificates.CountAsync(c => c.ExpiryDate < today || c.Status == "Expired"),
            TotalComplianceRequirements = await _context.Compliance.CountAsync(),

            // ── Incidents ──
            OpenIncidents = await _context.Incidents.CountAsync(i => i.Status == "Open" || i.Status == "Under Investigation"),
            CriticalIncidents = await _context.Incidents.CountAsync(i => i.Severity == "Critical" && i.Status != "Closed"),
            ResolvedIncidentsThisMonth = await _context.Incidents.CountAsync(i => i.Status == "Resolved" && i.IncidentDate >= thisMonthStart),
            TotalIncidentsThisMonth = await _context.Incidents.CountAsync(i => i.IncidentDate >= thisMonthStart),

            // ── Notifications ──
            RecentNotifications = await _context.Notifications
                .Where(n => n.UserID == userId)
                .OrderByDescending(n => n.CreatedDate)
                .Take(5)
                .ToListAsync(),

            // ── Safety Officer lists ──
            RecentInspections = await _context.Inspections
                .Include(i => i.Equipment)
                .Include(i => i.Inspector)
                .OrderByDescending(i => i.InspectionDate)
                .Take(5)
                .ToListAsync(),

            DueSafetyEquipment = await _context.SafetyEquipment
                .Include(se => se.Equipment)
                .Where(se => se.NextInspectionDate <= today.AddDays(14))
                .OrderBy(se => se.NextInspectionDate)
                .Take(10)
                .ToListAsync(),

            RecentIncidents = await _context.Incidents
                .Include(i => i.Location)
                .Include(i => i.Equipment)
                .OrderByDescending(i => i.IncidentDate)
                .Take(5)
                .ToListAsync(),

            // Equipment needing replacement
            EquipmentNeedingReplacement = await _context.Equipment.CountAsync(e => !e.IsDeleted &&
                (e.Status == "Damaged" || e.Status == "Retired" || e.Condition == "Poor")),
            RecentDamagedEquipment = await _context.Equipment
                .Where(e => !e.IsDeleted && e.Status == "Damaged")
                .OrderByDescending(e => e.EquipmentID)
                .Take(5)
                .ToListAsync()
        };

        // ── Activity Feed (#6) ──
        var activityFeed = new List<ActivityFeedItem>();

        // Recent maintenance
        var recentMaint = await _context.Maintenance
            .Include(m => m.Equipment)
            .OrderByDescending(m => m.ScheduledDate)
            .Take(5)
            .ToListAsync();
        foreach (var m in recentMaint)
        {
            var action = m.Status == "Completed" ? "completed" : m.Status == "In Progress" ? "started" : "scheduled";
            activityFeed.Add(new ActivityFeedItem
            {
                Icon = "bi-wrench",
                Color = m.Status == "Completed" ? "success" : m.Status == "In Progress" ? "primary" : "info",
                Text = $"Maintenance {action}: {m.Equipment?.EquipmentName ?? "Equipment"} — {m.MaintenanceType}",
                Timestamp = m.CompletedDate ?? m.ScheduledDate,
                Url = $"/Maintenance/Details/{m.MaintenanceID}"
            });
        }

        // Recent incidents
        var recentInc = await _context.Incidents
            .Include(i => i.Reporter)
            .OrderByDescending(i => i.IncidentDate)
            .Take(5)
            .ToListAsync();
        foreach (var inc in recentInc)
        {
            activityFeed.Add(new ActivityFeedItem
            {
                Icon = "bi-exclamation-triangle",
                Color = inc.Severity == "Critical" ? "danger" : inc.Severity == "Major" ? "warning" : "info",
                Text = $"{inc.Severity} incident reported by {inc.Reporter?.FullName ?? "Staff"}: {inc.Description[..Math.Min(60, inc.Description.Length)]}",
                Timestamp = inc.IncidentDate,
                Url = $"/Incident/Details/{inc.IncidentID}"
            });
        }

        // Recent inspections
        var recentInsp = await _context.Inspections
            .Include(i => i.Equipment).Include(i => i.Inspector)
            .OrderByDescending(i => i.InspectionDate)
            .Take(5)
            .ToListAsync();
        foreach (var insp in recentInsp)
        {
            activityFeed.Add(new ActivityFeedItem
            {
                Icon = "bi-clipboard-check",
                Color = insp.Result == "Pass" ? "success" : insp.Result == "Fail" ? "danger" : "warning",
                Text = $"Inspection {insp.Result}: {insp.Equipment?.EquipmentName ?? "Equipment"} by {insp.Inspector?.FullName ?? "Inspector"}",
                Timestamp = insp.InspectionDate,
                Url = $"/Inspection/Details/{insp.InspectionID}"
            });
        }

        model.ActivityFeed = activityFeed.OrderByDescending(a => a.Timestamp).Take(10).ToList();

        // ── Admin analytics data ──
        if (role == "Super Admin" || role == "Admin")
        {
            model.TotalUsers = await _context.Users_HotelSafe.CountAsync(u => u.IsActive);
            model.TotalLocations = await _context.Locations.CountAsync();
            model.TotalAudits = await _context.Audits.CountAsync();
            model.ScheduledAudits = await _context.Audits.CountAsync(a => a.Status == "Scheduled");

            // Monthly trends (last 6 months)
            for (int i = 5; i >= 0; i--)
            {
                var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-i);
                var monthEnd = monthStart.AddMonths(1);
                model.MonthLabels.Add(monthStart.ToString("MMM yyyy"));
                model.MonthlyMaintenanceCounts.Add(await _context.Maintenance.CountAsync(m => m.ScheduledDate >= monthStart && m.ScheduledDate < monthEnd));
                model.MonthlyIncidentCounts.Add(await _context.Incidents.CountAsync(inc => inc.IncidentDate >= monthStart && inc.IncidentDate < monthEnd));
                model.MonthlyInspectionCounts.Add(await _context.Inspections.CountAsync(ins => ins.InspectionDate >= monthStart && ins.InspectionDate < monthEnd));
            }

            // Equipment by category
            var eqByCategory = await _context.Equipment
                .Where(e => e.Status != "Retired")
                .GroupBy(e => e.Category)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToListAsync();
            model.EquipmentCategories = eqByCategory.Select(x => x.Category).ToList();
            model.EquipmentCategoryCounts = eqByCategory.Select(x => x.Count).ToList();

            // Incidents by severity
            var incBySeverity = await _context.Incidents
                .GroupBy(i => i.Severity)
                .Select(g => new { Severity = g.Key, Count = g.Count() })
                .ToListAsync();
            model.IncidentSeverityLabels = incBySeverity.Select(x => x.Severity).ToList();
            model.IncidentSeverityCounts = incBySeverity.Select(x => x.Count).ToList();
        }

        // Route to role-specific dashboard view
        if (role == "Super Admin" || role == "Admin")
            return View("AdminDashboard", model);

        if (role == "Safety Officer" || role == "Operations Manager" || role == "General Manager")
            return View("SafetyDashboard", model);

        // Default staff dashboard
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // #11 Overdue Alerts API for global banner
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetOverdueAlerts()
    {
        var overdueMaintenance = await _context.Maintenance
            .CountAsync(m => m.Status == "Scheduled" && m.ScheduledDate < DateTime.Today);
        var overdueInspections = await _context.Inspections
            .Include(i => i.Equipment).ThenInclude(e => e.SafetyEquipment)
            .CountAsync(i => i.Equipment != null && i.Equipment.SafetyEquipment != null
                && i.Equipment.SafetyEquipment.NextInspectionDate < DateTime.Today);
        var openCritical = await _context.Incidents
            .CountAsync(i => (i.Severity == "Critical" || i.Severity == "Major") && i.Status != "Closed" && i.Status != "Resolved");

        return Json(new { overdueMaintenance, overdueInspections, openCritical });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
