// =====================================================
// FILE: AttendanceController.Adjustments.cs
// PURPOSE: Ek delivery date ke liye change/skip draft se Visitor approval request banao. Pending day adjustment par decision bhejo aur updated attendance/notification data lao. Resident ki selected service aur date ke liye note type karke save karo aur Visitor ko dikhayo.
// SCREEN / FEATURE: Service day change request, Service day change approve or decline, Delivery instructions
// PARENT / CALLER: AttendanceController.cs, Program.cs dependency injection
// RELATED FRONTEND: ServiceDayEditor.jsx, useCommunityData.js, communityService.js, DeliveryInstruction.jsx
// BACKEND CONTROLLER: AttendanceController.cs
// BACKEND DATA ACCESS: AttendanceController.Adjustments.cs
// DATABASE TABLES: Subscription, Attendance, User, ServiceProvider, Notification
// API ENDPOINTS: POST /api/attendance/request-adjustment, POST /api/attendance/respond-adjustment, POST /api/attendance/instructions
// FUNCTIONALITIES: AdjustDay, RequestAdjustment, RespondAdjustment, SaveInstructions
// COMMON CHANGES: Naya filter ya field ho to WHERE/SELECT/INSERT aur Dapper parameters match rakho. JOIN key ya transaction boundary badalne se ghalat ya adhoora data aa sakta hai.

// Delivery quantity ya skip request aur us par provider ka jawab save karta hai.

// 🎓 BEGINNER GUIDE — REPOSITORIE: AttendanceController.Adjustments.cs
// 📖 Role in Architecture: Runs plain, readable MySQL SQL queries using Dapper to read/save data in the FYP2 database.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;

