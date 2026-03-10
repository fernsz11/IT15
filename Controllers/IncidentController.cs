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
    public class IncidentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;

        public IncidentController(ApplicationDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index(string? severity = null, string? status = null, int? locationId = null, int page = 1)
        {
            var query = _context.Incidents
                .Include(i => i.Location)
                .Include(i => i.Equipment)
                .Include(i => i.Reporter)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(severity))
                query = query.Where(i => i.Severity == severity);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(i => i.Status == status);
            if (locationId.HasValue)
                query = query.Where(i => i.LocationID == locationId);

            int pageSize = 15;
            int totalItems = await query.CountAsync();
            var incidents = await query.OrderByDescending(i => i.IncidentDate)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.TotalItems = totalItems;
            ViewBag.FilterSeverity = severity;
            ViewBag.FilterStatus = status;
            ViewBag.FilterLocationId = locationId;

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            return View(incidents);
        }

        public async Task<IActionResult> Details(int id)
        {
            var incident = await _context.Incidents
                .Include(i => i.Location)
                .Include(i => i.Equipment)
                .Include(i => i.Reporter)
                .FirstOrDefaultAsync(i => i.IncidentID == id);

            if (incident == null) return NotFound();

            ViewBag.Comments = await _context.Comments
                .Include(c => c.Author)
                .Where(c => c.EntityType == "Incident" && c.EntityID == id)
                .OrderByDescending(c => c.CreatedDate)
                .ToListAsync();

            return View(incident);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            ViewBag.Equipment = new SelectList(await _context.Equipment.Where(e => e.Status != "Retired").ToListAsync(), "EquipmentID", "EquipmentName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Incident incident)
        {
            if (ModelState.IsValid)
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                incident.ReportedBy = userId;
                incident.IncidentDate = DateTime.Now;
                incident.Status = "Open";

                _context.Incidents.Add(incident);

                // Mark equipment as damaged if involved
                if (incident.EquipmentID.HasValue)
                {
                    var equipment = await _context.Equipment.FindAsync(incident.EquipmentID);
                    if (equipment != null)
                        equipment.Status = "Damaged";
                }

                await _context.SaveChangesAsync();

                var reporterName = User.FindFirstValue("FullName") ?? "A staff member";
                var desc = incident.Description[..Math.Min(80, incident.Description.Length)];

                // Notify based on severity
                if (incident.Severity == "Critical")
                {
                    // Critical → Super Admin, Admin, Ops Manager, Safety Officer, General Manager
                    await _notificationService.NotifyByRoles(
                        new[] { "Super Admin", "Admin", "Operations Manager", "Safety Officer", "General Manager" },
                        $"🚨 CRITICAL Incident reported by {reporterName}: {desc}",
                        "Incident", incident.IncidentID, excludeUserId: userId);
                }
                else if (incident.Severity == "Major")
                {
                    // Major → Admin, Ops Manager, Safety Officer
                    await _notificationService.NotifyByRoles(
                        new[] { "Admin", "Operations Manager", "Safety Officer" },
                        $"⚠️ Major Incident reported by {reporterName}: {desc}",
                        "Incident", incident.IncidentID, excludeUserId: userId);
                }
                else if (incident.Severity == "Moderate")
                {
                    // Moderate → Safety Officer, Ops Manager
                    await _notificationService.NotifyByRoles(
                        new[] { "Safety Officer", "Operations Manager" },
                        $"📋 Moderate Incident reported by {reporterName}: {desc}",
                        "Incident", incident.IncidentID, excludeUserId: userId);
                }
                else
                {
                    // Minor → Safety Officer
                    await _notificationService.NotifyByRoles(
                        new[] { "Safety Officer" },
                        $"📝 Minor Incident reported by {reporterName}: {desc}",
                        "Incident", incident.IncidentID, excludeUserId: userId);
                }

                TempData["Success"] = "Incident reported successfully.";
                return RedirectToAction(nameof(Details), new { id = incident.IncidentID });
            }

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            ViewBag.Equipment = new SelectList(await _context.Equipment.Where(e => e.Status != "Retired").ToListAsync(), "EquipmentID", "EquipmentName");
            return View(incident);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus)
        {
            var incident = await _context.Incidents.Include(i => i.Equipment).FirstOrDefaultAsync(i => i.IncidentID == id);
            if (incident == null) return NotFound();

            var oldStatus = incident.Status;
            incident.Status = newStatus;

            if (newStatus == "Closed" && incident.Equipment != null)
                incident.Equipment.Status = "Active";

            await _context.SaveChangesAsync();

            var updaterName = User.FindFirstValue("FullName") ?? "A user";

            if (newStatus == "Investigating")
            {
                // Notify Safety Officer & Ops Manager that investigation started
                await _notificationService.NotifyByRoles(
                    new[] { "Safety Officer", "Operations Manager", "Admin" },
                    $"🔍 Incident #{id} is now under investigation by {updaterName}.",
                    "Incident", id);
            }
            else if (newStatus == "Resolved")
            {
                // Notify reporter + supervisors
                await _notificationService.CreateNotification(
                    incident.ReportedBy,
                    $"✅ Your reported incident #{id} has been resolved by {updaterName}.",
                    "Incident", id);
                await _notificationService.NotifyByRoles(
                    new[] { "Safety Officer", "Operations Manager", "Admin" },
                    $"✅ Incident #{id} has been resolved by {updaterName}.",
                    "Incident", id);
            }
            else if (newStatus == "Closed")
            {
                // Notify all management
                await _notificationService.NotifyByRoles(
                    new[] { "Super Admin", "Admin", "Operations Manager", "Safety Officer", "General Manager" },
                    $"📁 Incident #{id} has been closed by {updaterName}.",
                    "Incident", id);
            }

            TempData["Success"] = $"Incident status updated to {newStatus}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Safety Officer")]
        public async Task<IActionResult> Delete(int id)
        {
            var incident = await _context.Incidents
                .Include(i => i.Location)
                .Include(i => i.Equipment)
                .Include(i => i.Reporter)
                .FirstOrDefaultAsync(i => i.IncidentID == id);
            if (incident == null) return NotFound();
            return View(incident);
        }

        // #5 Bulk Actions
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Safety Officer")]
        public async Task<IActionResult> BulkUpdateStatus(int[] ids, string newStatus)
        {
            if (ids == null || ids.Length == 0)
            {
                TempData["Error"] = "No items selected.";
                return RedirectToAction(nameof(Index));
            }

            var items = await _context.Incidents.Include(i => i.Equipment)
                .Where(i => ids.Contains(i.IncidentID)).ToListAsync();

            foreach (var inc in items)
            {
                inc.Status = newStatus;
                if (newStatus == "Closed" && inc.Equipment != null)
                    inc.Equipment.Status = "Active";
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{items.Count} incident(s) updated to {newStatus}.";
            return RedirectToAction(nameof(Index));
        }

        // #6 Quick Inline Status Update (AJAX)
        [HttpPost]
        public async Task<IActionResult> QuickUpdateStatus([FromBody] QuickStatusModel model)
        {
            var incident = await _context.Incidents.Include(i => i.Equipment)
                .FirstOrDefaultAsync(i => i.IncidentID == model.Id);
            if (incident == null) return NotFound();

            incident.Status = model.Status;
            if (model.Status == "Closed" && incident.Equipment != null)
                incident.Equipment.Status = "Active";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"Status updated to {model.Status}." });
        }

        // #9 Export CSV
        public async Task<IActionResult> ExportCsv(string? severity = null, string? status = null)
        {
            var query = _context.Incidents.Include(i => i.Location).Include(i => i.Equipment).Include(i => i.Reporter).AsQueryable();
            if (!string.IsNullOrWhiteSpace(severity)) query = query.Where(i => i.Severity == severity);
            if (!string.IsNullOrWhiteSpace(status)) query = query.Where(i => i.Status == status);

            var items = await query.OrderByDescending(i => i.IncidentDate).ToListAsync();
            var csv = "Incident ID,Date,Severity,Status,Location,Equipment,Reporter,Description\n";
            foreach (var i in items)
            {
                csv += $"{i.IncidentID},{i.IncidentDate:yyyy-MM-dd HH:mm},{i.Severity},{i.Status},\"{i.Location?.LocationName}\",\"{i.Equipment?.EquipmentName}\",\"{i.Reporter?.FullName}\",\"{i.Description.Replace("\"", "\"\"")}\"\n";
            }
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"incidents_{DateTime.Now:yyyyMMdd}.csv");
        }

        // #12 Comments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int entityId, string text)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            _context.Comments.Add(new IT15_HotelSafe.Models.Comment
            {
                EntityType = "Incident",
                EntityID = entityId,
                Text = text,
                AuthorID = userId,
                CreatedDate = DateTime.Now
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Comment added.";
            return RedirectToAction(nameof(Details), new { id = entityId });
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Safety Officer")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var incident = await _context.Incidents.FindAsync(id);
            if (incident == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            incident.IsDeleted = true;
            incident.DeletedDate = DateTime.Now;
            incident.DeletedBy = userId;
            _context.Update(incident);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Incident archived successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
