using System.Security.Claims;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    [Authorize]
    public class AuditController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;

        public AuditController(ApplicationDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [Authorize(Roles = "Super Admin,Admin,General Manager,Auditor")]
        public async Task<IActionResult> Index(string? type = null, string? status = null)
        {
            var query = _context.Audits
                .Include(a => a.Auditor)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(type))
                query = query.Where(a => a.AuditType == type);
            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(a => a.Status == status);

            var audits = await query.OrderByDescending(a => a.AuditDate).ToListAsync();
            return View(audits);
        }

        public async Task<IActionResult> Details(int id)
        {
            var audit = await _context.Audits
                .Include(a => a.Auditor)
                .FirstOrDefaultAsync(a => a.AuditID == id);

            if (audit == null) return NotFound();
            return View(audit);
        }

        [Authorize(Roles = "Super Admin,Admin,Auditor")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Auditor")]
        public async Task<IActionResult> Create(Audit audit)
        {
            if (ModelState.IsValid)
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                audit.AuditorID = userId;
                audit.Status = "Scheduled";

                _context.Audits.Add(audit);
                await _context.SaveChangesAsync();

                var auditorName = User.FindFirstValue("FullName") ?? "An auditor";

                // Notify General Manager & Admin about new audit
                await _notificationService.NotifyByRoles(
                    new[] { "General Manager", "Admin", "Super Admin" },
                    $"📝 New {audit.AuditType} audit scheduled by {auditorName} for {audit.AuditDate:MMM dd, yyyy}. Scope: {audit.Scope[..Math.Min(80, audit.Scope.Length)]}.",
                    "Audit", audit.AuditID, excludeUserId: userId);

                // Notify Operations Manager so they can prepare
                await _notificationService.NotifyByRoles(
                    new[] { "Operations Manager" },
                    $"📋 Upcoming {audit.AuditType} audit on {audit.AuditDate:MMM dd, yyyy}. Please prepare relevant records.",
                    "Audit", audit.AuditID);

                TempData["Success"] = "Audit scheduled successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(audit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Auditor")]
        public async Task<IActionResult> SubmitFindings(int id, string findings, string? severity)
        {
            var audit = await _context.Audits.FindAsync(id);
            if (audit == null) return NotFound();

            audit.Findings = findings;
            audit.Severity = severity;
            audit.Status = "Completed";

            await _context.SaveChangesAsync();

            var auditorName = User.FindFirstValue("FullName") ?? "An auditor";
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Notify based on audit severity
            if (severity == "Critical" || severity == "High")
            {
                // Critical/High findings → Super Admin, Admin, General Manager, Ops Manager
                await _notificationService.NotifyByRoles(
                    new[] { "Super Admin", "Admin", "General Manager", "Operations Manager" },
                    $"🚨 {severity} audit findings submitted by {auditorName}: {audit.AuditType} — {findings[..Math.Min(100, findings.Length)]}.",
                    "Audit", id, excludeUserId: userId);

                // Also notify Safety Officer for safety-related audits
                if (audit.AuditType.Contains("Safety", StringComparison.OrdinalIgnoreCase))
                {
                    await _notificationService.NotifyByRoles(
                        new[] { "Safety Officer" },
                        $"⚠️ {severity} safety audit findings: {findings[..Math.Min(100, findings.Length)]}. Immediate action may be required.",
                        "Audit", id);
                }
            }
            else
            {
                // Low/Medium findings → General Manager, Admin
                await _notificationService.NotifyByRoles(
                    new[] { "General Manager", "Admin" },
                    $"📋 Audit completed by {auditorName}: {audit.AuditType} — Severity: {severity ?? "N/A"}.",
                    "Audit", id, excludeUserId: userId);
            }

            TempData["Success"] = "Audit findings submitted.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = "Super Admin,Admin,General Manager,Auditor")]
        public async Task<IActionResult> Reports()
        {
            ViewBag.TotalAudits = await _context.Audits.CountAsync();
            ViewBag.CompletedAudits = await _context.Audits.CountAsync(a => a.Status == "Completed");
            ViewBag.PendingAudits = await _context.Audits.CountAsync(a => a.Status == "Scheduled" || a.Status == "In Progress");
            ViewBag.TotalEquipment = await _context.Equipment.CountAsync();
            ViewBag.TotalMaintenance = await _context.Maintenance.CountAsync();
            ViewBag.TotalInspections = await _context.Inspections.CountAsync();
            ViewBag.TotalIncidents = await _context.Incidents.CountAsync();
            return View();
        }

        [Authorize(Roles = "Super Admin,Admin,Auditor")]
        public async Task<IActionResult> Delete(int id)
        {
            var audit = await _context.Audits
                .Include(a => a.Auditor)
                .FirstOrDefaultAsync(a => a.AuditID == id);
            if (audit == null) return NotFound();
            return View(audit);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Auditor")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var audit = await _context.Audits.FindAsync(id);
            if (audit == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            audit.IsDeleted = true;
            audit.DeletedDate = DateTime.Now;
            audit.DeletedBy = userId;
            _context.Update(audit);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Audit archived successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
