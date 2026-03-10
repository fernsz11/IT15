using IT15_HotelSafe.Models;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await context.Database.MigrateAsync();

        // ── Ensure Super Admin always exists ───────────────────
        var superAdminExists = await context.Users_HotelSafe
            .AnyAsync(u => u.Role == "Super Admin");

        if (!superAdminExists)
        {
            var superAdminPassword = BCrypt.Net.BCrypt.HashPassword("SuperAdmin@123");
            context.Users_HotelSafe.Add(new User
            {
                Username = "superadmin",
                PasswordHash = superAdminPassword,
                Email = "superadmin@hotelsafe.com",
                FirstName = "Super",
                LastName = "Admin",
                Role = "Super Admin",
                IsActive = true,
                CreatedDate = DateTime.Now
            });
            await context.SaveChangesAsync();
        }

        // Only seed remaining data if no other users exist
        if (await context.Users_HotelSafe.CountAsync() > 1)
        {
            // ── Ensure Equipment Price Ranges exist even if DB was already seeded ──
            if (!await context.EquipmentPriceRanges.AnyAsync())
            {
                await SeedPriceRangesAsync(context);
            }
            return;
        }

        // ── Users ──────────────────────────────────────────────
        var adminPassword = BCrypt.Net.BCrypt.HashPassword("Admin@123");
        var managerPassword = BCrypt.Net.BCrypt.HashPassword("Manager@123");
        var staffPassword = BCrypt.Net.BCrypt.HashPassword("Staff@123");

        var existingSuperAdmin = await context.Users_HotelSafe
            .FirstAsync(u => u.Role == "Super Admin");

        var newUsers = new List<User>
        {
            new()
            {
                Username = "admin",
                PasswordHash = adminPassword,
                Email = "admin@hotelsafe.com",
                FirstName = "System",
                LastName = "Administrator",
                Role = "Admin",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "opsmanager",
                PasswordHash = managerPassword,
                Email = "opsmanager@hotelsafe.com",
                FirstName = "John",
                LastName = "Rivera",
                Role = "Operations Manager",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "maintsupervisor",
                PasswordHash = staffPassword,
                Email = "maintsupervisor@hotelsafe.com",
                FirstName = "Jane",
                LastName = "Doe",
                Role = "Maintenance Supervisor",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "technician1",
                PasswordHash = staffPassword,
                Email = "technician1@hotelsafe.com",
                FirstName = "Mark",
                LastName = "Smith",
                Role = "Maintenance Technician",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "safety",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Safety@123"),
                Email = "safety@hotelsafe.com",
                FirstName = "Anna",
                LastName = "Torres",
                Role = "Safety Officer",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "housekeeping",
                PasswordHash = staffPassword,
                Email = "housekeeping@hotelsafe.com",
                FirstName = "Maria",
                LastName = "Santos",
                Role = "Housekeeping Manager",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "gm",
                PasswordHash = managerPassword,
                Email = "gm@hotelsafe.com",
                FirstName = "Robert",
                LastName = "Cruz",
                Role = "General Manager",
                IsActive = true,
                CreatedDate = DateTime.Now
            },
            new()
            {
                Username = "auditor",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Auditor@123"),
                Email = "auditor@hotelsafe.com",
                FirstName = "Carlos",
                LastName = "Reyes",
                Role = "Auditor",
                IsActive = true,
                CreatedDate = DateTime.Now
            }
        };

        context.Users_HotelSafe.AddRange(newUsers);
        await context.SaveChangesAsync();

        // Build combined list so existing index references (users[1]..users[8]) still work
        var users = new List<User> { existingSuperAdmin };
        users.AddRange(newUsers);

        // ── Locations ──────────────────────────────────────────
        var locations = new List<Location>
        {
            new() { LocationName = "Main Lobby", LocationType = "Common Area", Building = "Main Building", Floor = 1, Description = "Hotel main entrance and reception" },
            new() { LocationName = "Restaurant Kitchen", LocationType = "Kitchen", Building = "Main Building", Floor = 1, Description = "Main restaurant kitchen area" },
            new() { LocationName = "Rooftop Pool", LocationType = "Recreation", Building = "Main Building", Floor = 8, Description = "Rooftop swimming pool area" },
            new() { LocationName = "Basement Parking", LocationType = "Parking", Building = "Main Building", Floor = -1, Description = "Underground parking garage" },
            new() { LocationName = "Presidential Suite", LocationType = "Guest Room", Building = "Tower A", Floor = 10, Description = "Premium suite with panoramic view" },
            new() { LocationName = "Conference Hall A", LocationType = "Event Hall", Building = "Main Building", Floor = 2, Description = "Large conference hall, capacity 200" },
            new() { LocationName = "Spa & Wellness Center", LocationType = "Recreation", Building = "Tower B", Floor = 1, Description = "Full-service spa and wellness" },
            new() { LocationName = "Laundry Room", LocationType = "Service", Building = "Main Building", Floor = -1, Description = "Industrial laundry facility" },
            new() { LocationName = "Server Room", LocationType = "Utility", Building = "Main Building", Floor = -1, Description = "IT infrastructure and networking" },
            new() { LocationName = "Gym & Fitness Center", LocationType = "Recreation", Building = "Tower B", Floor = 2, Description = "Fully equipped fitness center" }
        };

        context.Locations.AddRange(locations);
        await context.SaveChangesAsync();

        // ── Equipment ──────────────────────────────────────────
        var equipment = new List<Equipment>
        {
            new() { EquipmentName = "Central HVAC Unit 1", Category = "HVAC", SerialNumber = "HVAC-2024-001", PurchaseDate = new DateTime(2023, 3, 15), Status = "Active", Condition = "Good", LocationID = locations[0].LocationID },
            new() { EquipmentName = "Commercial Oven", Category = "Kitchen", SerialNumber = "KIT-2024-001", PurchaseDate = new DateTime(2023, 6, 10), Status = "Active", Condition = "Good", LocationID = locations[1].LocationID },
            new() { EquipmentName = "Pool Filtration System", Category = "Water System", SerialNumber = "WTR-2024-001", PurchaseDate = new DateTime(2023, 1, 20), Status = "Active", Condition = "Good", LocationID = locations[2].LocationID },
            new() { EquipmentName = "Parking Barrier Gate", Category = "Security", SerialNumber = "SEC-2024-001", PurchaseDate = new DateTime(2023, 8, 5), Status = "Active", Condition = "Good", LocationID = locations[3].LocationID },
            new() { EquipmentName = "Elevator A", Category = "Elevator", SerialNumber = "ELV-2024-001", PurchaseDate = new DateTime(2022, 11, 1), Status = "Active", Condition = "Good", LocationID = locations[0].LocationID },
            new() { EquipmentName = "Elevator B", Category = "Elevator", SerialNumber = "ELV-2024-002", PurchaseDate = new DateTime(2022, 11, 1), Status = "Under Maintenance", Condition = "Fair", LocationID = locations[0].LocationID },
            new() { EquipmentName = "Backup Generator", Category = "Electrical", SerialNumber = "GEN-2024-001", PurchaseDate = new DateTime(2022, 5, 20), Status = "Active", Condition = "Good", LocationID = locations[8].LocationID },
            new() { EquipmentName = "Industrial Washing Machine", Category = "Laundry", SerialNumber = "LDR-2024-001", PurchaseDate = new DateTime(2023, 4, 12), Status = "Active", Condition = "Good", LocationID = locations[7].LocationID },
            new() { EquipmentName = "CCTV System", Category = "Security", SerialNumber = "SEC-2024-002", PurchaseDate = new DateTime(2023, 2, 1), Status = "Active", Condition = "Good", LocationID = locations[0].LocationID },
            new() { EquipmentName = "Fire Alarm Panel", Category = "Fire Safety", SerialNumber = "FIR-2024-001", PurchaseDate = new DateTime(2022, 9, 15), Status = "Active", Condition = "Good", LocationID = locations[0].LocationID },
            new() { EquipmentName = "Air Conditioning Unit - Spa", Category = "HVAC", SerialNumber = "HVAC-2024-002", PurchaseDate = new DateTime(2023, 7, 1), Status = "Active", Condition = "Good", LocationID = locations[6].LocationID },
            new() { EquipmentName = "Treadmill Pro X500", Category = "Gym", SerialNumber = "GYM-2024-001", PurchaseDate = new DateTime(2024, 1, 10), Status = "Active", Condition = "Excellent", LocationID = locations[9].LocationID }
        };

        context.Equipment.AddRange(equipment);
        await context.SaveChangesAsync();

        // ── Safety Equipment ───────────────────────────────────
        var safetyEquipment = new List<SafetyEquipment>
        {
            new() { EquipmentID = equipment[9].EquipmentID, TypeName = "Fire Alarm Panel", ExpiryDate = new DateTime(2026, 9, 15), LastInspectionDate = new DateTime(2024, 9, 15), NextInspectionDate = new DateTime(2025, 3, 15), Status = "Active" },
            new() { EquipmentID = equipment[3].EquipmentID, TypeName = "Access Control Gate", ExpiryDate = null, LastInspectionDate = new DateTime(2024, 8, 1), NextInspectionDate = new DateTime(2025, 2, 1), Status = "Active" },
            new() { EquipmentID = equipment[8].EquipmentID, TypeName = "Surveillance System", ExpiryDate = null, LastInspectionDate = new DateTime(2024, 10, 1), NextInspectionDate = new DateTime(2025, 4, 1), Status = "Active" }
        };

        context.SafetyEquipment.AddRange(safetyEquipment);
        await context.SaveChangesAsync();

        // ── Compliance Requirements ────────────────────────────
        var compliance = new List<Compliance>
        {
            new() { ComplianceName = "Fire Safety Inspection", RegulatoryBody = "Fire Department", FrequencyDays = 365, IsMandatory = true, Description = "Annual fire safety inspection and equipment check" },
            new() { ComplianceName = "Elevator Safety Certificate", RegulatoryBody = "Building Safety Authority", FrequencyDays = 180, IsMandatory = true, Description = "Bi-annual elevator safety certification" },
            new() { ComplianceName = "Pool Water Quality", RegulatoryBody = "Health Department", FrequencyDays = 30, IsMandatory = true, Description = "Monthly pool water quality testing" },
            new() { ComplianceName = "Food Safety Audit", RegulatoryBody = "Food & Drug Administration", FrequencyDays = 90, IsMandatory = true, Description = "Quarterly kitchen and restaurant food safety audit" },
            new() { ComplianceName = "Electrical Safety Inspection", RegulatoryBody = "Electrical Safety Board", FrequencyDays = 365, IsMandatory = true, Description = "Annual electrical systems and wiring inspection" },
            new() { ComplianceName = "HVAC Air Quality Test", RegulatoryBody = "Environmental Agency", FrequencyDays = 180, IsMandatory = false, Description = "Bi-annual HVAC and indoor air quality testing" }
        };

        context.Compliance.AddRange(compliance);
        await context.SaveChangesAsync();

        // ── Certificates ───────────────────────────────────────
        var certificates = new List<Certificate>
        {
            new() { ComplianceID = compliance[0].ComplianceID, CertificateNumber = "FIRE-2024-001", IssueDate = new DateTime(2024, 6, 1), ExpiryDate = new DateTime(2025, 6, 1), Status = "Active", DocumentPath = null },
            new() { ComplianceID = compliance[1].ComplianceID, CertificateNumber = "ELEV-2024-001", IssueDate = new DateTime(2024, 7, 15), ExpiryDate = new DateTime(2025, 1, 15), Status = "Expiring Soon", DocumentPath = null },
            new() { ComplianceID = compliance[2].ComplianceID, CertificateNumber = "POOL-2024-012", IssueDate = new DateTime(2024, 12, 1), ExpiryDate = new DateTime(2025, 1, 1), Status = "Active", DocumentPath = null },
            new() { ComplianceID = compliance[4].ComplianceID, CertificateNumber = "ELEC-2024-001", IssueDate = new DateTime(2024, 3, 10), ExpiryDate = new DateTime(2025, 3, 10), Status = "Active", DocumentPath = null }
        };

        context.Certificates.AddRange(certificates);
        await context.SaveChangesAsync();

        // ── Sample Maintenance Records ─────────────────────────
        var maintenance = new List<Maintenance>
        {
            new() { MaintenanceType = "Preventive", Description = "Quarterly HVAC filter replacement and system check", ScheduledDate = DateTime.Now.AddDays(7), CompletedDate = null, Status = "Scheduled", EquipmentID = equipment[0].EquipmentID, AssignedTo = users[4].UserID },
            new() { MaintenanceType = "Corrective", Description = "Elevator B motor repair - unusual noise reported", ScheduledDate = DateTime.Now.AddDays(-2), CompletedDate = null, Status = "In Progress", EquipmentID = equipment[5].EquipmentID, AssignedTo = users[4].UserID },
            new() { MaintenanceType = "Preventive", Description = "Generator monthly test run and fuel check", ScheduledDate = DateTime.Now.AddDays(14), CompletedDate = null, Status = "Scheduled", EquipmentID = equipment[6].EquipmentID, AssignedTo = users[3].UserID },
            new() { MaintenanceType = "Preventive", Description = "Pool filtration system cleaning", ScheduledDate = DateTime.Now.AddDays(-10), CompletedDate = DateTime.Now.AddDays(-9), Status = "Completed", EquipmentID = equipment[2].EquipmentID, AssignedTo = users[4].UserID }
        };

        context.Maintenance.AddRange(maintenance);
        await context.SaveChangesAsync();

        // ── Sample Inspections ─────────────────────────────────
        var inspections = new List<Inspection>
        {
            new() { InspectionType = "Safety", InspectionDate = DateTime.Now.AddDays(-30), Result = "Pass", Findings = "All fire safety equipment operational. Fire exits clear.", NextInspectionDate = DateTime.Now.AddDays(335), EquipmentID = equipment[9].EquipmentID, InspectedBy = users[5].UserID },
            new() { InspectionType = "Routine", InspectionDate = DateTime.Now.AddDays(-15), Result = "Pass", Findings = "CCTV system recording properly. All cameras functional.", NextInspectionDate = DateTime.Now.AddDays(75), EquipmentID = equipment[8].EquipmentID, InspectedBy = users[5].UserID },
            new() { InspectionType = "Safety", InspectionDate = DateTime.Now.AddDays(-5), Result = "Conditional", Findings = "Elevator B requires motor bearing replacement. Safe for limited use.", NextInspectionDate = DateTime.Now.AddDays(25), EquipmentID = equipment[5].EquipmentID, InspectedBy = users[5].UserID }
        };

        context.Inspections.AddRange(inspections);
        await context.SaveChangesAsync();

        // ── Sample Incidents ───────────────────────────────────
        var incidents = new List<Incident>
        {
            new() { IncidentDate = DateTime.Now.AddDays(-20), Description = "Minor water leak detected near pool filtration room ceiling.", Severity = "Minor", Status = "Resolved", LocationID = locations[2].LocationID, EquipmentID = equipment[2].EquipmentID, ReportedBy = users[4].UserID },
            new() { IncidentDate = DateTime.Now.AddDays(-3), Description = "Elevator B making grinding noise during operation between floors 5-7.", Severity = "Major", Status = "Under Investigation", LocationID = locations[0].LocationID, EquipmentID = equipment[5].EquipmentID, ReportedBy = users[3].UserID }
        };

        context.Incidents.AddRange(incidents);
        await context.SaveChangesAsync();

        // ── Sample Audits ──────────────────────────────────────
        var audits = new List<Audit>
        {
            new() { AuditType = "Internal", AuditDate = DateTime.Now.AddDays(-60), Scope = "Fire Safety Systems", Findings = "All fire extinguishers serviced. Emergency lighting functional. Fire doors properly maintained.", Severity = "Low", Status = "Completed", AuditorID = users[8].UserID },
            new() { AuditType = "External", AuditDate = DateTime.Now.AddDays(30), Scope = "Annual Regulatory Compliance Review", Findings = null, Severity = "Medium", Status = "Scheduled", AuditorID = users[8].UserID }
        };

        context.Audits.AddRange(audits);
        await context.SaveChangesAsync();

        // ── Notifications ──────────────────────────────────────
        var notifications = new List<Notification>
        {
            new() { UserID = users[1].UserID, Message = "🔧 Elevator B maintenance is in progress. Assigned to technician.", RelatedEntity = "Maintenance", RelatedID = maintenance[1].MaintenanceID, Status = "Unread", CreatedDate = DateTime.Now.AddHours(-2) },
            new() { UserID = users[1].UserID, Message = "⚠️ Certificate ELEV-2024-001 is expiring soon. Please renew.", RelatedEntity = "Certificate", RelatedID = certificates[1].CertificateID, Status = "Unread", CreatedDate = DateTime.Now.AddDays(-1) },
            new() { UserID = users[2].UserID, Message = "🚨 Major incident reported: Elevator B grinding noise.", RelatedEntity = "Incident", RelatedID = incidents[1].IncidentID, Status = "Unread", CreatedDate = DateTime.Now.AddDays(-3) },
            new() { UserID = users[4].UserID, Message = "📅 HVAC filter replacement scheduled in 7 days.", RelatedEntity = "Maintenance", RelatedID = maintenance[0].MaintenanceID, Status = "Unread", CreatedDate = DateTime.Now.AddDays(-1) }
        };

        context.Notifications.AddRange(notifications);
        await context.SaveChangesAsync();

        // ── Equipment Price Ranges ─────────────────────────────
        if (!await context.EquipmentPriceRanges.AnyAsync())
        {
            await SeedPriceRangesAsync(context);
        }
    }

    private static async Task SeedPriceRangesAsync(ApplicationDbContext context)
    {
        var priceRanges = new List<EquipmentPriceRange>
        {
            // Kitchen Equipment
            new() { Category = "Kitchen Equipment", EquipmentType = "Industrial Refrigerator", MinPrice = 50000, MaxPrice = 150000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Kitchen Equipment", EquipmentType = "Commercial Oven", MinPrice = 30000, MaxPrice = 100000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Kitchen Equipment", EquipmentType = "Dishwasher (Commercial)", MinPrice = 80000, MaxPrice = 200000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Kitchen Equipment", EquipmentType = "Deep Fryer", MinPrice = 15000, MaxPrice = 45000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Kitchen Equipment", EquipmentType = "Food Processor", MinPrice = 10000, MaxPrice = 35000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },

            // HVAC
            new() { Category = "HVAC", EquipmentType = "Split-Type AC 1.5HP", MinPrice = 25000, MaxPrice = 40000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "HVAC", EquipmentType = "Split-Type AC 2.5HP", MinPrice = 40000, MaxPrice = 65000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "HVAC", EquipmentType = "Central AC System", MinPrice = 200000, MaxPrice = 500000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "HVAC", EquipmentType = "Exhaust Fan (Industrial)", MinPrice = 8000, MaxPrice = 20000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },

            // Safety Equipment
            new() { Category = "Safety Equipment", EquipmentType = "Fire Extinguisher 5kg CO2", MinPrice = 1500, MaxPrice = 3500, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Safety Equipment", EquipmentType = "Fire Alarm System", MinPrice = 15000, MaxPrice = 50000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Safety Equipment", EquipmentType = "Emergency Light", MinPrice = 1000, MaxPrice = 3000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Safety Equipment", EquipmentType = "Smoke Detector", MinPrice = 800, MaxPrice = 2500, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Safety Equipment", EquipmentType = "Fire Sprinkler System (per room)", MinPrice = 5000, MaxPrice = 15000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },

            // Housekeeping Equipment
            new() { Category = "Housekeeping Equipment", EquipmentType = "Vacuum Cleaner (Industrial)", MinPrice = 15000, MaxPrice = 40000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Housekeeping Equipment", EquipmentType = "Floor Polisher", MinPrice = 20000, MaxPrice = 60000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Housekeeping Equipment", EquipmentType = "Carpet Cleaner", MinPrice = 25000, MaxPrice = 70000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "Housekeeping Equipment", EquipmentType = "Linen Cart", MinPrice = 5000, MaxPrice = 15000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },

            // FF&E (Furniture, Fixtures, Equipment)
            new() { Category = "FF&E", EquipmentType = "Bed (Queen Size with Mattress)", MinPrice = 15000, MaxPrice = 40000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "FF&E", EquipmentType = "Office Desk", MinPrice = 5000, MaxPrice = 20000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "FF&E", EquipmentType = "Reception Counter", MinPrice = 30000, MaxPrice = 100000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
            new() { Category = "FF&E", EquipmentType = "Lobby Sofa Set", MinPrice = 40000, MaxPrice = 150000, Currency = "PHP", Condition = "New", Source = "Market Research 2026", LastUpdated = DateTime.Now, IsActive = true },
        };

        context.EquipmentPriceRanges.AddRange(priceRanges);
        await context.SaveChangesAsync();
    }
}
