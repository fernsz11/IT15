namespace IT15_HotelSafe.Models.ViewModels
{
    // ── Price Range DTOs ──────────────────────────────────────
    public class PriceRangeDto
    {
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public string? Source { get; set; }
        public string ConfidenceLevel { get; set; } = "Low"; // High, Medium, Low
    }

    public class ReplacementCostDto
    {
        public int EquipmentId { get; set; }
        public string EquipmentName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal EstimatedMinCost { get; set; }
        public decimal EstimatedMaxCost { get; set; }
        public string? PriceRangeSource { get; set; }
        public string ConfidenceLevel { get; set; } = "Low";
        public string Notes { get; set; } = string.Empty;
        public decimal BaseMinPrice { get; set; }
        public decimal BaseMaxPrice { get; set; }
        public double ConditionAdjustment { get; set; }
        public double DepreciationAdjustment { get; set; }
    }

    public class CostReportDto
    {
        public string Category { get; set; } = string.Empty;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int TotalEntries { get; set; }
        public decimal AverageMinPrice { get; set; }
        public decimal AverageMaxPrice { get; set; }
        public decimal LowestPrice { get; set; }
        public decimal HighestPrice { get; set; }
        public List<PriceEntryDto> Entries { get; set; } = new();
    }

    public class PriceEntryDto
    {
        public string EquipmentType { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public DateTime LastUpdated { get; set; }
    }

    public class CategoryStatisticsDto
    {
        public string Category { get; set; } = string.Empty;
        public decimal AverageMinPrice { get; set; }
        public decimal AverageMaxPrice { get; set; }
        public decimal LowestPrice { get; set; }
        public decimal HighestPrice { get; set; }
        public int NumberOfEntries { get; set; }
        public List<string> MostCommonTypes { get; set; } = new();
    }

    // ── Price Management ViewModels ───────────────────────────
    public class PriceManagementIndexViewModel
    {
        public List<CategorySummary> Categories { get; set; } = new();
        public List<IT15_HotelSafe.Models.EquipmentPriceRange> AllPriceRanges { get; set; } = new();
    }

    public class CategorySummary
    {
        public string Category { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal AverageMin { get; set; }
        public decimal AverageMax { get; set; }
        public DateTime? LastUpdated { get; set; }
    }

    public class PriceBrowseViewModel
    {
        public string Category { get; set; } = string.Empty;
        public List<IT15_HotelSafe.Models.EquipmentPriceRange> PriceRanges { get; set; } = new();
        public string? SearchTerm { get; set; }
        public string SortBy { get; set; } = "EquipmentType";
        public string SortDirection { get; set; } = "asc";
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
    }

    public class PriceStatisticsViewModel
    {
        public List<CategoryStatisticsDto> CategoryStats { get; set; } = new();
        public int TotalPriceEntries { get; set; }
        public decimal OverallAverageMin { get; set; }
        public decimal OverallAverageMax { get; set; }
        public List<TopExpensiveItem> TopExpensive { get; set; } = new();
    }

    public class TopExpensiveItem
    {
        public string EquipmentType { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal MaxPrice { get; set; }
    }

    public class BulkImportResultViewModel
    {
        public int ImportedCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    public class EquipmentCostViewModel
    {
        public IT15_HotelSafe.Models.Equipment Equipment { get; set; } = null!;
        public ReplacementCostDto? CostEstimate { get; set; }
        public bool HasPriceData { get; set; }
    }

    public class ReplacementCostCalculatorViewModel
    {
        public List<EquipmentCostViewModel> EquipmentItems { get; set; } = new();
        public decimal TotalEstimatedMinCost { get; set; }
        public decimal TotalEstimatedMaxCost { get; set; }
        public int TotalEquipmentCount { get; set; }
        public int WithPriceDataCount { get; set; }
        public int WithoutPriceDataCount { get; set; }

        // Breakdown by category
        public List<CategoryCostSummary> CategoryBreakdown { get; set; } = new();

        // Breakdown by urgency
        public int DamagedCount { get; set; }
        public int RetiredCount { get; set; }
        public int PoorConditionCount { get; set; }
        public int FairConditionCount { get; set; }
        public int MaintenanceCount { get; set; }

        // Filters
        public string? FilterCategory { get; set; }
        public string? FilterStatus { get; set; }
        public string? FilterCondition { get; set; }
    }

    public class CategoryCostSummary
    {
        public string Category { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal MinCost { get; set; }
        public decimal MaxCost { get; set; }
    }
}
