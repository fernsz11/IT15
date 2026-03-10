using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;

        public NotificationService(ApplicationDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<int> CreateNotification(int userId, string message, string? relatedEntity = null, int? relatedId = null)
        {
            var notification = new Notification
            {
                UserID = userId,
                Message = message,
                RelatedEntity = relatedEntity,
                RelatedID = relatedId,
                Status = "Pending",
                CreatedDate = DateTime.Now
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // Send email notification
            try
            {
                var user = await _context.Users_HotelSafe.FindAsync(userId);
                if (user != null && !string.IsNullOrEmpty(user.Email))
                {
                    await _emailService.SendNotificationEmailAsync(user.Email, user.FullName, message);
                }
            }
            catch
            {
                // Email failure should not block notification creation
            }

            return notification.NotificationID;
        }

        /// <summary>
        /// Notify all active users with the specified roles.
        /// </summary>
        public async Task NotifyByRoles(string[] roles, string message, string? relatedEntity = null, int? relatedId = null, int? excludeUserId = null)
        {
            var users = await _context.Users_HotelSafe
                .Where(u => u.IsActive && roles.Contains(u.Role))
                .ToListAsync();

            foreach (var user in users)
            {
                if (excludeUserId.HasValue && user.UserID == excludeUserId.Value)
                    continue;

                await CreateNotification(user.UserID, message, relatedEntity, relatedId);
            }
        }

        public async Task<List<Notification>> GetUserNotifications(int userId, int count = 5)
        {
            return await _context.Notifications
                .Where(n => n.UserID == userId && n.Status != "Read")
                .OrderByDescending(n => n.CreatedDate)
                .Take(count)
                .ToListAsync();
        }

        public async Task<int> GetUnreadCount(int userId)
        {
            return await _context.Notifications
                .CountAsync(n => n.UserID == userId && n.Status != "Read");
        }

        public async Task MarkAsRead(int notificationId)
        {
            var notification = await _context.Notifications.FindAsync(notificationId);
            if (notification != null)
            {
                notification.Status = "Read";
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkAllAsRead(int userId)
        {
            var notifications = await _context.Notifications
                .Where(n => n.UserID == userId && n.Status != "Read")
                .ToListAsync();

            foreach (var n in notifications)
                n.Status = "Read";

            await _context.SaveChangesAsync();
        }
    }
}
