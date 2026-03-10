using System.Security.Claims;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    [Authorize(Roles = "Super Admin,Admin")]
    public class ArchiveController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ArchiveController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? entity = null, string? search = null, string? sort = null)
        {
            entity ??= "Equipment";
            ViewBag.SelectedEntity = entity;
            ViewBag.SearchQuery = search ?? "";
            ViewBag.Sort = sort ?? "newest";

            // Count archived items per entity (unfiltered counts for tabs)
            ViewBag.EquipmentCount = await _context.Equipment.IgnoreQueryFilters().CountAsync(e => e.IsDeleted);
            ViewBag.MaintenanceCount = await _context.Maintenance.IgnoreQueryFilters().CountAsync(m => m.IsDeleted);
            ViewBag.InspectionCount = await _context.Inspections.IgnoreQueryFilters().CountAsync(i => i.IsDeleted);
            ViewBag.IncidentCount = await _context.Incidents.IgnoreQueryFilters().CountAsync(i => i.IsDeleted);
            ViewBag.AuditCount = await _context.Audits.IgnoreQueryFilters().CountAsync(a => a.IsDeleted);
            ViewBag.ComplianceCount = await _context.Compliance.IgnoreQueryFilters().CountAsync(c => c.IsDeleted);
            ViewBag.CertificateCount = await _context.Certificates.IgnoreQueryFilters().CountAsync(c => c.IsDeleted);

            bool ascending = sort == "oldest";
            var q = search?.Trim().ToLower();

            switch (entity.ToLower())
            {
                case "maintenance":
                    var maintenanceQuery = _context.Maintenance.IgnoreQueryFilters()
                        .Where(m => m.IsDeleted)
                        .Include(m => m.Equipment)
                        .Include(m => m.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        maintenanceQuery = maintenanceQuery.Where(m =>
                            m.MaintenanceType.ToLower().Contains(q) ||
                            m.Description.ToLower().Contains(q) ||
                            m.Status.ToLower().Contains(q) ||
                            (m.Equipment != null && m.Equipment.EquipmentName.ToLower().Contains(q)));
                    ViewBag.ArchivedMaintenance = await (ascending
                        ? maintenanceQuery.OrderBy(m => m.DeletedDate)
                        : maintenanceQuery.OrderByDescending(m => m.DeletedDate)).ToListAsync();
                    break;

                case "inspection":
                    var inspectionQuery = _context.Inspections.IgnoreQueryFilters()
                        .Where(i => i.IsDeleted)
                        .Include(i => i.Equipment)
                        .Include(i => i.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        inspectionQuery = inspectionQuery.Where(i =>
                            i.InspectionType.ToLower().Contains(q) ||
                            i.Result.ToLower().Contains(q) ||
                            (i.Equipment != null && i.Equipment.EquipmentName.ToLower().Contains(q)));
                    ViewBag.ArchivedInspections = await (ascending
                        ? inspectionQuery.OrderBy(i => i.DeletedDate)
                        : inspectionQuery.OrderByDescending(i => i.DeletedDate)).ToListAsync();
                    break;

                case "incident":
                    var incidentQuery = _context.Incidents.IgnoreQueryFilters()
                        .Where(i => i.IsDeleted)
                        .Include(i => i.Location)
                        .Include(i => i.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        incidentQuery = incidentQuery.Where(i =>
                            i.Description.ToLower().Contains(q) ||
                            i.Severity.ToLower().Contains(q) ||
                            i.Status.ToLower().Contains(q) ||
                            (i.Location != null && i.Location.LocationName.ToLower().Contains(q)));
                    ViewBag.ArchivedIncidents = await (ascending
                        ? incidentQuery.OrderBy(i => i.DeletedDate)
                        : incidentQuery.OrderByDescending(i => i.DeletedDate)).ToListAsync();
                    break;

                case "audit":
                    var auditQuery = _context.Audits.IgnoreQueryFilters()
                        .Where(a => a.IsDeleted)
                        .Include(a => a.Auditor)
                        .Include(a => a.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        auditQuery = auditQuery.Where(a =>
                            a.AuditType.ToLower().Contains(q) ||
                            a.Scope.ToLower().Contains(q) ||
                            a.Status.ToLower().Contains(q) ||
                            (a.Auditor != null && a.Auditor.FullName.ToLower().Contains(q)));
                    ViewBag.ArchivedAudits = await (ascending
                        ? auditQuery.OrderBy(a => a.DeletedDate)
                        : auditQuery.OrderByDescending(a => a.DeletedDate)).ToListAsync();
                    break;

                case "compliance":
                    var complianceQuery = _context.Compliance.IgnoreQueryFilters()
                        .Where(c => c.IsDeleted)
                        .Include(c => c.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        complianceQuery = complianceQuery.Where(c =>
                            c.ComplianceName.ToLower().Contains(q) ||
                            c.RegulatoryBody.ToLower().Contains(q));
                    ViewBag.ArchivedCompliance = await (ascending
                        ? complianceQuery.OrderBy(c => c.DeletedDate)
                        : complianceQuery.OrderByDescending(c => c.DeletedDate)).ToListAsync();
                    break;

                case "certificate":
                    var certificateQuery = _context.Certificates.IgnoreQueryFilters()
                        .Where(c => c.IsDeleted)
                        .Include(c => c.Compliance)
                        .Include(c => c.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        certificateQuery = certificateQuery.Where(c =>
                            c.CertificateNumber.ToLower().Contains(q) ||
                            c.Status.ToLower().Contains(q) ||
                            (c.Compliance != null && c.Compliance.ComplianceName.ToLower().Contains(q)));
                    ViewBag.ArchivedCertificates = await (ascending
                        ? certificateQuery.OrderBy(c => c.DeletedDate)
                        : certificateQuery.OrderByDescending(c => c.DeletedDate)).ToListAsync();
                    break;

                default: // Equipment
                    var equipmentQuery = _context.Equipment.IgnoreQueryFilters()
                        .Where(e => e.IsDeleted)
                        .Include(e => e.Location)
                        .Include(e => e.DeletedByUser)
                        .AsQueryable();
                    if (!string.IsNullOrEmpty(q))
                        equipmentQuery = equipmentQuery.Where(e =>
                            e.EquipmentName.ToLower().Contains(q) ||
                            e.Category.ToLower().Contains(q) ||
                            (e.SerialNumber != null && e.SerialNumber.ToLower().Contains(q)) ||
                            (e.Location != null && e.Location.LocationName.ToLower().Contains(q)));
                    ViewBag.ArchivedEquipment = await (ascending
                        ? equipmentQuery.OrderBy(e => e.DeletedDate)
                        : equipmentQuery.OrderByDescending(e => e.DeletedDate)).ToListAsync();
                    break;
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(string entityType, int id)
        {
            switch (entityType.ToLower())
            {
                case "equipment":
                    var equipment = await _context.Equipment.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.EquipmentID == id && e.IsDeleted);
                    if (equipment == null) return NotFound();
                    equipment.IsDeleted = false;
                    equipment.DeletedDate = null;
                    equipment.DeletedBy = null;
                    break;
                case "maintenance":
                    var maintenance = await _context.Maintenance.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.MaintenanceID == id && m.IsDeleted);
                    if (maintenance == null) return NotFound();
                    maintenance.IsDeleted = false;
                    maintenance.DeletedDate = null;
                    maintenance.DeletedBy = null;
                    break;
                case "inspection":
                    var inspection = await _context.Inspections.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.InspectionID == id && i.IsDeleted);
                    if (inspection == null) return NotFound();
                    inspection.IsDeleted = false;
                    inspection.DeletedDate = null;
                    inspection.DeletedBy = null;
                    break;
                case "incident":
                    var incident = await _context.Incidents.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.IncidentID == id && i.IsDeleted);
                    if (incident == null) return NotFound();
                    incident.IsDeleted = false;
                    incident.DeletedDate = null;
                    incident.DeletedBy = null;
                    break;
                case "audit":
                    var audit = await _context.Audits.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.AuditID == id && a.IsDeleted);
                    if (audit == null) return NotFound();
                    audit.IsDeleted = false;
                    audit.DeletedDate = null;
                    audit.DeletedBy = null;
                    break;
                case "compliance":
                    var compliance = await _context.Compliance.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ComplianceID == id && c.IsDeleted);
                    if (compliance == null) return NotFound();
                    compliance.IsDeleted = false;
                    compliance.DeletedDate = null;
                    compliance.DeletedBy = null;
                    break;
                case "certificate":
                    var certificate = await _context.Certificates.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.CertificateID == id && c.IsDeleted);
                    if (certificate == null) return NotFound();
                    certificate.IsDeleted = false;
                    certificate.DeletedDate = null;
                    certificate.DeletedBy = null;
                    break;
                default:
                    return NotFound();
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"{entityType} restored successfully.";
            return RedirectToAction(nameof(Index), new { entity = entityType });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(string entityType, int id)
        {
            try
            {
                switch (entityType.ToLower())
                {
                    case "equipment":
                        var equipment = await _context.Equipment.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.EquipmentID == id && e.IsDeleted);
                        if (equipment == null) return NotFound();
                        _context.Equipment.Remove(equipment);
                        break;
                    case "maintenance":
                        var maintenance = await _context.Maintenance.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.MaintenanceID == id && m.IsDeleted);
                        if (maintenance == null) return NotFound();
                        _context.Maintenance.Remove(maintenance);
                        break;
                    case "inspection":
                        var inspection = await _context.Inspections.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.InspectionID == id && i.IsDeleted);
                        if (inspection == null) return NotFound();
                        _context.Inspections.Remove(inspection);
                        break;
                    case "incident":
                        var incident = await _context.Incidents.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.IncidentID == id && i.IsDeleted);
                        if (incident == null) return NotFound();
                        _context.Incidents.Remove(incident);
                        break;
                    case "audit":
                        var audit = await _context.Audits.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.AuditID == id && a.IsDeleted);
                        if (audit == null) return NotFound();
                        _context.Audits.Remove(audit);
                        break;
                    case "compliance":
                        var compliance = await _context.Compliance.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.ComplianceID == id && c.IsDeleted);
                        if (compliance == null) return NotFound();
                        _context.Compliance.Remove(compliance);
                        break;
                    case "certificate":
                        var certificate = await _context.Certificates.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.CertificateID == id && c.IsDeleted);
                        if (certificate == null) return NotFound();
                        _context.Certificates.Remove(certificate);
                        break;
                    default:
                        return NotFound();
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = $"{entityType} permanently deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"Cannot delete this {entityType.ToLower()} because it has related records. Remove or reassign related records first.";
            }

            return RedirectToAction(nameof(Index), new { entity = entityType });
        }
    }
}
