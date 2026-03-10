using System.Security.Claims;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Models.ViewModels;
using IT15_HotelSafe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    [Authorize]
    public class EquipmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationService _notificationService;
        private readonly CostEstimationService _costService;

        public EquipmentController(ApplicationDbContext context, NotificationService notificationService, CostEstimationService costService)
        {
            _context = context;
            _notificationService = notificationService;
            _costService = costService;
        }

        public async Task<IActionResult> Index(int page = 1, string? searchTerm = null,
            string? filterCategory = null, string? filterStatus = null,
            int? filterLocation = null, string sortBy = "EquipmentName", string sortDirection = "asc")
        {
            var query = _context.Equipment.Include(e => e.Location).Where(e => !e.IsDeleted).AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query = query.Where(e => e.EquipmentName.Contains(searchTerm) ||
                    (e.SerialNumber != null && e.SerialNumber.Contains(searchTerm)));

            if (!string.IsNullOrWhiteSpace(filterCategory))
                query = query.Where(e => e.Category == filterCategory);

            // Default: show only Active & Maintenance equipment (not Damaged/Retired)
            if (!string.IsNullOrWhiteSpace(filterStatus))
                query = query.Where(e => e.Status == filterStatus);
            else
                query = query.Where(e => e.Status == "Active" || e.Status == "Maintenance");

            if (filterLocation.HasValue)
                query = query.Where(e => e.LocationID == filterLocation);

            query = sortBy switch
            {
                "Category" => sortDirection == "asc" ? query.OrderBy(e => e.Category) : query.OrderByDescending(e => e.Category),
                "Status" => sortDirection == "asc" ? query.OrderBy(e => e.Status) : query.OrderByDescending(e => e.Status),
                "Location" => sortDirection == "asc" ? query.OrderBy(e => e.Location!.LocationName) : query.OrderByDescending(e => e.Location!.LocationName),
                _ => sortDirection == "asc" ? query.OrderBy(e => e.EquipmentName) : query.OrderByDescending(e => e.EquipmentName)
            };

            int pageSize = 10;
            int totalItems = await query.CountAsync();
            var equipment = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            var model = new EquipmentListViewModel
            {
                Equipment = equipment,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                PageSize = pageSize,
                TotalItems = totalItems,
                SearchTerm = searchTerm,
                FilterCategory = filterCategory,
                FilterStatus = filterStatus,
                FilterLocation = filterLocation,
                SortBy = sortBy,
                SortDirection = sortDirection
            };

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var equipment = await _context.Equipment
                .Include(e => e.Location)
                .Include(e => e.Maintenance).ThenInclude(m => m.AssignedUser)
                .Include(e => e.SafetyEquipment)
                .Include(e => e.Inspections).ThenInclude(i => i.Inspector)
                .Include(e => e.Incidents)
                .FirstOrDefaultAsync(e => e.EquipmentID == id);

            if (equipment == null)
                return NotFound();

            // Get cost estimate
            var costEstimate = await _costService.GetEstimatedReplacementCost(id);
            ViewBag.CostEstimate = costEstimate;

            return View(equipment);
        }

        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> ReplacementCosts(string? filterCategory = null, string? filterStatus = null, string? filterCondition = null)
        {
            // Get equipment that needs replacement: Damaged, Retired, Maintenance, Poor/Fair condition
            var query = _context.Equipment
                .Include(e => e.Location)
                .Where(e => !e.IsDeleted)
                .Where(e => e.Status == "Damaged" || e.Status == "Retired" || e.Status == "Maintenance"
                    || e.Condition == "Poor" || e.Condition == "Fair")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filterCategory))
                query = query.Where(e => e.Category == filterCategory);

            if (!string.IsNullOrWhiteSpace(filterStatus))
                query = query.Where(e => e.Status == filterStatus);

            if (!string.IsNullOrWhiteSpace(filterCondition))
                query = query.Where(e => e.Condition == filterCondition);

            var equipmentList = await query
                .OrderByDescending(e => e.Status == "Damaged" ? 0 : e.Condition == "Poor" ? 1 : e.Status == "Retired" ? 2 : 3)
                .ThenBy(e => e.Category)
                .ThenBy(e => e.EquipmentName)
                .ToListAsync();

            // Get cost estimates for all equipment
            var items = new List<EquipmentCostViewModel>();
            foreach (var eq in equipmentList)
            {
                var cost = await _costService.GetEstimatedReplacementCost(eq.EquipmentID);
                items.Add(new EquipmentCostViewModel
                {
                    Equipment = eq,
                    CostEstimate = cost,
                    HasPriceData = cost != null && cost.EstimatedMaxCost > 0
                });
            }

            // Build category breakdown
            var categoryBreakdown = items
                .Where(i => i.HasPriceData)
                .GroupBy(i => i.Equipment.Category)
                .Select(g => new CategoryCostSummary
                {
                    Category = g.Key,
                    Count = g.Count(),
                    MinCost = g.Sum(x => x.CostEstimate!.EstimatedMinCost),
                    MaxCost = g.Sum(x => x.CostEstimate!.EstimatedMaxCost)
                })
                .OrderByDescending(c => c.MaxCost)
                .ToList();

            var model = new ReplacementCostCalculatorViewModel
            {
                EquipmentItems = items,
                TotalEstimatedMinCost = items.Where(i => i.HasPriceData).Sum(i => i.CostEstimate!.EstimatedMinCost),
                TotalEstimatedMaxCost = items.Where(i => i.HasPriceData).Sum(i => i.CostEstimate!.EstimatedMaxCost),
                TotalEquipmentCount = items.Count,
                WithPriceDataCount = items.Count(i => i.HasPriceData),
                WithoutPriceDataCount = items.Count(i => !i.HasPriceData),
                CategoryBreakdown = categoryBreakdown,
                DamagedCount = items.Count(i => i.Equipment.Status == "Damaged"),
                RetiredCount = items.Count(i => i.Equipment.Status == "Retired"),
                PoorConditionCount = items.Count(i => i.Equipment.Condition == "Poor"),
                FairConditionCount = items.Count(i => i.Equipment.Condition == "Fair"),
                MaintenanceCount = items.Count(i => i.Equipment.Status == "Maintenance"),
                FilterCategory = filterCategory,
                FilterStatus = filterStatus,
                FilterCondition = filterCondition
            };

            // Populate filter dropdowns
            ViewBag.Categories = await _context.Equipment
                .Where(e => !e.IsDeleted)
                .Select(e => e.Category).Distinct().OrderBy(c => c).ToListAsync();

            // Active equipment for "Mark as Damaged" modal
            ViewBag.ActiveEquipment = await _context.Equipment
                .Where(e => !e.IsDeleted && (e.Status == "Active" || e.Status == "Maintenance"))
                .OrderBy(e => e.EquipmentName)
                .Select(e => new { e.EquipmentID, e.EquipmentName, e.Category })
                .ToListAsync();

            return View(model);
        }

        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Create(Equipment equipment, string? safetyTypeName = null, DateTime? expiryDate = null, DateTime? nextInspectionDate = null)
        {
            if (ModelState.IsValid)
            {
                _context.Equipment.Add(equipment);
                await _context.SaveChangesAsync();

                if (equipment.Category == "Safety Equipment" && !string.IsNullOrEmpty(safetyTypeName))
                {
                    var safety = new SafetyEquipment
                    {
                        EquipmentID = equipment.EquipmentID,
                        TypeName = safetyTypeName,
                        ExpiryDate = expiryDate,
                        NextInspectionDate = nextInspectionDate ?? DateTime.Today.AddMonths(6),
                        Status = "Active"
                    };
                    _context.SafetyEquipment.Add(safety);
                    await _context.SaveChangesAsync();
                }

                TempData["Success"] = "Equipment created successfully.";

                var creatorName = User.FindFirstValue("FullName") ?? "A manager";
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                // Notify Ops Manager & Admin about new equipment
                await _notificationService.NotifyByRoles(
                    new[] { "Operations Manager", "Admin" },
                    $"📦 New equipment registered by {creatorName}: {equipment.EquipmentName} ({equipment.Category}).",
                    "Equipment", equipment.EquipmentID, excludeUserId: userId);

                // Notify Safety Officer if safety equipment
                if (equipment.Category == "Safety Equipment")
                {
                    await _notificationService.NotifyByRoles(
                        new[] { "Safety Officer" },
                        $"🛡️ New safety equipment registered: {equipment.EquipmentName}. Please schedule an inspection.",
                        "Equipment", equipment.EquipmentID);
                }

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            return View(equipment);
        }

        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Edit(int id)
        {
            var equipment = await _context.Equipment.Include(e => e.SafetyEquipment).FirstOrDefaultAsync(e => e.EquipmentID == id);
            if (equipment == null) return NotFound();

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName", equipment.LocationID);
            return View(equipment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> Edit(int id, Equipment equipment)
        {
            if (id != equipment.EquipmentID) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(equipment);
                await _context.SaveChangesAsync();

                var editorName = User.FindFirstValue("FullName") ?? "A manager";
                var editUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                // Notify Ops Manager & Maintenance Supervisor of equipment changes
                await _notificationService.NotifyByRoles(
                    new[] { "Operations Manager", "Maintenance Supervisor" },
                    $"✏️ Equipment updated by {editorName}: {equipment.EquipmentName} — Status: {equipment.Status}.",
                    "Equipment", equipment.EquipmentID, excludeUserId: editUserId);

                TempData["Success"] = "Equipment updated successfully.";
                return RedirectToAction(nameof(Details), new { id = equipment.EquipmentID });
            }

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName", equipment.LocationID);
            return View(equipment);
        }

        // ── Mark existing equipment as Damaged ──
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> MarkDamaged(int id, string? damageNotes = null)
        {
            var equipment = await _context.Equipment.FindAsync(id);
            if (equipment == null) return NotFound();

            equipment.Status = "Damaged";
            equipment.Condition = "Poor";
            _context.Update(equipment);
            await _context.SaveChangesAsync();

            var userName = User.FindFirstValue("FullName") ?? "A manager";
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            await _notificationService.NotifyByRoles(
                new[] { "Operations Manager", "Admin", "Maintenance Supervisor" },
                $"⚠️ Equipment marked as damaged by {userName}: {equipment.EquipmentName} ({equipment.Category}).{(string.IsNullOrEmpty(damageNotes) ? "" : $" Notes: {damageNotes}")}",
                "Equipment", equipment.EquipmentID, excludeUserId: userId);

            TempData["Success"] = $"{equipment.EquipmentName} has been marked as damaged and added to the replacement list.";
            return RedirectToAction(nameof(ReplacementCosts));
        }

        // ── Add Damaged Equipment (GET) ──
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> AddDamaged()
        {
            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            var priceRanges = await _context.EquipmentPriceRanges.Where(p => p.IsActive).ToListAsync();
            ViewBag.EquipmentByCategory = priceRanges
                .GroupBy(p => p.Category)
                .ToDictionary(g => g.Key, g => g.Select(p => p.EquipmentType).Distinct().OrderBy(t => t).ToList());
            return View();
        }

        // ── Add Damaged Equipment (POST) ──
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Operations Manager,Maintenance Supervisor")]
        public async Task<IActionResult> AddDamaged(Equipment equipment)
        {
            // Force status to Damaged
            equipment.Status = "Damaged";
            if (string.IsNullOrEmpty(equipment.Condition))
                equipment.Condition = "Poor";

            if (ModelState.IsValid)
            {
                _context.Equipment.Add(equipment);
                await _context.SaveChangesAsync();

                var creatorName = User.FindFirstValue("FullName") ?? "A manager";
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                await _notificationService.NotifyByRoles(
                    new[] { "Operations Manager", "Admin", "Maintenance Supervisor" },
                    $"⚠️ Damaged equipment registered by {creatorName}: {equipment.EquipmentName} ({equipment.Category}). Added to replacement list.",
                    "Equipment", equipment.EquipmentID, excludeUserId: userId);

                TempData["Success"] = $"{equipment.EquipmentName} has been added as damaged equipment to the replacement list.";
                return RedirectToAction(nameof(ReplacementCosts));
            }

            ViewBag.Locations = new SelectList(await _context.Locations.ToListAsync(), "LocationID", "LocationName");
            var priceRanges = await _context.EquipmentPriceRanges.Where(p => p.IsActive).ToListAsync();
            ViewBag.EquipmentByCategory = priceRanges
                .GroupBy(p => p.Category)
                .ToDictionary(g => g.Key, g => g.Select(p => p.EquipmentType).Distinct().OrderBy(t => t).ToList());
            return View(equipment);
        }

        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var equipment = await _context.Equipment.Include(e => e.Location).FirstOrDefaultAsync(e => e.EquipmentID == id);
            if (equipment == null) return NotFound();
            return View(equipment);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var equipment = await _context.Equipment.FindAsync(id);
            if (equipment == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            equipment.IsDeleted = true;
            equipment.DeletedDate = DateTime.Now;
            equipment.DeletedBy = userId;
            _context.Update(equipment);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Equipment archived successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