namespace fyp2.Controllers
{
    public partial class AttendanceController
    {
        // 📌 WHAT THIS FUNCTION DOES: Resident modifies a single day (change quantity or skip day).
        // 📥 INPUT: subscriptionId, date, isSkipped, quantity, notes.
        // 💾 DATABASE: Updates that day in Attendance table.
        // 📤 OUTPUT: Number of rows affected (1).
        // 📱 USED IN SCREEN: Provider Record Calendar -> Direct Day Skip/Adjust (ResidentSubscriptionDetailView)
        // PURPOSE: Adjust Day ka backend qadam chalana.
        // DATA SOURCE: Caller arguments (int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes) deta hai. SQL data Subscription, Attendance se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → AdjustDay.
        private async Task<int> AdjustDayAttendance(int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes)
        {
            if (date.Date < _clock.Today)
                throw new InvalidOperationException("Past dates cannot be changed.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var subscription = await LockSubscription(subscriptionId);
            if (subscription?.Status != "ACTIVE") return 0;
            if (!IsScheduledForDate(subscription.Schedule, date)) return -2;
            if (subscription.StartDate.Date > date.Date) return -3;

            string status = isSkipped ? "ABSENT" : "PENDING";
            int rows = await AttendanceOn(subscriptionId, date)
                .ExecuteUpdateAsync(u => u.SetProperty(a => a.IsSkipped, isSkipped)
                    .SetProperty(a => a.Quantity, quantity)
                    .SetProperty(a => a.Status, status)
                    .SetProperty(a => a.Notes, a => notes ?? a.Notes)
                    .SetProperty(a => a.MarkedBy, "RESIDENT")
                    .SetProperty(a => a.MarkedAt, _clock.Now));

            if (rows == 0)
            {
                _context.AttendanceRecords.Add(new Attendance
                {
                    SubscriptionId = subscriptionId, AttendanceDate = date.Date, Status = status,
                    IsSkipped = isSkipped, Quantity = quantity, Notes = notes, MarkedBy = "RESIDENT"
                });
                rows = await _context.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return rows;
        }

        // 📱 USED IN SCREEN: Provider Record Calendar -> Request Delivery Change (ResidentSubscriptionDetailView)
        // PURPOSE: Ek delivery date ke liye change/skip draft se Visitor approval request banao.
        // DATA SOURCE: Caller arguments (int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes) deta hai. SQL data Subscription, Attendance, User, ServiceProvider, Notification se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → RequestAdjustment, ServiceDayEditor.jsx → ServiceDayEditor, ServiceDayEditor.jsx → submit, useCommunityData.js → useCommunityData, useCommunityData.js → sendDayChange, communityService.js → requestServiceDayChange.
        private async Task<int> RequestAdjustmentAttendance(int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes)
        {
            if (date.Date < _clock.Today)
                throw new InvalidOperationException("Past dates cannot be changed.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var subscription = await LockSubscription(subscriptionId)
                ?? throw new InvalidOperationException("Subscription not found.");
            if (!string.Equals(subscription.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Only active subscriptions can be changed.");
            if (!IsScheduledForDate(subscription.Schedule, date))
                throw new InvalidOperationException("Service is not scheduled for this date according to the subscription schedule.");
            if (subscription.StartDate.Date > date.Date)
                throw new InvalidOperationException("Cannot adjust dates before the subscription start date.");

            var attendanceQuery = AttendanceOn(subscriptionId, date);
            await attendanceQuery.ExecuteUpdateAsync(u => u.SetProperty(a => a.Status, a => a.Status));
            var existing = await attendanceQuery.AsTracking().FirstOrDefaultAsync();
            if (existing != null)
            {
                string status = existing.Status.ToUpperInvariant();
                string visit = (existing.VisitStatus ?? "").ToUpperInvariant();
                if (status == "PRESENT" || visit is "COMPLETED" or "ARRIVED")
                    throw new InvalidOperationException("This service has already been received and can no longer be changed.");
                if (status == "OUT_OF_STATION")
                    throw new InvalidOperationException("This day is marked out of station. Change the out-of-station period first.");
            }

            var attendance = existing ?? new Attendance { SubscriptionId = subscriptionId, AttendanceDate = date.Date };
            attendance.VisitStatus = "REQUESTED";
            attendance.RequestedQuantity = quantity;
            attendance.RequestedIsSkipped = isSkipped;
            attendance.RequestedNotes = notes;
            attendance.RequestedAt = _clock.Now;
            attendance.MarkedBy = "RESIDENT";
            if (existing == null) _context.AttendanceRecords.Add(attendance);

            string residentName = await _context.Users.Where(u => u.UserId == subscription.ResidentId)
                .Select(u => u.UserName).FirstOrDefaultAsync() ?? "Resident";
            int providerUserId = await _context.ServiceProviders.Where(p => p.ProviderId == subscription.ProviderId)
                .Select(p => p.UserId).FirstOrDefaultAsync();
            if (providerUserId > 0)
            {
                string description = isSkipped ? "to pause delivery" : $"{(quantity ?? 1m):0.##}L {(notes ?? "")}".Trim();
                _context.Notifications.Add(new Notification
                {
                    UserId = providerUserId, Title = "Service Adjustment Request",
                    Message = $"{residentName} requested {description} on {date:MMM dd}", Type = "REQUEST"
                });
            }
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return existing == null ? 1 : 2;
        }

        // 📱 USED IN SCREEN: Resident Record Calendar -> Accept / Counter / Decline Change (ResidentRecordDetailView)
        // PURPOSE: Pending day adjustment par decision bhejo aur updated attendance/notification data lao.
        // DATA SOURCE: Caller arguments (int subscriptionId, DateTime date, string action, decimal? counterQuantity = null, string? counterNotes = null) deta hai. SQL data Subscription, Attendance, Notification se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → RespondAdjustment, useCommunityData.js → useCommunityData, useCommunityData.js → respondToDayChange, communityService.js → replyToServiceDayChange.
        private async Task<int> RespondAdjustmentAttendance(int subscriptionId, DateTime date, string action, decimal? counterQuantity = null, string? counterNotes = null)
        {
            string response = (action ?? "").Trim().ToUpperInvariant();
            if (response is not ("ACCEPT" or "COUNTER" or "DECLINE"))
                throw new ArgumentException("Action must be ACCEPT, COUNTER, or DECLINE.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var subscription = await LockSubscription(subscriptionId)
                ?? throw new InvalidOperationException("Subscription not found.");
            if (!string.Equals(subscription.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Subscription is not active.");
            if (subscription.StartDate.Date > date.Date)
                throw new InvalidOperationException("Cannot respond to adjustment for a date before subscription start date.");
            if (!IsScheduledForDate(subscription.Schedule, date))
                throw new InvalidOperationException("Service is not scheduled for this date.");

            var attendanceQuery = AttendanceOn(subscriptionId, date);
            await attendanceQuery.ExecuteUpdateAsync(u => u.SetProperty(a => a.Status, a => a.Status));
            var attendance = await attendanceQuery.AsTracking().FirstOrDefaultAsync()
                ?? throw new InvalidOperationException("No adjustment request found for this date.");
            if (attendance.VisitStatus?.ToUpperInvariant() is not ("REQUESTED" or "COUNTER_OFFER"))
                throw new InvalidOperationException("There is no pending adjustment request for this date.");

            string message;
            if (response == "COUNTER")
            {
                decimal quantity = counterQuantity ?? attendance.RequestedQuantity ?? attendance.Quantity ?? 1m;
                string? notes = counterNotes ?? attendance.RequestedNotes;
                attendance.VisitStatus = "COUNTER_OFFER";
                attendance.RequestedQuantity = quantity;
                attendance.RequestedNotes = notes;
                attendance.RequestedAt = _clock.Now;
                message = $"Provider proposed a counter-offer: {quantity:0.##}L ({notes ?? "Limited stock"}).";
            }
            else if (response == "DECLINE")
            {
                attendance.VisitStatus = "DECLINED";
                message = $"Provider declined the modification request. ({counterNotes ?? "Unavailable"}).";
            }
            else
            {
                bool skip = attendance.RequestedIsSkipped ?? attendance.IsSkipped ?? false;
                decimal quantity = attendance.RequestedQuantity ?? attendance.Quantity ?? 1m;
                attendance.Quantity = quantity;
                attendance.IsSkipped = skip;
                attendance.Notes = attendance.RequestedNotes ?? attendance.Notes;
                attendance.Status = skip ? "ABSENT" : "PENDING";
                attendance.VisitStatus = "APPROVED";
                attendance.RequestedQuantity = null;
                attendance.RequestedIsSkipped = null;
                attendance.RequestedNotes = null;
                attendance.RequestedAt = null;
                message = skip ? "Your provider accepted your request to pause delivery."
                    : $"Your provider accepted your request for {quantity:0.##}L.";
            }

            attendance.MarkedBy = "PROVIDER";
            attendance.MarkedAt = _clock.Now;
            if (subscription.ResidentId > 0)
                _context.Notifications.Add(new Notification
                {
                    UserId = subscription.ResidentId, Title = "Service Request Update",
                    Message = message, Type = "REQUEST"
                });

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return 1;
        }

        // 📌 WHAT THIS FUNCTION DOES: Resident attaches specific delivery instructions for a date
        // 📱 USED IN SCREEN: Resident Home -> Inline Delivery Instruction Box (ResidentHomeView)
        // PURPOSE: Resident ki selected service aur date ke liye note type karke save karo aur Visitor ko dikhayo.
        // DATA SOURCE: Caller arguments (int subscriptionId, DateTime date, string instructions) deta hai. SQL data Attendance se aata ya us mein jata hai.
        // RELATED FILES: AttendanceController.cs → SaveInstructions, DeliveryInstruction.jsx → DeliveryInstruction, useCommunityData.js → useCommunityData, useCommunityData.js → saveNote, communityService.js → saveResidentNote.
        private async Task<int> SaveInstructionsAttendance(int subscriptionId, DateTime date, string instructions)
        {
            var attendance = AttendanceOn(subscriptionId, date);
            int updated = await attendance.ExecuteUpdateAsync(u => u.SetProperty(a => a.Instructions, instructions));
            if (updated > 0) return updated;

            bool inserted = await TryInsertAttendance(new Attendance
            {
                SubscriptionId = subscriptionId, AttendanceDate = date.Date, Instructions = instructions
            });
            return inserted ? 1 : await attendance.ExecuteUpdateAsync(u => u.SetProperty(a => a.Instructions, instructions));
        }
        private IQueryable<Attendance> AttendanceOn(int subscriptionId, DateTime date)
        {
            return _context.AttendanceRecords.Where(a => a.SubscriptionId == subscriptionId && a.AttendanceDate == date.Date);
        }

        private async Task<Subscription?> LockSubscription(int subscriptionId)
        {
            var subscriptions = _context.Subscriptions.Where(s => s.SubscriptionId == subscriptionId);
            await subscriptions.ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, s => s.Status));
            return await subscriptions.FirstOrDefaultAsync();
        }

        private async Task<bool> TryInsertAttendance(Attendance attendance)
        {
            _context.AttendanceRecords.Add(attendance);
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlConnector.MySqlException
                { ErrorCode: MySqlConnector.MySqlErrorCode.DuplicateKeyEntry })
            {
                _context.Entry(attendance).State = EntityState.Detached;
                return false;
            }
        }

    }
}
