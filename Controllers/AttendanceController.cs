using System.Globalization;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // /attendance  -  calendar, aaj ki delivery (arrived / completed), din skip ya quantity badalna
    [ApiController]
    [Route("api/my/attendance")]
    [Route("api/attendance")]
    public class AttendanceController : ControllerBase
    {
        private readonly AppDbContext db;

        public AttendanceController(AppDbContext context)
        {
            db = context;
        }

        // GET /attendance/subscription/1?year=2026&month=11   -> calendar ke records
        [HttpGet("subscription/{subscriptionId}")]
        public IActionResult GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
            try
            {
                var query = db.Attendances.Where(a => a.SubscriptionId == subscriptionId);

                if (year.HasValue)
                {
                    query = query.Where(a => a.AttendanceDate.Year == year.Value);
                }

                if (month.HasValue)
                {
                    query = query.Where(a => a.AttendanceDate.Month == month.Value);
                }

                var records = query
                    .OrderBy(a => a.AttendanceDate)
                    .Select(a => new
                    {
                        a.AttendanceId,
                        a.SubscriptionId,
                        a.AttendanceDate,
                        a.Status,
                        a.VisitStatus,
                        a.IsSkipped,
                        a.Quantity,
                        a.Notes,
                        a.UpdatedAt
                    })
                    .ToList();

                return Ok(records);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }
        // GET /api/my/attendance/report?subscriptionId=1&month=2026-11
[HttpGet("report")]
public IActionResult GetReport(int subscriptionId, string? month = null)
{
    try
    {
        DateTime monthStart;

        if (string.IsNullOrWhiteSpace(month))
        {
            monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        }
        else if (!DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                     System.Globalization.CultureInfo.InvariantCulture,
                     System.Globalization.DateTimeStyles.None, out monthStart))
        {
            return BadRequest(new { message = "month yyyy-MM format mein dein (jaise 2026-11)" });
        }

        var rows = db.Attendances
            .Where(a => a.SubscriptionId == subscriptionId
                        && a.AttendanceDate.Year == monthStart.Year
                        && a.AttendanceDate.Month == monthStart.Month)
            .OrderBy(a => a.AttendanceDate)
            .Select(a => new
            {
                a.AttendanceId,
                a.AttendanceDate,
                a.Status,
                a.VisitStatus,
                a.IsSkipped,
                a.Quantity,
                a.Notes
            })
            .ToList();

        return Ok(new
        {
            SubscriptionId = subscriptionId,
            Month = monthStart.ToString("yyyy-MM"),
            PresentDays = rows.Count(r => r.Status == "PRESENT"),
            AbsentDays = rows.Count(r => r.Status == "ABSENT" && !r.IsSkipped),
            SkippedDays = rows.Count(r => r.IsSkipped),
            PendingDays = rows.Count(r => r.Status == "PENDING"),
            Records = rows
        });
    }
    catch (Exception ex)
    {
        return StatusCode(500, ex.Message);
    }
}

        // GET /attendance/today/1?date=2026-11-29   -> provider ke aaj ke ghar (jahan jana hai)
        [HttpGet("today/{providerId}")]
        public IActionResult GetTodayJobs(int providerId, DateTime? date = null)
        {
            try
            {
                DateTime today = date?.Date ?? DateTime.Today;

                // Subscription + resident (User) + Service ko jodo (SQL ka JOIN)
                var rows = (from s in db.Subscriptions
                            join u in db.Users on s.ResidentId equals u.UserId
                            join srv in db.Services on s.ServiceId equals srv.ServiceId
                            where s.ProviderId == providerId && s.Status == "ACTIVE"
                            orderby s.VisitTime
                            select new
                            {
                                s.SubscriptionId,
                                s.ResidentId,
                                s.ProductDetails,
                                s.VisitTime,
                                s.VisitEndTime,
                                s.Schedule,
                                s.StartDate,
                                s.GroupsJson,
                                ResidentName = u.UserName,
                                ResidentContact = u.ContactNo,
                                ServiceName = srv.ServiceName
                            }).ToList();

                var subIds = rows.Select(r => r.SubscriptionId).ToList();
                var attendance = db.Attendances
                    .Where(a => a.AttendanceDate == today && subIds.Contains(a.SubscriptionId))
                    .Select(a => new
                    {
                        a.SubscriptionId,
                        a.VisitStatus,
                        a.Status,
                        a.IsSkipped,
                        a.Quantity,
                        a.Notes,
                        a.ResidentNote
                    })
                    .ToList();
                var addresses = Helpers.LatestAddresses(db, rows.Select(r => r.ResidentId).Distinct().ToList());

                var result = new List<Dictionary<string, object?>>();

                foreach (var r in rows)
                {
                    var s = r;
                    var att = attendance.FirstOrDefault(a => a.SubscriptionId == s.SubscriptionId);
                    addresses.TryGetValue(s.ResidentId, out var address);

                    var row = new Dictionary<string, object?>
                    {
                        ["SubscriptionId"] = s.SubscriptionId,
                        ["ResidentId"] = s.ResidentId,
                        ["ResidentName"] = r.ResidentName,
                        ["ResidentContact"] = r.ResidentContact,
                        ["ServiceName"] = r.ServiceName,
                        ["ProductDetails"] = s.ProductDetails,
                        ["VisitTime"] = s.VisitTime,
                        ["VisitEndTime"] = s.VisitEndTime,
                        ["Schedule"] = s.Schedule,
                        ["StartDate"] = s.StartDate,
                        ["GroupsJson"] = s.GroupsJson,
                        ["VisitStatus"] = att?.VisitStatus ?? "UPCOMING",
                        ["AttendanceStatus"] = att?.Status ?? "PENDING",
                        ["IsSkipped"] = (att != null && att.IsSkipped) ? 1 : 0,
                        ["Quantity"] = att?.Quantity ?? 1.0m,
                        ["Notes"] = att?.Notes,
                        ["ResidentNote"] = att?.ResidentNote,
                        ["ResidentAddress"] = address == null ? null : Helpers.JoinAddress(address),
                        ["ResidentLatitude"] = address?.Latitude,
                        ["ResidentLongitude"] = address?.Longitude,
                        ["AttendanceDate"] = today
                    };

                    if (ForThatDay(row, s.Schedule, s.StartDate, s.GroupsJson, today))
                    {
                        result.Add(row);
                    }
                }

                return Ok(SortByVisitTime(result));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // GET /attendance/resident/1?date=2026-11-29   -> resident ki aaj ki services
        [HttpGet("resident/{residentId}")]
        public IActionResult GetResidentSchedule(int residentId, DateTime? date = null)
        {
            try
            {
                DateTime targetDate = date?.Date ?? DateTime.Today;

                var rows = (from s in db.Subscriptions
                            join srv in db.Services on s.ServiceId equals srv.ServiceId
                            join sp in db.ServiceProviders on s.ProviderId equals sp.ProviderId
                            join pu in db.Users on sp.UserId equals pu.UserId
                            where s.ResidentId == residentId && s.Status == "ACTIVE"
                            orderby s.VisitTime
                            select new
                            {
                                s.SubscriptionId,
                                s.ProviderId,
                                s.ServiceId,
                                s.ProductDetails,
                                s.VisitTime,
                                s.VisitEndTime,
                                s.Schedule,
                                s.StartDate,
                                s.GroupsJson,
                                s.DailyRate,
                                ServiceName = srv.ServiceName,
                                ProviderName = pu.UserName,
                                ProviderEmail = pu.UserEmail,
                                ProviderContact = pu.ContactNo
                            }).ToList();

                var subIds = rows.Select(r => r.SubscriptionId).ToList();
                var attendance = db.Attendances
                    .Where(a => a.AttendanceDate == targetDate && subIds.Contains(a.SubscriptionId))
                    .Select(a => new
                    {
                        a.SubscriptionId,
                        a.VisitStatus,
                        a.Status,
                        a.IsSkipped,
                        a.Quantity,
                        a.Notes,
                        a.ResidentNote
                    })
                    .ToList();

                var result = new List<Dictionary<string, object?>>();

                foreach (var r in rows)
                {
                    var s = r;
                    var att = attendance.FirstOrDefault(a => a.SubscriptionId == s.SubscriptionId);

                    var row = new Dictionary<string, object?>
                    {
                        ["SubscriptionId"] = s.SubscriptionId,
                        ["ProviderId"] = s.ProviderId,
                        ["ServiceId"] = s.ServiceId,
                        ["ServiceName"] = r.ServiceName,
                        ["ProviderName"] = r.ProviderName,
                        ["ProviderEmail"] = r.ProviderEmail,
                        ["ProviderContact"] = r.ProviderContact,
                        ["ProductDetails"] = s.ProductDetails,
                        ["VisitTime"] = s.VisitTime,
                        ["VisitEndTime"] = s.VisitEndTime,
                        ["Schedule"] = s.Schedule,
                        ["StartDate"] = s.StartDate,
                        ["GroupsJson"] = s.GroupsJson,
                        ["DailyRate"] = s.DailyRate,
                        ["VisitStatus"] = att?.VisitStatus ?? "UPCOMING",
                        ["AttendanceStatus"] = att?.Status ?? "PENDING",
                        ["IsSkipped"] = (att != null && att.IsSkipped) ? 1 : 0,
                        ["Quantity"] = att?.Quantity ?? 1.0m,
                        ["Notes"] = att?.Notes,
                        ["ResidentNote"] = att?.ResidentNote,
                        ["AttendanceDate"] = targetDate
                    };

                    if (ForThatDay(row, s.Schedule, s.StartDate, s.GroupsJson, targetDate))
                    {
                        result.Add(row);
                    }
                }

                return Ok(SortByVisitTime(result));
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /attendance/visit?subscriptionId=1&visitStatus=ARRIVED
        // visitStatus: ARRIVED / APPROVED / COMPLETED / DECLINED
        [HttpPost("visit")]
        public IActionResult MarkVisit(
            int subscriptionId,
            string visitStatus = "ARRIVED",
            DateTime? visitDate = null,
            string? status = null,
            string? notes = null)
        {
            try
            {
                DateTime date = (visitDate ?? DateTime.Today).Date;
                string finalStatus = status ?? (visitStatus == "COMPLETED" || visitStatus == "APPROVED" ? "PRESENT" : "PENDING");

                var row = FindRow(db, subscriptionId, date);

                if (row == null)
                {
                    db.Attendances.Add(new AttendanceEntity
                    {
                        SubscriptionId = subscriptionId,
                        AttendanceDate = date,
                        Status = finalStatus,
                        VisitStatus = visitStatus,
                        Notes = notes
                    });
                }
                else
                {
                    row.VisitStatus = visitStatus;
                    row.Status = finalStatus;
                    row.Notes = notes ?? row.Notes;
                }

                db.SaveChanges();

                // Notification fail ho jaye to visit update fail nahi hona chahiye
                try { NotifyVisitChange(subscriptionId, visitStatus); } catch { }

                return Ok(new { message = $"Visit updated to {visitStatus} successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /attendance/trip/start?subscriptionId=1   (visitor ne Navigate dabaya)
        [HttpPost("trip/start")]
        public IActionResult StartTrip(int subscriptionId, DateTime? date = null)
        {
            try
            {
                DateTime day = (date ?? DateTime.Today).Date;

                var row = FindRow(db, subscriptionId, day);

                if (row == null)
                {
                    db.Attendances.Add(new AttendanceEntity
                    {
                        SubscriptionId = subscriptionId,
                        AttendanceDate = day,
                        Status = "PENDING",
                        VisitStatus = "ON_THE_WAY"
                    });
                }
                else if (row.VisitStatus == "UPCOMING")
                {
                    row.VisitStatus = "ON_THE_WAY";
                }

                db.SaveChanges();

                return Ok(new { message = "Trip started" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /attendance/trip/near?subscriptionId=1&etaMinutes=9   (visitor 10 minute door hai)
        [HttpPost("trip/near")]
        public IActionResult TripNear(int subscriptionId, int etaMinutes = 10, DateTime? date = null)
        {
            try
            {
                DateTime day = (date ?? DateTime.Today).Date;

                var row = FindRow(db, subscriptionId, day);

                // Aaj ke din resident ko pehle bata chuke hain to dobara nahi
                if (row != null && row.NearNotifiedAt != null)
                {
                    return Ok(new { sent = false, message = "Resident was already notified" });
                }

                if (row == null)
                {
                    db.Attendances.Add(new AttendanceEntity
                    {
                        SubscriptionId = subscriptionId,
                        AttendanceDate = day,
                        Status = "PENDING",
                        VisitStatus = "ON_THE_WAY",
                        NearNotifiedAt = DateTime.Now
                    });
                }
                else
                {
                    if (row.VisitStatus == "UPCOMING")
                    {
                        row.VisitStatus = "ON_THE_WAY";
                    }
                    row.NearNotifiedAt = row.NearNotifiedAt ?? DateTime.Now;
                }

                var info = GetInfo(db, subscriptionId);
                if (info != null)
                {
                    string message = $"about {Math.Max(1, etaMinutes)} min away";
                    Helpers.AddNotification(db, info.ResidentId,
                        "Visitor is almost here",
                        $"{info.ProviderName} ({info.ServiceName}) is {message}. You can leave an instruction for the visitor now.",
                        "ARRIVAL");
                }

                db.SaveChanges();

                return Ok(new { sent = true, message = "Resident notified" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT /attendance/note?subscriptionId=1&note=Leave at gate   (resident ki hidayat)
        [HttpPut("note")]
        public IActionResult SaveNote(int subscriptionId, string? note = null, DateTime? date = null)
        {
            try
            {
                DateTime day = (date ?? DateTime.Today).Date;

                string? clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
                if (clean != null && clean.Length > 500)
                {
                    clean = clean.Substring(0, 500);
                }

                var row = FindRow(db, subscriptionId, day);

                if (row == null)
                {
                    db.Attendances.Add(new AttendanceEntity
                    {
                        SubscriptionId = subscriptionId,
                        AttendanceDate = day,
                        Status = "PENDING",
                        VisitStatus = "UPCOMING",
                        ResidentNote = clean
                    });
                }
                else
                {
                    row.ResidentNote = clean;
                }

                db.SaveChanges();

                // Provider ko batao (fail ho to koi masla nahi)
                if (clean != null)
                {
                    try
                    {
                        var info = GetInfo(db, subscriptionId);
                        if (info != null)
                        {
                            Helpers.AddNotification(db, info.ProviderUserId,
                                "New instruction from resident",
                                $"{info.ResidentName}: {clean}",
                                "VISIT");
                            db.SaveChanges();
                        }
                    }
                    catch { }
                }

                return Ok(new { message = "Instruction saved" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /attendance/adjust?subscriptionId=1&date=2026-11-30&isSkipped=true
        // Resident calendar par din skip kare ya quantity badle
        [HttpPost("adjust")]
        public IActionResult AdjustDay(
            int subscriptionId,
            DateTime date,
            bool isSkipped = false,
            decimal? quantity = null,
            string? notes = null)
        {
            try
            {
                DateTime day = date.Date;

                var row = FindRow(db, subscriptionId, day);

                if (row == null)
                {
                    db.Attendances.Add(new AttendanceEntity
                    {
                        SubscriptionId = subscriptionId,
                        AttendanceDate = day,
                        Status = isSkipped ? "ABSENT" : "PENDING",
                        IsSkipped = isSkipped,
                        Quantity = quantity,
                        Notes = notes
                    });
                }
                else
                {
                    row.IsSkipped = isSkipped;
                    row.Quantity = quantity;
                    if (isSkipped)
                    {
                        row.Status = "ABSENT";
                    }
                    row.Notes = notes ?? row.Notes;
                }

                db.SaveChanges();

                return Ok(new { message = "Day schedule updated successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /attendance/request-adjustment   (resident provider se tabdeeli ki darkhwast karta hai)
        [HttpPost("request-adjustment")]
        public IActionResult RequestAdjustment(
            int subscriptionId,
            DateTime date,
            bool isSkipped = false,
            decimal? quantity = null,
            string? notes = null)
        {
            try
            {
                DateTime day = date.Date;

                var row = FindRow(db, subscriptionId, day);

                if (row == null)
                {
                    db.Attendances.Add(new AttendanceEntity
                    {
                        SubscriptionId = subscriptionId,
                        AttendanceDate = day,
                        Status = isSkipped ? "ABSENT" : "PENDING",
                        VisitStatus = "REQUESTED",
                        IsSkipped = isSkipped,
                        Quantity = quantity,
                        Notes = notes,
                        MarkedBy = "RESIDENT"
                    });
                }
                else
                {
                    row.IsSkipped = isSkipped;
                    row.Quantity = quantity;
                    row.Notes = notes;
                    row.VisitStatus = "REQUESTED";
                    if (isSkipped)
                    {
                        row.Status = "ABSENT";
                    }
                    row.MarkedBy = "RESIDENT";
                }

                db.SaveChanges();

                // Provider ke liye notification (fail ho to koi masla nahi)
                try
                {
                    var info = GetInfo(db, subscriptionId);
                    if (info != null)
                    {
                        string what = isSkipped
                            ? "to pause delivery"
                            : (quantity.HasValue ? quantity.Value.ToString(CultureInfo.InvariantCulture) : "1.0") + "L " + (notes ?? "");

                        Helpers.AddNotification(db, info.ProviderUserId,
                            "Service Adjustment Request",
                            $"{info.ResidentName} requested {what} on {day.ToString("MMM dd", CultureInfo.InvariantCulture)}",
                            "REQUEST");
                        db.SaveChanges();
                    }
                }
                catch { }

                return Ok(new { message = "Modification request sent to provider successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // POST /attendance/respond-adjustment   action = ACCEPT / COUNTER / DECLINE
        [HttpPost("respond-adjustment")]
        public IActionResult RespondAdjustment(
            int subscriptionId,
            DateTime date,
            string action,
            decimal? counterQuantity = null,
            string? counterNotes = null)
        {
            try
            {
                DateTime day = date.Date;
                string act = action.ToUpper();

                string visitStatus = "APPROVED";
                string notifyMsg = "Your provider accepted your service adjustment request.";

                if (act == "COUNTER")
                {
                    visitStatus = "COUNTER_OFFER";
                    notifyMsg = $"Provider proposed counter-offer: {counterQuantity ?? 1.0m}L ({counterNotes ?? "Limited stock"}).";
                }
                else if (act == "DECLINE")
                {
                    visitStatus = "DECLINED";
                    notifyMsg = $"Provider declined the modification request. ({counterNotes ?? "Unavailable"}).";
                }

                var row = FindRow(db, subscriptionId, day);

                if (row != null)
                {
                    row.VisitStatus = visitStatus;

                    if (act == "COUNTER" && counterQuantity != null)
                    {
                        row.Quantity = counterQuantity;
                    }

                    if (act == "COUNTER" && counterNotes != null)
                    {
                        row.Notes = counterNotes;
                    }

                    row.MarkedBy = "PROVIDER";
                    db.SaveChanges();
                }

                // Resident ko batao (fail ho to koi masla nahi)
                try
                {
                    var sub = db.Subscriptions
                        .Where(s => s.SubscriptionId == subscriptionId)
                        .Select(s => new { s.ResidentId })
                        .FirstOrDefault();
                    if (sub != null)
                    {
                        Helpers.AddNotification(db, sub.ResidentId, "Service Request Update", notifyMsg, "REQUEST");
                        db.SaveChanges();
                    }
                }
                catch { }

                return Ok(new { message = $"Adjustment response '{action}' processed successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // =====================================================================
        // Chhote helper
        // =====================================================================

        // Is subscription ki is tareekh ki attendance row (nahi hai to null)
        private static AttendanceEntity? FindRow(AppDbContext db, int subscriptionId, DateTime date)
        {
            DateTime day = date.Date;
            return db.Attendances
                .Where(a => a.SubscriptionId == subscriptionId && a.AttendanceDate == day)
                .FirstOrDefault();
        }

        // Subscription ke saath resident / provider / service ke naam (notification ke liye)
        private class SubInfo
        {
            public int ResidentId { get; set; }
            public string ResidentName { get; set; } = "";
            public int ProviderUserId { get; set; }
            public string ProviderName { get; set; } = "";
            public string ServiceName { get; set; } = "";
        }

        private static SubInfo? GetInfo(AppDbContext db, int subscriptionId)
        {
            return (from s in db.Subscriptions
                    join sp in db.ServiceProviders on s.ProviderId equals sp.ProviderId
                    join pu in db.Users on sp.UserId equals pu.UserId
                    join ru in db.Users on s.ResidentId equals ru.UserId
                    join srv in db.Services on s.ServiceId equals srv.ServiceId
                    where s.SubscriptionId == subscriptionId
                    select new SubInfo
                    {
                        ResidentId = s.ResidentId,
                        ResidentName = ru.UserName,
                        ProviderUserId = sp.UserId,
                        ProviderName = pu.UserName,
                        ServiceName = srv.ServiceName
                    }).FirstOrDefault();
        }

        // Har visit status badalne ke baad: "ARRIVED" resident ko, "COMPLETED/APPROVED/DECLINED" provider ko batata hai
        private void NotifyVisitChange(int subscriptionId, string? visitStatus)
        {
            string status = (visitStatus ?? "").ToUpper();
            if (status == "ARRIVED")
            {
                DateTime today = DateTime.Today;
                var row = db.Attendances
                    .Where(a => a.SubscriptionId == subscriptionId && a.AttendanceDate == today)
                    .FirstOrDefault();

                if (row != null && row.ArrivedAt == null)
                {
                    row.ArrivedAt = DateTime.Now;
                }

                var info = GetInfo(db, subscriptionId);
                if (info != null)
                {
                    Helpers.AddNotification(db, info.ResidentId,
                        "Visitor has arrived",
                        $"{info.ProviderName} has arrived with your {info.ServiceName}. Tap OK to confirm the delivery.",
                        "ARRIVED");
                }

                db.SaveChanges();
            }
            else if (status == "COMPLETED" || status == "APPROVED" || status == "DECLINED")
            {
                string title = status == "DECLINED" ? "Delivery declined" : "Delivery completed";
                string text = status == "DECLINED"
                    ? "The resident declined this delivery."
                    : "The resident confirmed this delivery. It is now marked as completed.";

                var info = GetInfo(db, subscriptionId);
                if (info != null)
                {
                    Helpers.AddNotification(db, info.ProviderUserId, title,
                        $"{info.ResidentName} - {info.ServiceName}: {text}",
                        "COMPLETION");
                    db.SaveChanges();
                }
            }
        }

        // Subscription us din ki list mein tabhi aati hai jab wo us din chalti ho (jaise Mon + Wed)
        // aur start date guzar chuki ho. Us weekday ke group ka time aur products dikhaye jate hain.
        // false = is din ki list mein nahi aani chahiye.
        private static bool ForThatDay(Dictionary<string, object?> row, string schedule, DateTime? startDate, string? groupsJson, DateTime date)
        {
            string dayName = date.DayOfWeek.ToString();     // Monday
            string shortDay = dayName.Substring(0, 3);      // Mon

            if (!ScheduleLogic.DayMatches(schedule, dayName))
            {
                return false;
            }

            if (startDate != null && startDate.Value.Date > date.Date)
            {
                return false;
            }

            var groups = ScheduleLogic.GroupsFromJson(groupsJson);
            var group = groups.FirstOrDefault(g => g.Days.Contains(shortDay));

            if (group != null)
            {
                row["VisitTime"] = TimeSpan.Parse(group.From);
                row["VisitEndTime"] = TimeSpan.Parse(group.To);

                if (group.Items.Count > 0)
                {
                    row["ProductDetails"] = string.Join(", ", group.Items.Select(i => $"{i.ProductName} x{i.Quantity:0.##}"));
                }
            }

            return true;
        }

        // Visit time ke hisaab se sab se pehle wala upar
        private static List<Dictionary<string, object?>> SortByVisitTime(List<Dictionary<string, object?>> rows)
        {
            return rows.OrderBy(r => TimeKey(r["VisitTime"])).ToList();
        }

        private static TimeSpan TimeKey(object? value)
        {
            if (value is TimeSpan t)
            {
                return t;
            }

            ScheduleLogic.TryParseTime(value?.ToString(), out TimeSpan parsed);
            return parsed;
        }
    }
}

