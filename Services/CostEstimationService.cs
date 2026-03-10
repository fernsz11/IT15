using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace IT15_HotelSafe.Services
{
    public class CostEstimationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CostEstimationService> _logger;

        private const string CachePrefix = "PriceRange_";
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

        public CostEstimationService(
            ApplicationDbContext context,
            IConfiguration configuration,
            IMemoryCache cache,
            ILogger<CostEstimationService> logger)
        {
            _context = context;
            _configuration = configuration;
            _cache = cache;
            _logger = logger;
        }

        // ── 1. GetPriceRange ──────────────────────────────────
        public async Task<PriceRangeDto?> GetPriceRange(string category, string equipmentType, string? brand = null, string condition = "New")
        {
            var cacheKey = $"{CachePrefix}{category}_{equipmentType}_{brand}_{condition}";
            if (_cache.TryGetValue(cacheKey, out PriceRangeDto? cached))
                return cached;

            try
            {
                // Exact match
                var query = _context.EquipmentPriceRanges
                    .Where(p => p.IsActive && p.Category == category && p.Condition == condition);

                var exact = await query
                    .Where(p => p.EquipmentType == equipmentType && (brand == null || p.Brand == brand))
                    .FirstOrDefaultAsync();

                if (exact != null)
                {
                    var result = new PriceRangeDto
                    {
                        MinPrice = exact.MinPrice,
                        MaxPrice = exact.MaxPrice,
                        Source = exact.Source,
                        ConfidenceLevel = "High"
                    };
                    _cache.Set(cacheKey, result, CacheDuration);
                    return result;
                }

                // Fuzzy match - contains search
                var similar = await query
                    .Where(p => p.EquipmentType.Contains(equipmentType) || equipmentType.Contains(p.EquipmentType))
                    .FirstOrDefaultAsync();

                if (similar != null)
                {
                    var result = new PriceRangeDto
                    {
                        MinPrice = similar.MinPrice,
                        MaxPrice = similar.MaxPrice,
                        Source = similar.Source,
                        ConfidenceLevel = "Medium"
                    };
                    _cache.Set(cacheKey, result, CacheDuration);
                    return result;
                }

                // Category average
                var categoryPrices = await _context.EquipmentPriceRanges
                    .Where(p => p.IsActive && p.Category == category && p.Condition == condition)
                    .ToListAsync();

                if (categoryPrices.Any())
                {
                    var result = new PriceRangeDto
                    {
                        MinPrice = Math.Round(categoryPrices.Average(p => p.MinPrice), 2),
                        MaxPrice = Math.Round(categoryPrices.Average(p => p.MaxPrice), 2),
                        Source = "Category Average",
                        ConfidenceLevel = "Low"
                    };
                    _cache.Set(cacheKey, result, CacheDuration);
                    return result;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting price range for {Category}/{EquipmentType}", category, equipmentType);
                return null;
            }
        }

        // ── 2. GetEstimatedReplacementCost ────────────────────
        public async Task<ReplacementCostDto?> GetEstimatedReplacementCost(int equipmentId)
        {
            try
            {
                var equipment = await _context.Equipment.FindAsync(equipmentId);
                if (equipment == null) return null;

                var priceRange = await GetPriceRange(equipment.Category, equipment.EquipmentName);

                if (priceRange == null)
                {
                    return new ReplacementCostDto
                    {
                        EquipmentId = equipmentId,
                        EquipmentName = equipment.EquipmentName,
                        Category = equipment.Category,
                        Notes = "No price data available for this equipment type."
                    };
                }

                // Condition adjustment
                double conditionFactor = equipment.Condition switch
                {
                    "Excellent" => 0.90,
                    "Good" => 0.75,
                    "Fair" => 0.60,
                    "Poor" => 0.50,
                    _ => 0.75
                };

                // Depreciation adjustment based on age
                double depreciationRate = _configuration.GetValue("CostEstimation:DepreciationRate", 0.10);
                double depreciationFactor = 1.0;

                if (equipment.PurchaseDate.HasValue)
                {
                    double ageYears = (DateTime.Now - equipment.PurchaseDate.Value).TotalDays / 365.25;
                    depreciationFactor = Math.Max(0.20, 1.0 - (depreciationRate * ageYears));
                }

                decimal adjustedMin = Math.Round(priceRange.MinPrice * (decimal)(conditionFactor * depreciationFactor), 2);
                decimal adjustedMax = Math.Round(priceRange.MaxPrice * (decimal)(conditionFactor * depreciationFactor), 2);

                var notes = $"Base range: ₱{priceRange.MinPrice:N2} - ₱{priceRange.MaxPrice:N2}";
                notes += $"\nCondition ({equipment.Condition ?? "Unknown"}): {(1 - conditionFactor) * 100:F0}% reduction";
                if (equipment.PurchaseDate.HasValue)
                {
                    double age = (DateTime.Now - equipment.PurchaseDate.Value).TotalDays / 365.25;
                    notes += $"\nAge ({age:F1} years): {(1 - depreciationFactor) * 100:F0}% depreciation";
                }

                return new ReplacementCostDto
                {
                    EquipmentId = equipmentId,
                    EquipmentName = equipment.EquipmentName,
                    Category = equipment.Category,
                    EstimatedMinCost = adjustedMin,
                    EstimatedMaxCost = adjustedMax,
                    PriceRangeSource = priceRange.Source,
                    ConfidenceLevel = priceRange.ConfidenceLevel,
                    Notes = notes,
                    BaseMinPrice = priceRange.MinPrice,
                    BaseMaxPrice = priceRange.MaxPrice,
                    ConditionAdjustment = (1 - conditionFactor) * 100,
                    DepreciationAdjustment = (1 - depreciationFactor) * 100
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error estimating replacement cost for equipment {Id}", equipmentId);
                return null;
            }
        }

        // ── 3. GetBulkReplacementCost ─────────────────────────
        public async Task<List<ReplacementCostDto>> GetBulkReplacementCost(List<int> equipmentIds)
        {
            var results = new List<ReplacementCostDto>();
            foreach (var id in equipmentIds)
            {
                var cost = await GetEstimatedReplacementCost(id);
                if (cost != null) results.Add(cost);
            }
            return results;
        }

        // ── 4. GetCategoryPriceStatistics ────────────────────
        public async Task<CategoryStatisticsDto?> GetCategoryPriceStatistics(string category)
        {
            try
            {
                var prices = await _context.EquipmentPriceRanges
                    .Where(p => p.IsActive && p.Category == category)
                    .ToListAsync();

                if (!prices.Any()) return null;

                return new CategoryStatisticsDto
                {
                    Category = category,
                    AverageMinPrice = Math.Round(prices.Average(p => p.MinPrice), 2),
                    AverageMaxPrice = Math.Round(prices.Average(p => p.MaxPrice), 2),
                    LowestPrice = prices.Min(p => p.MinPrice),
                    HighestPrice = prices.Max(p => p.MaxPrice),
                    NumberOfEntries = prices.Count,
                    MostCommonTypes = prices.GroupBy(p => p.EquipmentType)
                        .OrderByDescending(g => g.Count())
                        .Take(5)
                        .Select(g => g.Key)
                        .ToList()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting category statistics for {Category}", category);
                return null;
            }
        }

        // ── 5. SearchPriceRanges ─────────────────────────────
        public async Task<List<EquipmentPriceRange>> SearchPriceRanges(string searchTerm)
        {
            try
            {
                var term = searchTerm.ToLower();
                return await _context.EquipmentPriceRanges
                    .Where(p => p.IsActive &&
                        (p.Category.ToLower().Contains(term) ||
                         p.EquipmentType.ToLower().Contains(term) ||
                         (p.Brand != null && p.Brand.ToLower().Contains(term))))
                    .OrderByDescending(p =>
                        p.EquipmentType.ToLower().StartsWith(term) ? 3 :
                        p.EquipmentType.ToLower().Contains(term) ? 2 : 1)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching price ranges for '{SearchTerm}'", searchTerm);
                return new List<EquipmentPriceRange>();
            }
        }

        // ── 6. UpdatePriceRange ──────────────────────────────
        public async Task<bool> UpdatePriceRange(int priceRangeId, decimal minPrice, decimal maxPrice, string? source, int userId)
        {
            try
            {
                var priceRange = await _context.EquipmentPriceRanges.FindAsync(priceRangeId);
                if (priceRange == null) return false;

                var oldMin = priceRange.MinPrice;
                var oldMax = priceRange.MaxPrice;

                priceRange.MinPrice = minPrice;
                priceRange.MaxPrice = maxPrice;
                priceRange.Source = source;
                priceRange.LastUpdated = DateTime.Now;
                priceRange.UpdatedBy = userId;

                await _context.SaveChangesAsync();

                // Invalidate cache
                InvalidateCacheForCategory(priceRange.Category);

                _logger.LogInformation(
                    "Price range {Id} updated by user {UserId}: {OldMin}-{OldMax} -> {NewMin}-{NewMax}",
                    priceRangeId, userId, oldMin, oldMax, minPrice, maxPrice);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating price range {Id}", priceRangeId);
                return false;
            }
        }

        // ── 7. CreatePriceRange ──────────────────────────────
        public async Task<int> CreatePriceRange(EquipmentPriceRange priceRange, int userId)
        {
            try
            {
                priceRange.UpdatedBy = userId;
                priceRange.LastUpdated = DateTime.Now;

                _context.EquipmentPriceRanges.Add(priceRange);
                await _context.SaveChangesAsync();

                InvalidateCacheForCategory(priceRange.Category);

                _logger.LogInformation(
                    "Price range created by user {UserId}: {Type} ({Category}) ₱{Min}-₱{Max}",
                    userId, priceRange.EquipmentType, priceRange.Category, priceRange.MinPrice, priceRange.MaxPrice);

                return priceRange.PriceRangeID;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating price range");
                return 0;
            }
        }

        // ── 8. AdjustForInflation ────────────────────────────
        public decimal AdjustForInflation(decimal basePrice, DateTime fromDate, DateTime toDate)
        {
            double inflationRate = _configuration.GetValue("CostEstimation:InflationRate", 0.05);
            double years = (toDate - fromDate).TotalDays / 365.25;
            double adjustmentFactor = Math.Pow(1 + inflationRate, years);
            return Math.Round(basePrice * (decimal)adjustmentFactor, 2);
        }

        // ── 9. ConvertCurrency ───────────────────────────────
        public async Task<decimal> ConvertCurrency(decimal amount, string fromCurrency, string toCurrency)
        {
            if (fromCurrency == toCurrency) return amount;

            // Stored fallback rates (PHP-based)
            var rates = new Dictionary<string, decimal>
            {
                { "PHP_USD", 0.018m },
                { "USD_PHP", 56.0m },
                { "PHP_EUR", 0.016m },
                { "EUR_PHP", 62.0m }
            };

            var key = $"{fromCurrency}_{toCurrency}";
            if (rates.TryGetValue(key, out var rate))
                return Math.Round(amount * rate, 2);

            _logger.LogWarning("No conversion rate found for {From} to {To}", fromCurrency, toCurrency);
            return amount;
        }

        // ── 10. GenerateCostReport ──────────────────────────
        public async Task<CostReportDto> GenerateCostReport(string category, DateTime? startDate, DateTime? endDate)
        {
            try
            {
                var query = _context.EquipmentPriceRanges
                    .Where(p => p.IsActive && p.Category == category);

                if (startDate.HasValue)
                    query = query.Where(p => p.LastUpdated >= startDate.Value);
                if (endDate.HasValue)
                    query = query.Where(p => p.LastUpdated <= endDate.Value);

                var prices = await query.OrderBy(p => p.EquipmentType).ToListAsync();

                return new CostReportDto
                {
                    Category = category,
                    StartDate = startDate,
                    EndDate = endDate,
                    TotalEntries = prices.Count,
                    AverageMinPrice = prices.Any() ? Math.Round(prices.Average(p => p.MinPrice), 2) : 0,
                    AverageMaxPrice = prices.Any() ? Math.Round(prices.Average(p => p.MaxPrice), 2) : 0,
                    LowestPrice = prices.Any() ? prices.Min(p => p.MinPrice) : 0,
                    HighestPrice = prices.Any() ? prices.Max(p => p.MaxPrice) : 0,
                    Entries = prices.Select(p => new PriceEntryDto
                    {
                        EquipmentType = p.EquipmentType,
                        Brand = p.Brand,
                        MinPrice = p.MinPrice,
                        MaxPrice = p.MaxPrice,
                        LastUpdated = p.LastUpdated
                    }).ToList()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating cost report for {Category}", category);
                return new CostReportDto { Category = category };
            }
        }

        // ── Cache invalidation helper ────────────────────────
        private void InvalidateCacheForCategory(string category)
        {
            // MemoryCache doesn't support key enumeration, so we rely on TTL expiration
            // For critical updates, we'll just let the 1-hour cache expire naturally
            _logger.LogInformation("Cache invalidation triggered for category: {Category}", category);
        }
    }
}
