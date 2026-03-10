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
    public class InspectionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;

        public InspectionController(ApplicationDbContext context, NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index(string? type = null, string? result = null, int page = 1)
        {
            var query = _context.Inspections
                .Include(i => i.Equipment)
                .Include(i => i.Inspector)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(type))
                query = query.Where(i => i.InspectionType == type);
            if (!string.IsNullOrWhiteSpace(result))
                query = query.Where(i => i.Result == result);

            int pageSize = 15;
            int totalItems = await query.CountAsync();
            var inspections = await query.OrderByDescending(i => i.InspectionDate)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            ViewBag.TotalItems = totalItems;
            ViewBag.FilterType = type;
            ViewBag.FilterResult = result;

            return View(inspections);
        }

        public async Task<IActionResult> Details(int id)
        {
            var inspection = await _context.Inspections
                .Include(i => i.Equipment).ThenInclude(e => e!.Location)
                .Include(i => i.Inspector)
                .FirstOrDefaultAsync(i => i.InspectionID == id);

            if (inspection == null) return NotFound();
            return View(inspection);
        }

        public async Task<IActionResult> DueInspections()
        {
            var today = DateTime.Today;
            var dueEquipment = await _context.SafetyEquipment
                .Include(se => se.Equipment).ThenInclude(e => e!.Location)
                .Where(se => se.NextInspectionDate <= today.AddDays(14))
                .OrderBy(se => se.NextInspectionDate)
                .ToListAsync();

            return View(dueEquipment);
        }

        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> Create(int? equipmentId = null, string? returnUrl = null)
        {
            ViewBag.Equipment = new SelectList(
                await _context.Equipment.Where(e => e.Status != "Retired").ToListAsync(),
                "EquipmentID", "EquipmentName", equipmentId);
            ViewBag.ReturnUrl = returnUrl;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> Create(Inspection inspection, string? returnUrl = null)
        {
            if (ModelState.IsValid)
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                inspection.InspectedBy = userId;

                _context.Inspections.Add(inspection);
                await _context.SaveChangesAsync();

                // Update safety equipment dates if applicable
                var safetyEquipment = await _context.SafetyEquipment
                    .FirstOrDefaultAsync(se => se.EquipmentID == inspection.EquipmentID);

                if (safetyEquipment != null)
                {
                    safetyEquipment.LastInspectionDate = inspection.InspectionDate;
                    if (inspection.NextInspectionDate.HasValue)
                        safetyEquipment.NextInspectionDate = inspection.NextInspectionDate.Value;
                }

                // If fail, create incident
                if (inspection.Result == "Fail")
                {
                    var equipment = await _context.Equipment.FindAsync(inspection.EquipmentID);
                    if (equipment != null)
                    {
                        var incident = new Incident
                        {
                            IncidentDate = DateTime.Now,
                            Description = $"Inspection failed for {equipment.EquipmentName}: {inspection.Findings}",
                            Severity = "Moderate",
                            Status = "Open",
                            LocationID = equipment.LocationID ?? 1,
                            EquipmentID = equipment.EquipmentID,
                            ReportedBy = userId
                        };
                        _context.Incidents.Add(incident);
                    }
                }

                await _context.SaveChangesAsync();

                var inspectorName = User.FindFirstValue("FullName") ?? "An inspector";
                var equipmentName = (await _context.Equipment.FindAsync(inspection.EquipmentID))?.EquipmentName ?? "Equipment";

                if (inspection.Result == "Pass")
                {
                    // Notify Ops Manager & Maintenance Supervisor of passed inspection
                    await _notificationService.NotifyByRoles(
                        new[] { "Operations Manager", "Maintenance Supervisor" },
                        $"✅ {equipmentName} passed {inspection.InspectionType} inspection by {inspectorName}.",
                        "Inspection", inspection.InspectionID, excludeUserId: userId);
                }
                else if (inspection.Result == "Fail")
                {
                    // Notify Admin, Ops Manager, Maintenance Supervisor, General Manager
                    await _notificationService.NotifyByRoles(
                        new[] { "Admin", "Operations Manager", "Maintenance Supervisor", "General Manager" },
                        $"❌ {equipmentName} FAILED {inspection.InspectionType} inspection by {inspectorName}. Findings: {inspection.Findings?[..Math.Min(80, inspection.Findings?.Length ?? 0)]}",
                        "Inspection", inspection.InspectionID, excludeUserId: userId);

                    // Also notify Housekeeping Manager if equipment may affect rooms
                    await _notificationService.NotifyByRoles(
                        new[] { "Housekeeping Manager" },
                        $"⚠️ {equipmentName} failed inspection and may be unavailable. An incident has been created.",
                        "Inspection", inspection.InspectionID);
                }
                else if (inspection.Result == "Needs Repair")
                {
                    // Notify Maintenance team
                    await _notificationService.NotifyByRoles(
                        new[] { "Maintenance Supervisor", "Operations Manager" },
                        $"🔧 {equipmentName} needs repair after {inspection.InspectionType} inspection by {inspectorName}.",
                        "Inspection", inspection.InspectionID, excludeUserId: userId);
                }

                TempData["Success"] = "Inspection recorded successfully.";

                // Redirect back to equipment details if came from there (#2 linked workflow)
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Details", "Equipment", new { id = inspection.EquipmentID });
            }

            ViewBag.Equipment = new SelectList(
                await _context.Equipment.Where(e => e.Status != "Retired").ToListAsync(),
                "EquipmentID", "EquipmentName");
            ViewBag.ReturnUrl = returnUrl;
            return View(inspection);
        }

        public async Task<IActionResult> SafetyDashboard()
        {
            var today = DateTime.Today;
            ViewBag.TotalSafety = await _context.SafetyEquipment.CountAsync();
            ViewBag.DueThisWeek = await _context.SafetyEquipment.CountAsync(se => se.NextInspectionDate <= today.AddDays(7) && se.NextInspectionDate >= today);
            ViewBag.Expired = await _context.SafetyEquipment.CountAsync(se => se.Status == "Expired" || (se.ExpiryDate.HasValue && se.ExpiryDate < today));
            ViewBag.Active = await _context.SafetyEquipment.CountAsync(se => se.Status == "Active");

            var safetyEquipment = await _context.SafetyEquipment
                .Include(se => se.Equipment).ThenInclude(e => e!.Location)
                .OrderBy(se => se.NextInspectionDate)
                .ToListAsync();

            return View(safetyEquipment);
        }

        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> Delete(int id)
        {
            var inspection = await _context.Inspections
                .Include(i => i.Equipment)
                .Include(i => i.Inspector)
                .FirstOrDefaultAsync(i => i.InspectionID == id);
            if (inspection == null) return NotFound();
            return View(inspection);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var inspection = await _context.Inspections.FindAsync(id);
            if (inspection == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            inspection.IsDeleted = true;
            inspection.DeletedDate = DateTime.Now;
            inspection.DeletedBy = userId;
            _context.Update(inspection);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Inspection record archived successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
