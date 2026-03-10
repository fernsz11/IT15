using System.Globalization;
using System.Security.Claims;
using System.Text;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Models.ViewModels;
using IT15_HotelSafe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    [Authorize]
    public class PriceManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly CostEstimationService _costService;
        private readonly ILogger<PriceManagementController> _logger;

        public PriceManagementController(
            ApplicationDbContext context,
            CostEstimationService costService,
            ILogger<PriceManagementController> logger)
        {
            _context = context;
            _costService = costService;
            _logger = logger;
        }

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ── 1. Index ──────────────────────────────────────────
        [Authorize(Roles = "Super Admin,Admin,Operations Manager")]
        public async Task<IActionResult> Index()
        {
            var priceRanges = await _context.EquipmentPriceRanges
                .Include(p => p.UpdatedByUser)
                .Where(p => p.IsActive)
                .ToListAsync();

            var model = new PriceManagementIndexViewModel
            {
                AllPriceRanges = priceRanges,
                Categories = priceRanges
                    .GroupBy(p => p.Category)
                    .Select(g => new CategorySummary
                    {
                        Category = g.Key,
                        Count = g.Count(),
                        AverageMin = Math.Round(g.Average(p => p.MinPrice), 2),
                        AverageMax = Math.Round(g.Average(p => p.MaxPrice), 2),
                        LastUpdated = g.Max(p => p.LastUpdated)
                    })
                    .OrderBy(c => c.Category)
                    .ToList()
            };

            return View(model);
        }

        // ── 2. Browse ─────────────────────────────────────────
        public async Task<IActionResult> Browse(string category, string? searchTerm = null,
            string sortBy = "EquipmentType", string sortDirection = "asc", int page = 1)
        {
            var query = _context.EquipmentPriceRanges
                .Where(p => p.IsActive && p.Category == category);

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query = query.Where(p =>
                    p.EquipmentType.Contains(searchTerm) ||
                    (p.Brand != null && p.Brand.Contains(searchTerm)));

            query = sortBy switch
            {
                "Brand" => sortDirection == "asc" ? query.OrderBy(p => p.Brand) : query.OrderByDescending(p => p.Brand),
                "MinPrice" => sortDirection == "asc" ? query.OrderBy(p => p.MinPrice) : query.OrderByDescending(p => p.MinPrice),
                "MaxPrice" => sortDirection == "asc" ? query.OrderBy(p => p.MaxPrice) : query.OrderByDescending(p => p.MaxPrice),
                "LastUpdated" => sortDirection == "asc" ? query.OrderBy(p => p.LastUpdated) : query.OrderByDescending(p => p.LastUpdated),
                _ => sortDirection == "asc" ? query.OrderBy(p => p.EquipmentType) : query.OrderByDescending(p => p.EquipmentType)
            };

            int pageSize = 10;
            int totalItems = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            var model = new PriceBrowseViewModel
            {
                Category = category,
                PriceRanges = items,
                SearchTerm = searchTerm,
                SortBy = sortBy,
                SortDirection = sortDirection,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                TotalItems = totalItems
            };

            return View(model);
        }

        // ── 3. Create GET ─────────────────────────────────────
        [Authorize(Roles = "Super Admin,Admin,Maintenance Supervisor")]
        public IActionResult Create(string? category = null)
        {
            PopulateViewBag();
            var model = new EquipmentPriceRange();
            if (!string.IsNullOrEmpty(category))
                model.Category = category;
            return View(model);
        }

        // ── 4. Create POST ────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Maintenance Supervisor")]
        public async Task<IActionResult> Create(EquipmentPriceRange model)
        {
            if (model.MinPrice > model.MaxPrice)
                ModelState.AddModelError("MaxPrice", "Max price must be greater than or equal to min price.");

            if (ModelState.IsValid)
            {
                // Check for duplicate
                var exists = await _context.EquipmentPriceRanges.AnyAsync(p =>
                    p.IsActive && p.Category == model.Category &&
                    p.EquipmentType == model.EquipmentType &&
                    p.Condition == model.Condition &&
                    p.Brand == model.Brand);

                if (exists)
                {
                    TempData["Error"] = "A similar price range entry already exists.";
                    PopulateViewBag();
                    return View(model);
                }

                var userId = GetCurrentUserId();
                var id = await _costService.CreatePriceRange(model, userId);

                if (id > 0)
                {
                    TempData["Success"] = "Price range created successfully.";
                    return RedirectToAction(nameof(Index));
                }

                TempData["Error"] = "Failed to create price range.";
            }

            PopulateViewBag();
            return View(model);
        }

        // ── 5. Edit GET ───────────────────────────────────────
        [Authorize(Roles = "Super Admin,Admin,Maintenance Supervisor")]
        public async Task<IActionResult> Edit(int id)
        {
            var priceRange = await _context.EquipmentPriceRanges.FindAsync(id);
            if (priceRange == null || !priceRange.IsActive) return NotFound();

            PopulateViewBag();
            return View(priceRange);
        }

        // ── 6. Edit POST ──────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Maintenance Supervisor")]
        public async Task<IActionResult> Edit(int id, EquipmentPriceRange model)
        {
            if (id != model.PriceRangeID) return NotFound();

            if (model.MinPrice > model.MaxPrice)
                ModelState.AddModelError("MaxPrice", "Max price must be greater than or equal to min price.");

            if (ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var existing = await _context.EquipmentPriceRanges.FindAsync(id);
                if (existing == null) return NotFound();

                existing.Category = model.Category;
                existing.EquipmentType = model.EquipmentType;
                existing.Brand = model.Brand;
                existing.MinPrice = model.MinPrice;
                existing.MaxPrice = model.MaxPrice;
                existing.Currency = model.Currency;
                existing.Condition = model.Condition;
                existing.Source = model.Source;
                existing.Notes = model.Notes;
                existing.LastUpdated = DateTime.Now;
                existing.UpdatedBy = userId;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Price range {Id} updated by user {UserId}", id, userId);
                TempData["Success"] = "Price range updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            PopulateViewBag();
            return View(model);
        }

        // ── 7. Delete GET ─────────────────────────────────────
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var priceRange = await _context.EquipmentPriceRanges
                .Include(p => p.UpdatedByUser)
                .FirstOrDefaultAsync(p => p.PriceRangeID == id);
            if (priceRange == null) return NotFound();
            return View(priceRange);
        }

        // ── 8. DeleteConfirmed POST ───────────────────────────
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var priceRange = await _context.EquipmentPriceRanges.FindAsync(id);
            if (priceRange == null) return NotFound();

            priceRange.IsActive = false;
            priceRange.LastUpdated = DateTime.Now;
            priceRange.UpdatedBy = GetCurrentUserId();

            await _context.SaveChangesAsync();

            _logger.LogInformation("Price range {Id} soft-deleted by user {UserId}", id, GetCurrentUserId());
            TempData["Success"] = "Price range deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ── 9. GetPriceEstimate (AJAX) ────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetPriceEstimate(string category, string equipmentType, string? brand, string condition = "New")
        {
            var result = await _costService.GetPriceRange(category, equipmentType, brand, condition);
            if (result == null)
                return Json(new { minPrice = (decimal?)null, maxPrice = (decimal?)null, confidence = "None" });

            return Json(new
            {
                minPrice = result.MinPrice,
                maxPrice = result.MaxPrice,
                confidence = result.ConfidenceLevel,
                source = result.Source
            });
        }

        // ── 10. BulkImport GET ────────────────────────────────
        [Authorize(Roles = "Super Admin,Admin")]
        public IActionResult BulkImport()
        {
            return View();
        }

        // ── 11. BulkImport POST ───────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> BulkImport(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a CSV file to import.";
                return View();
            }

            var result = new BulkImportResultViewModel();
            var userId = GetCurrentUserId();

            try
            {
                using var reader = new StreamReader(file.OpenReadStream());
                var headerLine = await reader.ReadLineAsync();
                if (headerLine == null)
                {
                    TempData["Error"] = "File is empty.";
                    return View();
                }

                int lineNum = 1;
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    lineNum++;
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    try
                    {
                        var cols = line.Split(',');
                        if (cols.Length < 5)
                        {
                            result.Errors.Add($"Row {lineNum}: Not enough columns (need at least 5: Category, EquipmentType, MinPrice, MaxPrice, Condition)");
                            result.FailedCount++;
                            continue;
                        }

                        var priceRange = new EquipmentPriceRange
                        {
                            Category = cols[0].Trim().Trim('"'),
                            EquipmentType = cols[1].Trim().Trim('"'),
                            MinPrice = decimal.Parse(cols[2].Trim().Trim('"'), CultureInfo.InvariantCulture),
                            MaxPrice = decimal.Parse(cols[3].Trim().Trim('"'), CultureInfo.InvariantCulture),
                            Condition = cols[4].Trim().Trim('"'),
                            Brand = cols.Length > 5 ? cols[5].Trim().Trim('"') : null,
                            Source = cols.Length > 6 ? cols[6].Trim().Trim('"') : "CSV Import",
                            Notes = cols.Length > 7 ? cols[7].Trim().Trim('"') : null,
                            Currency = "PHP",
                            UpdatedBy = userId,
                            LastUpdated = DateTime.Now,
                            IsActive = true
                        };

                        if (priceRange.MinPrice > priceRange.MaxPrice)
                        {
                            result.Errors.Add($"Row {lineNum}: MinPrice ({priceRange.MinPrice}) > MaxPrice ({priceRange.MaxPrice})");
                            result.FailedCount++;
                            continue;
                        }

                        _context.EquipmentPriceRanges.Add(priceRange);
                        result.ImportedCount++;
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"Row {lineNum}: {ex.Message}");
                        result.FailedCount++;
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = $"Import complete: {result.ImportedCount} rows imported, {result.FailedCount} failed.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during bulk import");
                TempData["Error"] = $"Import failed: {ex.Message}";
            }

            return View("BulkImportResult", result);
        }

        // ── 12. Export ────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Export(string? category = null)
        {
            var query = _context.EquipmentPriceRanges.Where(p => p.IsActive);
            if (!string.IsNullOrEmpty(category))
                query = query.Where(p => p.Category == category);

            var data = await query.OrderBy(p => p.Category).ThenBy(p => p.EquipmentType).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Category,Equipment Type,Min Price,Max Price,Condition,Brand,Source,Notes,Currency,Last Updated");

            foreach (var p in data)
            {
                sb.AppendLine($"\"{p.Category}\",\"{p.EquipmentType}\",{p.MinPrice},{p.MaxPrice},\"{p.Condition}\",\"{p.Brand ?? ""}\",\"{p.Source ?? ""}\",\"{p.Notes ?? ""}\",\"{p.Currency}\",\"{p.LastUpdated:yyyy-MM-dd}\"");
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = string.IsNullOrEmpty(category) ? "PriceRanges_All.csv" : $"PriceRanges_{category.Replace(" ", "_")}.csv";
            return File(bytes, "text/csv", fileName);
        }

        // ── 13. Statistics ────────────────────────────────────
        public async Task<IActionResult> Statistics()
        {
            var allPrices = await _context.EquipmentPriceRanges
                .Where(p => p.IsActive)
                .ToListAsync();

            var catStats = allPrices
                .GroupBy(p => p.Category)
                .Select(g => new CategoryStatisticsDto
                {
                    Category = g.Key,
                    AverageMinPrice = Math.Round(g.Average(p => p.MinPrice), 2),
                    AverageMaxPrice = Math.Round(g.Average(p => p.MaxPrice), 2),
                    LowestPrice = g.Min(p => p.MinPrice),
                    HighestPrice = g.Max(p => p.MaxPrice),
                    NumberOfEntries = g.Count(),
                    MostCommonTypes = g.GroupBy(p => p.EquipmentType)
                        .OrderByDescending(et => et.Count())
                        .Take(3)
                        .Select(et => et.Key)
                        .ToList()
                })
                .OrderBy(c => c.Category)
                .ToList();

            var model = new PriceStatisticsViewModel
            {
                CategoryStats = catStats,
                TotalPriceEntries = allPrices.Count,
                OverallAverageMin = allPrices.Any() ? Math.Round(allPrices.Average(p => p.MinPrice), 2) : 0,
                OverallAverageMax = allPrices.Any() ? Math.Round(allPrices.Average(p => p.MaxPrice), 2) : 0,
                TopExpensive = allPrices
                    .OrderByDescending(p => p.MaxPrice)
                    .Take(10)
                    .Select(p => new TopExpensiveItem
                    {
                        EquipmentType = p.EquipmentType,
                        Category = p.Category,
                        MaxPrice = p.MaxPrice
                    })
                    .ToList()
            };

            return View(model);
        }

        // ── Helper ────────────────────────────────────────────
        private void PopulateViewBag()
        {
            ViewBag.Categories = EquipmentPriceRange.ValidCategories;
            ViewBag.Conditions = EquipmentPriceRange.ValidConditions;
            ViewBag.Currencies = new[] { "PHP", "USD", "EUR", "GBP", "JPY", "SGD" };
        }
    }
}
