namespace IT15_HotelSafe.Models.ViewModels
{
    public class DashboardViewModel
    {
        // Common
        public string CurrentUserName { get; set; } = string.Empty;
        public string CurrentUserRole { get; set; } = string.Empty;
        public List<Notification> RecentNotifications { get; set; } = new();

        // Equipment stats
        public int TotalEquipment { get; set; }
        public int ActiveEquipment { get; set; }
        public int EquipmentInMaintenance { get; set; }
        public int DamagedEquipment { get; set; }
        public int RetiredEquipment { get; set; }

        // Maintenance stats
        public int PendingMaintenance { get; set; }
        public int OverdueMaintenance { get; set; }
        public int CompletedMaintenanceThisMonth { get; set; }

        // Safety & Inspection stats
        public int UpcomingInspections { get; set; }
        public int TotalInspectionsThisMonth { get; set; }
        public int PassedInspections { get; set; }
        public int FailedInspections { get; set; }
        public int ConditionalInspections { get; set; }
        public int OverdueInspections { get; set; }
        public int ActiveSafetyEquipment { get; set; }
        public int ExpiredSafetyEquipment { get; set; }

        // Compliance / Certificates
        public int ExpiringSoonCertificates { get; set; }
        public int TotalActiveCertificates { get; set; }
        public int ExpiredCertificates { get; set; }
        public int TotalComplianceRequirements { get; set; }

        // Incidents
        public int OpenIncidents { get; set; }
        public int CriticalIncidents { get; set; }
        public int ResolvedIncidentsThisMonth { get; set; }
        public int TotalIncidentsThisMonth { get; set; }

        // Admin Analytics
        public int TotalUsers { get; set; }
        public int TotalLocations { get; set; }
        public int TotalAudits { get; set; }
        public int ScheduledAudits { get; set; }

        // Chart data: Monthly trends (last 6 months)
        public List<string> MonthLabels { get; set; } = new();
        public List<int> MonthlyMaintenanceCounts { get; set; } = new();
        public List<int> MonthlyIncidentCounts { get; set; } = new();
        public List<int> MonthlyInspectionCounts { get; set; } = new();

        // Chart data: Equipment by category
        public List<string> EquipmentCategories { get; set; } = new();
        public List<int> EquipmentCategoryCounts { get; set; } = new();

        // Chart data: Incidents by severity
        public List<string> IncidentSeverityLabels { get; set; } = new();
        public List<int> IncidentSeverityCounts { get; set; } = new();

        // Safety Officer: recent inspections, due items
        public List<Inspection> RecentInspections { get; set; } = new();
        public List<SafetyEquipment> DueSafetyEquipment { get; set; } = new();
        public List<Incident> RecentIncidents { get; set; } = new();

        // Replacement Cost / Equipment Attention
        public int EquipmentNeedingReplacement { get; set; }
        public decimal EstimatedReplacementMinCost { get; set; }
        public decimal EstimatedReplacementMaxCost { get; set; }
        public List<Equipment> RecentDamagedEquipment { get; set; } = new();

        // Activity Feed (#6)
        public List<ActivityFeedItem> ActivityFeed { get; set; } = new();
    }

    // Activity Feed Item
    public class ActivityFeedItem
    {
        public string Icon { get; set; } = "";
        public string Color { get; set; } = "secondary";
        public string Text { get; set; } = "";
        public DateTime Timestamp { get; set; }
        public string? Url { get; set; }
    }
}
