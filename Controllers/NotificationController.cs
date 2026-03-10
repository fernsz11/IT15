using System.Security.Claims;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    [Authorize]
    public class NotificationController : Controller
    {
        private readonly NotificationService _notificationService;
        private readonly ApplicationDbContext _context;

        public NotificationController(NotificationService notificationService, ApplicationDbContext context)
        {
            _notificationService = notificationService;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var notifications = await _context.Notifications
                .Where(n => n.UserID == userId)
                .OrderByDescending(n => n.CreatedDate)
                .ToListAsync();
            return View(notifications);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            await _notificationService.MarkAsRead(id);
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            await _notificationService.MarkAllAsRead(userId);
            return Ok();
        }

        // #13 Accept/Decline assignment notification
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RespondToAssignment(int id, string response)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var notification = await _context.Notifications.FirstOrDefaultAsync(n => n.NotificationID == id && n.UserID == userId);
            if (notification == null) return NotFound();

            notification.ActionStatus = response; // "Accepted" or "Declined"
            notification.ActionDate = DateTime.Now;
            notification.Status = "Read";
            await _context.SaveChangesAsync();

            var userName = User.FindFirstValue("FullName") ?? "A technician";

            if (response == "Declined" && notification.RelatedEntity == "Maintenance" && notification.RelatedID.HasValue)
            {
                // Notify supervisors that assignment was declined
                await _notificationService.NotifyByRoles(
                    new[] { "Maintenance Supervisor", "Operations Manager" },
                    $"❌ {userName} declined maintenance task #{notification.RelatedID}. Please reassign.",
                    "Maintenance", notification.RelatedID.Value, excludeUserId: userId);
            }
            else if (response == "Accepted" && notification.RelatedEntity == "Maintenance" && notification.RelatedID.HasValue)
            {
                await _notificationService.NotifyByRoles(
                    new[] { "Maintenance Supervisor" },
                    $"✅ {userName} accepted maintenance task #{notification.RelatedID}.",
                    "Maintenance", notification.RelatedID.Value, excludeUserId: userId);
            }

            TempData["Success"] = response == "Accepted" ? "Assignment accepted." : "Assignment declined. Supervisor notified.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var count = await _notificationService.GetUnreadCount(userId);
            return Json(new { count });
        }

        [HttpGet]
        public async Task<IActionResult> GetRecent()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var notifications = await _notificationService.GetUserNotifications(userId, 5);
            return Json(notifications.Select(n => new
            {
                n.NotificationID,
                n.Message,
                n.RelatedEntity,
                n.RelatedID,
                n.Status,
                TimeAgo = GetTimeAgo(n.CreatedDate)
            }));
        }

        private static string GetTimeAgo(DateTime dateTime)
        {
            var span = DateTime.Now - dateTime;
            if (span.TotalMinutes < 1) return "Just now";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
            if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
            return dateTime.ToString("MMM dd");
        }
    }
}
