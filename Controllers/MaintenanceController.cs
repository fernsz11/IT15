using System.Security.Claims;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    [Authorize]
    public class MaintenanceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;

        public MaintenanceController(ApplicationDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index(string? status = null, string? type = null, int? assignedTo = null, int page = 1)
        {
            var query = _context.Maintenance
                .Include(m => m.Equipment)
                .Include(m => m.AssignedUser)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(m => m.Status == status);
            if (!string.IsNullOrWhiteSpace(type))
                query = query.Where(m => m.MaintenanceType == type);
            if (assignedTo.HasValue)
                query = query.Where(m => m.AssignedTo == assignedTo);

            int pageSize = 15;
            int totalItems = await query.CountAsync();
            var maintenance = await query.OrderByDescending(m => m.ScheduledDate)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.TotalItems = totalItems;
            ViewBag.FilterStatus = status;
            ViewBag.FilterType = type;
            ViewBag.FilterAssignedTo = assignedTo;

            ViewBag.Technicians = new SelectList(
                await _context.Users_HotelSafe.Where(u => u.IsActive).ToListAsync(), "UserID", "FullName");

            return View(maintenance);
        }

        public async Task<IActionResult> Details(int id)
        {
            var maintenance = await _context.Maintenance
                .Include(m => m.Equipment).ThenInclude(e => e!.Location)
                .Include(m => m.AssignedUser)
                .FirstOrDefaultAsync(m => m.MaintenanceID == id);

            if (maintenance == null) return NotFound();

            ViewBag.Comments = await _context.Comments
                .Include(c => c.Author)
                .Where(c => c.EntityType == "Maintenance" && c.EntityID == id)
                .OrderByDescending(c => c.CreatedDate)
                .ToListAsync();

            return View(maintenance);
        }

        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Create(int? equipmentId = null, string? returnUrl = null)
        {
            ViewBag.Equipment = new SelectList(
                await _context.Equipment.Where(e => e.Status == "Active" || e.Status == "Maintenance").ToListAsync(),
                "EquipmentID", "EquipmentName", equipmentId);
            ViewBag.Technicians = new SelectList(
                await _context.Users_HotelSafe.Where(u => u.IsActive).ToListAsync(), "UserID", "FullName");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Create(Maintenance maintenance, string? returnUrl = null)
        {
            if (ModelState.IsValid)
            {
                _context.Maintenance.Add(maintenance);
                await _context.SaveChangesAsync();

                var creatorName = User.FindFirstValue("FullName") ?? "A manager";
                var equipName = (await _context.Equipment.FindAsync(maintenance.EquipmentID))?.EquipmentName ?? "Equipment";

                // Notify assigned technician
                if (maintenance.AssignedTo.HasValue)
                {
                    await _notificationService.CreateNotification(
                        maintenance.AssignedTo.Value,
                        $"🔧 New {maintenance.MaintenanceType} task assigned to you by {creatorName}: {equipName} - {maintenance.Description}",
                        "Maintenance", maintenance.MaintenanceID);
                }

                // Notify Maintenance Supervisor for all new tasks
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                await _notificationService.NotifyByRoles(
                    new[] { "Maintenance Supervisor" },
                    $"📝 New {maintenance.MaintenanceType} maintenance scheduled by {creatorName} for {equipName} on {maintenance.ScheduledDate:MMM dd, yyyy}.",
                    "Maintenance", maintenance.MaintenanceID, excludeUserId: userId);

                // Notify Operations Manager for preventive maintenance
                if (maintenance.MaintenanceType == "Preventive")
                {
                    await _notificationService.NotifyByRoles(
                        new[] { "Operations Manager" },
                        $"🛠️ Preventive maintenance scheduled for {equipName} on {maintenance.ScheduledDate:MMM dd, yyyy}.",
                        "Maintenance", maintenance.MaintenanceID, excludeUserId: userId);
                }

                TempData["Success"] = "Maintenance scheduled successfully.";

                // Redirect back to equipment details if came from there (#2 linked workflow)
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Details", "Equipment", new { id = maintenance.EquipmentID });
            }

            ViewBag.Equipment = new SelectList(
                await _context.Equipment.Where(e => e.Status == "Active" || e.Status == "Maintenance").ToListAsync(),
                "EquipmentID", "EquipmentName");
            ViewBag.Technicians = new SelectList(
                await _context.Users_HotelSafe.Where(u => u.IsActive).ToListAsync(), "UserID", "FullName");
            return View(maintenance);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus)
        {
            var maintenance = await _context.Maintenance.Include(m => m.Equipment).FirstOrDefaultAsync(m => m.MaintenanceID == id);
            if (maintenance == null) return NotFound();

            maintenance.Status = newStatus;

            if (newStatus == "Completed")
            {
                maintenance.CompletedDate = DateTime.Today;
                if (maintenance.Equipment != null)
                    maintenance.Equipment.Status = "Active";
            }
            else if (newStatus == "In Progress" && maintenance.Equipment != null)
            {
                maintenance.Equipment.Status = "Maintenance";
            }

            await _context.SaveChangesAsync();

            var updaterName = User.FindFirstValue("FullName") ?? "A technician";
            var eqName = maintenance.Equipment?.EquipmentName ?? "Equipment";

            if (newStatus == "In Progress")
            {
                // Notify Maintenance Supervisor that work started
                await _notificationService.NotifyByRoles(
                    new[] { "Maintenance Supervisor", "Operations Manager" },
                    $"🔧 Maintenance #{id} for {eqName} is now in progress by {updaterName}.",
                    "Maintenance", id);
            }
            else if (newStatus == "Completed")
            {
                // Notify Maintenance Supervisor, Ops Manager, Admin
                await _notificationService.NotifyByRoles(
                    new[] { "Maintenance Supervisor", "Operations Manager", "Admin" },
                    $"✅ Maintenance #{id} for {eqName} has been completed by {updaterName}.",
                    "Maintenance", id);

                // Notify Housekeeping Manager if equipment is back active
                await _notificationService.NotifyByRoles(
                    new[] { "Housekeeping Manager" },
                    $"✅ {eqName} maintenance completed and is now active again.",
                    "Maintenance", id);
            }
            else if (newStatus == "Cancelled")
            {
                // Notify assigned user and supervisors
                if (maintenance.AssignedTo.HasValue)
                {
                    await _notificationService.CreateNotification(
                        maintenance.AssignedTo.Value,
                        $"❌ Maintenance #{id} for {eqName} has been cancelled.",
                        "Maintenance", id);
                }
                await _notificationService.NotifyByRoles(
                    new[] { "Maintenance Supervisor" },
                    $"❌ Maintenance #{id} for {eqName} cancelled by {updaterName}.",
                    "Maintenance", id);
            }

            TempData["Success"] = $"Maintenance status updated to {newStatus}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public async Task<IActionResult> Calendar()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetCalendarEvents()
        {
            var events = await _context.Maintenance
                .Include(m => m.Equipment)
                .Select(m => new
                {
                    id = m.MaintenanceID,
                    title = m.Equipment != null ? m.Equipment.EquipmentName + " - " + m.MaintenanceType : m.MaintenanceType,
                    start = m.ScheduledDate.ToString("yyyy-MM-dd"),
                    end = m.CompletedDate.HasValue ? m.CompletedDate.Value.ToString("yyyy-MM-dd") : null,
                    color = m.Status == "Completed" ? "#198754" :
                            m.Status == "In Progress" ? "#0d6efd" :
                            m.ScheduledDate < DateTime.Today ? "#dc3545" : "#ffc107",
                    url = Url.Action("Details", new { id = m.MaintenanceID })
                }).ToListAsync();

            return Json(events);
        }

        // #5 Bulk Actions
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> BulkUpdateStatus(int[] ids, string newStatus)
        {
            if (ids == null || ids.Length == 0)
            {
                TempData["Error"] = "No items selected.";
                return RedirectToAction(nameof(Index));
            }

            var items = await _context.Maintenance.Include(m => m.Equipment)
                .Where(m => ids.Contains(m.MaintenanceID)).ToListAsync();

            foreach (var m in items)
            {
                m.Status = newStatus;
                if (newStatus == "Completed")
                {
                    m.CompletedDate = DateTime.Today;
                    if (m.Equipment != null) m.Equipment.Status = "Active";
                }
                else if (newStatus == "In Progress" && m.Equipment != null)
                {
                    m.Equipment.Status = "Maintenance";
                }
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{items.Count} maintenance record(s) updated to {newStatus}.";
            return RedirectToAction(nameof(Index));
        }

        // #6 Quick Inline Status Update (AJAX)
        [HttpPost]
        public async Task<IActionResult> QuickUpdateStatus([FromBody] QuickStatusModel model)
        {
            var maintenance = await _context.Maintenance.Include(m => m.Equipment)
                .FirstOrDefaultAsync(m => m.MaintenanceID == model.Id);
            if (maintenance == null) return NotFound();

            maintenance.Status = model.Status;
            if (model.Status == "Completed")
            {
                maintenance.CompletedDate = DateTime.Today;
                if (maintenance.Equipment != null) maintenance.Equipment.Status = "Active";
            }
            else if (model.Status == "In Progress" && maintenance.Equipment != null)
            {
                maintenance.Equipment.Status = "Maintenance";
            }
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Status updated to {model.Status}." });
        }

        // #9 Export CSV
        public async Task<IActionResult> ExportCsv(string? status = null, string? type = null)
        {
            var query = _context.Maintenance.Include(m => m.Equipment).Include(m => m.AssignedUser).AsQueryable();
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(m => m.Status == status);
            if (!string.IsNullOrWhiteSpace(type)) query = query.Where(m => m.MaintenanceType == type);

            var items = await query.OrderByDescending(m => m.ScheduledDate).ToListAsync();
            var csv = "Maintenance ID,Equipment,Type,Description,Scheduled Date,Completed Date,Status,Assigned To\n";
            foreach (var m in items)
            {
                csv += $"{m.MaintenanceID},\"{m.Equipment?.EquipmentName}\",{m.MaintenanceType},\"{m.Description.Replace("\"", "\"\"")}\",{m.ScheduledDate:yyyy-MM-dd},{m.CompletedDate?.ToString("yyyy-MM-dd")},{m.Status},\"{m.AssignedUser?.FullName}\"\n";
            }
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"maintenance_{DateTime.Now:yyyyMMdd}.csv");
        }

        // #12 Comments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int entityId, string text)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            _context.Comments.Add(new IT15_HotelSafe.Models.Comment
            {
                EntityType = "Maintenance",
                EntityID = entityId,
                Text = text,
                AuthorID = userId,
                CreatedDate = DateTime.Now
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Comment added.";
            return RedirectToAction(nameof(Details), new { id = entityId });
        }

        // #14 Auto-Escalation check
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> RunEscalation()
        {
            var overdue = await _context.Maintenance
                .Include(m => m.Equipment)
                .Where(m => m.Status == "Scheduled" && m.ScheduledDate < DateTime.Today.AddDays(-3))
                .ToListAsync();

            int escalated = 0;
            foreach (var m in overdue)
            {
                var eqName = m.Equipment?.EquipmentName ?? "Equipment";
                int daysOverdue = (DateTime.Today - m.ScheduledDate).Days;

                if (daysOverdue > 7)
                {
                    // Escalate to Admin
                    await _notificationService.NotifyByRoles(
                        new[] { "Admin", "Super Admin" },
                        $"🚨 ESCALATION: Maintenance #{m.MaintenanceID} for {eqName} is {daysOverdue} days overdue! Immediate attention required.",
                        "Maintenance", m.MaintenanceID);
                }
                else
                {
                    // Escalate to Ops Manager
                    await _notificationService.NotifyByRoles(
                        new[] { "Operations Manager", "Maintenance Supervisor" },
                        $"⚠️ Overdue: Maintenance #{m.MaintenanceID} for {eqName} is {daysOverdue} days past scheduled date.",
                        "Maintenance", m.MaintenanceID);
                }
                escalated++;
            }

            TempData["Success"] = escalated > 0 ? $"{escalated} overdue task(s) escalated." : "No overdue tasks to escalate.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Delete(int id)
        {
            var maintenance = await _context.Maintenance
                .Include(m => m.Equipment)
                .Include(m => m.AssignedUser)
                .FirstOrDefaultAsync(m => m.MaintenanceID == id);
            if (maintenance == null) return NotFound();
            return View(maintenance);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var maintenance = await _context.Maintenance.FindAsync(id);
            if (maintenance == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            maintenance.IsDeleted = true;
            maintenance.DeletedDate = DateTime.Now;
            maintenance.DeletedBy = userId;
            _context.Update(maintenance);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Maintenance record archived successfully.";
            return RedirectToAction(nameof(Index));
        }
    }

    public class QuickStatusModel
    {
        public int Id { get; set; }
        public string Status { get; set; } = "";
    }
}
