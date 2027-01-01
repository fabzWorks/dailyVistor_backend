// Notification load, read mark aur dismiss karne ke API routes.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // Endpoints for in-app push alerts
    [ApiController]
    [Route("api/[controller]")]
    public partial class NotificationController : ControllerBase
    {

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public NotificationController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER

        // SEARCH ID: NOTIFICATION_LIST
        // User ki notifications list karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/notification/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var notifs = await _context.Notifications.Where(n => n.UserId == userId)
                .OrderByDescending(n => n.NotificationId)
                .ToListAsync();
            return Ok(notifs);
        }
        // SEARCH ID: NOTIFICATION_LIST

        [HttpGet("{id:int}/visitor-details")]
        public async Task<IActionResult> GetVisitorAdDetails(int id, [FromQuery] int userId)
        {
            var notification = await _context.Notifications
                .Where(item => item.NotificationId == id && item.UserId == userId
                    && (item.Type == "NEW_VISITOR" || item.Type == RatingAdvertisementController.NotificationType
                        || item.Type == SimpleAdvertisementController.NotificationType)
                    && item.ProviderId != null)
                .Select(item => new { item.ProviderId, item.Type })
                .FirstOrDefaultAsync();
            if (notification?.ProviderId is not int providerId)
                return NotFound(new { message = "Visitor advertisement details nahi milin." });

            var visitor = await (from provider in _context.BookableProviders
                                 join user in _context.Users on provider.UserId equals user.UserId
                                 join service in _context.Services on provider.ServiceId equals service.ServiceId
                                 where provider.ProviderId == providerId
                                     && (notification.Type != SimpleAdvertisementController.NotificationType || provider.SimpleAdActive)
                                 select new
                                 {
                                     provider.ProviderId,
                                     provider.UserId,
                                     provider.ServiceId,
                                     provider.ServiceRadiusKm,
                                     ProviderName = user.UserName,
                                     user.UserEmail,
                                     user.ContactNo,
                                     user.UserImage,
                                     ServiceName = service.Service,
                                 })
                .FirstOrDefaultAsync();
            if (visitor == null) return NotFound(new { message = "Visitor profile nahi mila." });

            var residentAddress = await _context.Addresses
                .Where(address => address.UserId == userId)
                .OrderByDescending(address => address.AddressId)
                .Select(address => new { address.Latitude, address.Longitude })
                .FirstOrDefaultAsync();
            var visitorAddress = await _context.Addresses
                .Where(address => address.UserId == visitor.UserId)
                .OrderByDescending(address => address.AddressId)
                .Select(address => new { address.Latitude, address.Longitude, address.Area, address.AddressLine, address.City, address.Province })
                .FirstOrDefaultAsync();
            var prices = await _context.ProviderPrices
                .Where(price => price.ProviderId == providerId)
                .Join(_context.Products.Where(product => product.ServiceId == visitor.ServiceId), price => price.ProductId, product => product.ProductId,
                    (price, product) => new { product.ProductName, product.Unit, price.Price })
                .OrderBy(item => item.ProductName)
                .ToListAsync();
            var shifts = await _context.Shifts
                .Where(shift => shift.ProviderId == providerId)
                .OrderBy(shift => shift.StartTime)
                .Select(shift => new { shift.Days, shift.StartTime, shift.EndTime, shift.Label })
                .ToListAsync();
            var rating = await ProviderRatingHelper.RecalculateAsync(_context, providerId);

            return Ok(new
            {
                visitor.ProviderId,
                visitor.ProviderName,
                visitor.UserEmail,
                visitor.ContactNo,
                visitor.UserImage,
                visitor.ServiceName,
                visitor.ServiceRadiusKm,
                DistanceKm = residentAddress != null && visitorAddress != null
                    ? DistanceKm(residentAddress.Latitude, residentAddress.Longitude, visitorAddress.Latitude, visitorAddress.Longitude)
                    : (double?)null,
                Rating = rating.AverageRating,
                RatingCount = rating.RatingCount,
                Area = visitorAddress?.Area,
                AddressLine = visitorAddress?.AddressLine,
                City = visitorAddress?.City,
                Province = visitorAddress?.Province,
                PriceList = prices,
                ServiceSchedule = shifts,
                AdvertisementType = notification.Type,
            });
        }

        internal static double DistanceKm(decimal latitude1, decimal longitude1, decimal latitude2, decimal longitude2)
        {
            const double earthRadiusKm = 6371.0;
            static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

            var lat1 = ToRadians((double)latitude1);
            var lat2 = ToRadians((double)latitude2);
            var dLat = lat2 - lat1;
            var dLon = ToRadians((double)(longitude2 - longitude1));
            var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dLon / 2), 2);
            return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_CREATE
        // User ID se notification create karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/notification
        [HttpPost]
        public async Task<IActionResult> Create(int userId, string title, string message, string type = "VISIT")
        {
            int notifId = await InsertNotification(userId, title, message, type);
            return Ok(new { message = "Notification sent", notificationId = notifId });
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_CREATE

        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_SEND_TO_NAME
        // Recipient name se user dhoond kar notification bhejta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/notification/send-to-name
        [HttpPost("send-to-name")]
        public async Task<IActionResult> SendToName(string userName, string title, string message, string type = "VISIT")
        {
            int? userId = await _context.Users
                .Where(user => user.UserName == userName || EF.Functions.Like(user.UserName, "%" + userName + "%"))
                .OrderBy(user => user.UserId)
                .Select(user => (int?)user.UserId)
                .FirstOrDefaultAsync();

            int notifId = userId.HasValue ? await InsertNotification(userId.Value, title, message, type) : 0;
            return Ok(new { message = "Notification sent", notificationId = notifId });
        }
        // SEARCH ID: BACKEND_NOTIFICATION_CONTROLLER_NOTIFICATION_CONTROLLER_SEND_TO_NAME

        // SEARCH ID: NOTIFICATION_READ
        // User ki notification read mark karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: PUT /api/notification/{id}/read
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id, int userId)
        {
            await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
            return Ok(new { message = "Marked as read" });
        }
        // SEARCH ID: NOTIFICATION_READ

        // SEARCH ID: NOTIFICATION_DISMISS
        // User ki notification dismiss ya delete karta hai.
        // Frontend: Resident / Visitor Dashboard.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: DELETE /api/notification/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, int userId)
        {
            await _context.Notifications
                .Where(n => n.NotificationId == id && n.UserId == userId)
                .ExecuteDeleteAsync();
            return Ok(new { message = "Notification dismissed" });
        }
        // SEARCH ID: NOTIFICATION_DISMISS

        // 📌 WHAT THIS FUNCTION DOES: Creates a new in-app notification.
        //    - userId: The recipient user (Resident or Provider).
        //    - title: Alert title (e.g., "Visitor Approaching! 🚚" or "Alternate Request").
        //    - message: Alert text (e.g., "Ali is within 200m of your flat.").
        //    - type: 'REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT'.
        // 💾 WHAT IT SAVES: Inserts a new unread row (is_read = 0) into Notification table.
        // 📤 WHAT IT RETURNS: The newly generated notification_id.
        // Notification type ko saved values ke saath match karta hai.
        // Endpoint: Backend helper.
        private static string NormalizeNotificationType(string? type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                return "VISIT";
            }
            string upper = type.Trim().ToUpperInvariant();
            return upper switch
            {
                "REQUEST" => "REQUEST",
                "VISIT" => "VISIT",
                "ARRIVAL" => "ARRIVAL",
                "COMPLETION" or "STATUS" => "COMPLETION",
                "ALTERNATE" => "ALTERNATE",
                "NEW_VISITOR" => "NEW_VISITOR",
                RatingAdvertisementController.NotificationType => RatingAdvertisementController.NotificationType,
                "OUT_OF_STATION" or "OUTOFSTATION" => "OUT_OF_STATION",
                "PAYMENT" => "PAYMENT",
                _ => "VISIT"
            };
        }

        // User ke liye notification save karta hai.
        // Endpoint: Backend helper.
        internal async Task<int> InsertNotification(int userId, string title, string message, string type = "VISIT")
        {
            var notification = new Notification
            {
                UserId = userId, Title = title, Message = message, Type = NormalizeNotificationType(type)
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
            return notification.NotificationId;
        }
    }
}
