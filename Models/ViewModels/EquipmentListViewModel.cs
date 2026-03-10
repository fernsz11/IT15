namespace IT15_HotelSafe.Models.ViewModels
{
    public class EquipmentListViewModel
    {
        public List<Equipment> Equipment { get; set; } = new();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int PageSize { get; set; } = 10;
        public int TotalItems { get; set; }
        public string? SearchTerm { get; set; }
        public string? FilterCategory { get; set; }
        public string? FilterStatus { get; set; }
        public int? FilterLocation { get; set; }
        public string SortBy { get; set; } = "EquipmentName";
        public string SortDirection { get; set; } = "asc";
    }
}
