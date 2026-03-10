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
    public class ComplianceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly NotificationService _notificationService;

        public ComplianceController(ApplicationDbContext context, IWebHostEnvironment env, NotificationService notificationService)
        {
            _context = context;
            _env = env;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var compliance = await _context.Compliance
                .Include(c => c.Certificates)
                .ToListAsync();

            ViewBag.TotalRequirements = compliance.Count;
            ViewBag.ActiveCertificates = await _context.Certificates.CountAsync(c => c.Status == "Active");
            ViewBag.ExpiringSoon = await _context.Certificates.CountAsync(c => c.ExpiryDate <= today.AddDays(30) && c.ExpiryDate >= today && c.Status == "Active");
            ViewBag.Expired = await _context.Certificates.CountAsync(c => c.ExpiryDate < today || c.Status == "Expired");

            return View(compliance);
        }

        public async Task<IActionResult> Certificates(string? status = null)
        {
            var query = _context.Certificates
                .Include(c => c.Compliance)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(c => c.Status == status);

            var certificates = await query.OrderByDescending(c => c.IssueDate).ToListAsync();
            return View(certificates);
        }

        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> CreateRequirement()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> CreateRequirement(Compliance compliance)
        {
            if (ModelState.IsValid)
            {
                _context.Compliance.Add(compliance);
                await _context.SaveChangesAsync();

                var creatorName = User.FindFirstValue("FullName") ?? "A safety officer";
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

                // Notify Admin, General Manager, Ops Manager of new compliance requirement
                await _notificationService.NotifyByRoles(
                    new[] { "Admin", "General Manager", "Operations Manager", "Auditor" },
                    $"📜 New compliance requirement created by {creatorName}: {compliance.ComplianceName} ({compliance.RegulatoryBody}){(compliance.IsMandatory ? " — MANDATORY" : "")}.",
                    "Compliance", compliance.ComplianceID, excludeUserId: userId);

                TempData["Success"] = "Compliance requirement created successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(compliance);
        }

        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> UploadCertificate(int? complianceId = null)
        {
            ViewBag.Compliance = await _context.Compliance.ToListAsync();
            ViewBag.SelectedCompliance = complianceId;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> UploadCertificate(Certificate certificate, IFormFile? document)
        {
            if (ModelState.IsValid)
            {
                if (document != null && document.Length > 0)
                {
                    var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "certificates");
                    Directory.CreateDirectory(uploadsFolder);
                    var fileName = $"{Guid.NewGuid()}_{document.FileName}";
                    var filePath = Path.Combine(uploadsFolder, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await document.CopyToAsync(stream);
                    certificate.DocumentPath = $"/uploads/certificates/{fileName}";
                }

                _context.Certificates.Add(certificate);
                await _context.SaveChangesAsync();

                var uploaderName = User.FindFirstValue("FullName") ?? "A safety officer";
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var complianceName = (await _context.Compliance.FindAsync(certificate.ComplianceID))?.ComplianceName ?? "Compliance";

                // Notify Admin, General Manager, Auditor of new certificate
                await _notificationService.NotifyByRoles(
                    new[] { "Admin", "General Manager", "Auditor" },
                    $"📄 New certificate uploaded by {uploaderName} for {complianceName}: #{certificate.CertificateNumber}. Expires: {certificate.ExpiryDate:MMM dd, yyyy}.",
                    "Compliance", certificate.ComplianceID, excludeUserId: userId);

                TempData["Success"] = "Certificate uploaded successfully.";
                return RedirectToAction(nameof(Certificates));
            }

            ViewBag.Compliance = await _context.Compliance.ToListAsync();
            return View(certificate);
        }

        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> DeleteRequirement(int id)
        {
            var compliance = await _context.Compliance
                .Include(c => c.Certificates)
                .FirstOrDefaultAsync(c => c.ComplianceID == id);
            if (compliance == null) return NotFound();
            return View(compliance);
        }

        [HttpPost, ActionName("DeleteRequirement")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> DeleteRequirementConfirmed(int id)
        {
            var compliance = await _context.Compliance.FindAsync(id);
            if (compliance == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            compliance.IsDeleted = true;
            compliance.DeletedDate = DateTime.Now;
            compliance.DeletedBy = userId;
            _context.Update(compliance);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Compliance requirement archived successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> DeleteCertificate(int id)
        {
            var certificate = await _context.Certificates
                .Include(c => c.Compliance)
                .FirstOrDefaultAsync(c => c.CertificateID == id);
            if (certificate == null) return NotFound();
            return View(certificate);
        }

        [HttpPost, ActionName("DeleteCertificate")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin,Safety Officer")]
        public async Task<IActionResult> DeleteCertificateConfirmed(int id)
        {
            var certificate = await _context.Certificates.FindAsync(id);
            if (certificate == null) return NotFound();

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            certificate.IsDeleted = true;
            certificate.DeletedDate = DateTime.Now;
            certificate.DeletedBy = userId;
            _context.Update(certificate);

            await _context.SaveChangesAsync();
            TempData["Success"] = "Certificate archived successfully.";
            return RedirectToAction(nameof(Certificates));
        }
    }
}
