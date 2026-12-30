// Provider ki acceptance ko subscription mein badalta hai aur booking ki values parhne ke helpers rakhta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text.Json;

namespace fyp2.Controllers
{
    public partial class ServiceRequestController : ControllerBase
    {
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_ACCEPT_REQUEST
        // DATABASE: ServiceRequest, Service, ServiceProvider, User, ProviderPrice, Product, Subscription, Notification.
        // Provider ki acceptance process karke subscription banata hai.
        // Frontend: Visitor Portal.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/servicerequest/{requestId}/accept
        [HttpPost("{requestId}/accept")]
        // Request ka pending status aur provider ki capacity check karke subscription banata hai.
        public async Task<IActionResult> AcceptRequest(int requestId)
        {
        try
        {

            // 1. Fetch the request details using simple step-by-step queries
            // SEARCH ID: REQUEST_SERVICE_ACCEPT_PENDING_LOOKUP
            // RELATED SEARCH ID: REQUEST_SERVICE_ACCEPT
            var req = (dynamic?)await _context.ServiceRequests
                .Where(row => row.RequestId == requestId)
                .Select(row => new
                {
                    request_id = row.RequestId,
                    resident_id = row.ResidentId,
                    provider_id = row.ProviderId,
                    service_id = row.ServiceId,
                    start_date = row.StartDate,
                    address_id = row.AddressId,
                    selected_days = row.SelectedDays,
                    from_time = row.FromTime,
                    to_time = row.ToTime,
                    status = row.Status,
                    request_type = row.RequestType,
                    billing_cycle = row.BillingCycle,
                    total_amount = row.TotalAmount,
                    notes = row.Notes,
                    created_at = row.CreatedAt
                })
                .FirstOrDefaultAsync();
            // SEARCH ID: REQUEST_SERVICE_ACCEPT_PENDING_LOOKUP
            // RELATED SEARCH ID: REQUEST_SERVICE_ACCEPT
            if (req == null)
            {
                return NotFound(new { message = "Service request not found." });
            }
            if (((string)req.status).ToUpperInvariant() != "PENDING")
            {
                return Conflict(new { message = $"Cannot accept request. It is already {req.status}." });
            }

            int srvId = (int)req.service_id;
            int provId = (int)req.provider_id;

            string serviceName = await _context.Services
                .Where(row => row.ServiceId == srvId)
                .Select(row => row.Service)
                .FirstOrDefaultAsync() ?? "Service";

            int provUserId = await _context.ServiceProviders
                .Where(row => row.ProviderId == provId)
                .Select(row => row.UserId)
                .FirstOrDefaultAsync();

            string providerName = await _context.Users
                .Where(row => row.UserId == provUserId)
                .Select(row => row.UserName)
                .FirstOrDefaultAsync() ?? "Service Provider";

            // One-time orders are not subscriptions. Accept the order and return.
            if (string.Equals((string?)req.request_type, "ONE_TIME", StringComparison.OrdinalIgnoreCase))
            {
                DateTime orderDate = Convert.ToDateTime(req.start_date).Date;
                string orderDay = orderDate.ToString("dddd", CultureInfo.InvariantCulture);
                string orderItems = (string)(req.notes ?? "");
                try
                {
                    using var document = JsonDocument.Parse(orderItems.Split(" • Note: ", StringSplitOptions.None)[0]);
                    if (document.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        orderItems = string.Join(", ", document.RootElement.EnumerateArray().Select(item =>
                        {
                            string name = item.TryGetProperty("productName", out var product) ? product.GetString() ?? "Service item" : "Service item";
                            string unit = item.TryGetProperty("unit", out var unitValue) ? unitValue.GetString() ?? "" : "";
                            decimal qty = item.TryGetProperty("quantity", out var quantity) && quantity.TryGetDecimal(out var parsed) ? parsed : 1m;
                            return $"{name} ({qty:0.##} {unit})".Trim();
                        }));
                    }
                }
                catch { }
                var dailySubscription = new Subscription
                {
                    RequestId = requestId,
                    ResidentId = (int)req.resident_id,
                    ProviderId = provId,
                    ServiceId = srvId,
                    StartDate = orderDate,
                    Schedule = orderDay,
                    BillingCycle = "DAILY",
                    VisitTime = ((TimeSpan)req.from_time).ToString(@"hh\:mm"),
                    VisitEndTime = ((TimeSpan)req.to_time).ToString(@"hh\:mm"),
                    DailyRate = (decimal?)req.total_amount ?? 0m,
                    ProductDetails = orderItems,
                    Status = "ACTIVE"
                };
                await using var orderTransaction = await _context.Database.BeginTransactionAsync();
                int updated = await _context.ServiceRequests
                    .Where(row => row.RequestId == requestId && row.Status == "PENDING")
                    .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.Status, "ACCEPTED"));
                if (updated == 0)
                {
                    await orderTransaction.RollbackAsync();
                    return Conflict(new { message = "This order was already handled." });
                }
                _context.Subscriptions.Add(dailySubscription);
                _context.Notifications.Add(new Notification
                {
                    UserId = (int)req.resident_id,
                    Title = "Milk order accepted",
                    Message = $"{providerName} accepted your one-time milk order. Pay Rs. {req.total_amount:0.00} in cash when it arrives.",
                    Type = "REQUEST",
                    IsRead = false,
                    CreatedAt = _context.Clock.Now
                });
                await _context.SaveChangesAsync();
                await orderTransaction.CommitAsync();
                return Ok(new { message = "One-time order accepted and added to today's delivery route.", requestId, subscriptionId = dailySubscription.SubscriptionId, totalAmount = (decimal?)req.total_amount });
            }

            // 2. Capacity Check: Ensure provider has not already booked 6 residents in this 1-hour slot
            string reqNotesForCap = (string)(req.notes ?? "");
            var capGroupMatches = System.Text.RegularExpressions.Regex.Matches(
                reqNotesForCap,
                @"Group\s+\d+:\s*([^\[]+)\[([^\]-]+)-([^\]]+)\]",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            if (capGroupMatches.Count >= 2)
            {
                foreach (System.Text.RegularExpressions.Match gm in capGroupMatches)
                {
                    string gDays = gm.Groups[1].Value.Trim().TrimEnd(';', ' ', ',');
                    string gFrom = NormalizeTimeTo24Hour(gm.Groups[2].Value.Trim(), "07:00:00");
                    string gTo = NormalizeTimeTo24Hour(gm.Groups[3].Value.Trim(), "08:00:00");
                    if (await CheckIfProviderAtCapacity((int)req.provider_id, gDays, gFrom, gTo))
                    {
                        return BadRequest(new
                        {
                            message = $"Cannot accept request. You have reached the maximum capacity of 6 residents for schedule {gDays} [{gFrom}-{gTo}]."
                        });
                    }
                }
            }
            else
            {
                bool atCapacity = await CheckIfProviderAtCapacity((int)req.provider_id, (string)(req.selected_days ?? ""), (string)(req.from_time?.ToString() ?? ""), (string)(req.to_time?.ToString() ?? ""));
                if (atCapacity)
                {
                    return BadRequest(new
                    {
                        message = "Cannot accept request. You have reached the maximum capacity of 6 residents for this 1-hour time slot (10 mins per resident)."
                    });
                }
            }

            // SEARCH ID: REQUEST_SERVICE_ACCEPT_TRANSACTION
            // RELATED SEARCH ID: REQUEST_SERVICE_ACCEPT
            await using var tx = await _context.Database.BeginTransactionAsync();
            // SEARCH ID: REQUEST_SERVICE_ACCEPT_TRANSACTION
            // RELATED SEARCH ID: REQUEST_SERVICE_ACCEPT

            // 3. Atomically update request status to 'ACCEPTED' only if still 'PENDING' (prevents concurrent race conditions)
            int rowsUpdated = await _context.ServiceRequests
                .Where(r => r.RequestId == requestId && r.Status == "PENDING")
                .ExecuteUpdateAsync(setters => setters.SetProperty(r => r.Status, "ACCEPTED"));

            if (rowsUpdated == 0)
            {
                await tx.RollbackAsync();
                return Conflict(new { message = "Cannot accept request. It is no longer pending or was already accepted/rejected." });
            }

            // 4. Create row(s) in Subscription table (Active Contracts)
            string reqNotes = (string)(req.notes ?? "");
            string productDetails = !string.IsNullOrWhiteSpace(reqNotes) ? reqNotes : $"{serviceName} Service";
            List<(string ProductName, decimal Price)> provPrices = new();

            try
            {
                var productPrices = await (
                    from price in _context.ProviderPrices
                    join product in _context.Products on price.ProductId equals product.ProductId
                    where price.ProviderId == provId
                    select new { product.ProductName, price.Price }).ToListAsync();
                provPrices = productPrices.Select(price => (price.ProductName, price.Price)).ToList();
            }
            catch { }

            decimal defaultCatalogRate = provPrices.Count > 0 ? provPrices[0].Price : 150.00m;

            // Helper to calculate daily rate for a specific product description against provider catalog
            // Selected products ki prices aur quantities se daily rate nikalta hai.
            // Endpoint: Backend helper.
            decimal CalculateDailyRateForProducts(string prodDesc)
            {
                if (string.IsNullOrWhiteSpace(prodDesc))
                {
                    return defaultCatalogRate;
                }
                decimal matchedSum = 0m;
                foreach (var pp in provPrices)
                {
                    string pName = pp.ProductName;
                    if (!string.IsNullOrWhiteSpace(pName) && prodDesc.Contains(pName, StringComparison.OrdinalIgnoreCase))
                    {
                        decimal unitPrice = pp.Price;
                        decimal quantity = 1m;
                        var match = System.Text.RegularExpressions.Regex.Match(
                            prodDesc,
                            $@"{System.Text.RegularExpressions.Regex.Escape(pName)}\s*\(\s*(\d+(?:\.\d+)?)\s*(?:L|kg|visit|copy)?\s*\)",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase
                        );
                        if (match.Success && decimal.TryParse(match.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal parsedQty) && parsedQty > 0m)
                        {
                            quantity = parsedQty;
                        }
                        matchedSum += unitPrice * quantity;
                    }
                }
                return matchedSum > 0m ? matchedSum : defaultCatalogRate;
            }

            // SEARCH ID: REQUEST_SERVICE_SUBSCRIPTION_INSERT
            // RELATED SEARCH ID: REQUEST_SERVICE_ACCEPT
            // SEARCH ID: REQUEST_SERVICE_SUBSCRIPTION_INSERT
            // RELATED SEARCH ID: REQUEST_SERVICE_ACCEPT

            DateTime startDate = req.start_date is DateTime requestedDate ? requestedDate.Date : _context.Clock.Today;

            // Check if request contains multiple schedule groups (e.g. Group 1: Mon,Tue [03:00 PM-04:00 PM]; Group 2: Fri,Sat [07:00 PM-08:00 PM])
            var groupMatches = System.Text.RegularExpressions.Regex.Matches(
                reqNotes,
                @"Group\s+\d+:\s*([^\[]+)\[([^\]-]+)-([^\]]+)\]",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            // Extract per-group product segments if formatted as "Group1Products | Group2Products"
            string prodSection = productDetails;
            int groupMarkerIdx = prodSection.IndexOf(" • Group", StringComparison.OrdinalIgnoreCase);
            if (groupMarkerIdx >= 0)
            {
                prodSection = prodSection.Substring(0, groupMarkerIdx).Trim();
            }
            int noteMarkerIdx = prodSection.IndexOf(" • Note:", StringComparison.OrdinalIgnoreCase);
            if (noteMarkerIdx >= 0)
            {
                prodSection = prodSection.Substring(0, noteMarkerIdx).Trim();
            }

            string[] groupProductParts = prodSection.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries);

            var subscriptions = new List<Subscription>();
            if (groupMatches.Count >= 2)
            {
                // Create an independent active subscription contract per schedule group with its own specific rate
                for (int i = 0; i < groupMatches.Count; i++)
                {
                    var gm = groupMatches[i];
                    string groupDays = gm.Groups[1].Value.Trim().TrimEnd(';', ' ', ',');
                    string groupFrom = NormalizeTimeTo24Hour(gm.Groups[2].Value.Trim(), "07:00:00");
                    string groupTo = NormalizeTimeTo24Hour(gm.Groups[3].Value.Trim(), "08:00:00");

                    string groupProductDetails = i < groupProductParts.Length ? groupProductParts[i].Trim() : prodSection;
                    if (string.IsNullOrWhiteSpace(groupProductDetails))
                    {
                        groupProductDetails = $"{serviceName} Service";
                    }
                    decimal groupDailyRate = CalculateDailyRateForProducts(groupProductDetails);

                    subscriptions.Add(new Subscription
                    {
                        RequestId = requestId,
                        ResidentId = (int)req.resident_id,
                        ProviderId = (int)req.provider_id,
                        ServiceId = (int)req.service_id,
                        StartDate = startDate,
                        ProductDetails = groupProductDetails,
                        Schedule = groupDays,
                        BillingCycle = (string)(req.billing_cycle ?? "MONTHLY"),
                        VisitTime = groupFrom,
                        VisitEndTime = groupTo,
                        DailyRate = groupDailyRate
                    });
                }
            }
            else
            {
                // Single schedule group contract
                decimal singleDailyRate = CalculateDailyRateForProducts(prodSection);

                subscriptions.Add(new Subscription
                {
                    RequestId = requestId,
                    ResidentId = (int)req.resident_id,
                    ProviderId = (int)req.provider_id,
                    ServiceId = (int)req.service_id,
                    StartDate = startDate,
                    ProductDetails = !string.IsNullOrWhiteSpace(prodSection) ? prodSection : productDetails,
                    Schedule = (string)(req.selected_days ?? "Daily"),
                    BillingCycle = (string)(req.billing_cycle ?? "MONTHLY"),
                    VisitTime = (string)(req.from_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = (string)(req.to_time?.ToString() ?? "08:00 AM"),
                    DailyRate = singleDailyRate
                });
            }

            // 5. Notify the resident that their request was accepted!
            _context.Subscriptions.AddRange(subscriptions);
            _context.Notifications.Add(new Notification
            {
                UserId = (int)req.resident_id,
                Title = "Service Request Accepted! ??",
                Message = $"{providerName} accepted your {serviceName} request. Service is now active!",
                Type = "REQUEST"
            });
            await _context.SaveChangesAsync();
            int subId = subscriptions[0].SubscriptionId;

            await tx.CommitAsync();

            return Ok(new { message = "Request accepted and subscription activated!", subscriptionId = subId });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_ACCEPT_REQUEST

        // Helper 1: Check if provider already has 6 clients in this time slot
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_CHECK_IF_PROVIDER_AT_CAPACITY
        // Check karta hai ke provider ke shift slot mein jagah hai.
        // Endpoint: Backend helper.
        private async Task<bool> CheckIfProviderAtCapacity(int providerId, string days, string rawFrom, string rawTo)
        {
            var requestedDays = (days ?? "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday")
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            ServiceProviderController.TryParseTime(rawFrom, out TimeSpan reqFrom);
            ServiceProviderController.TryParseTime(rawTo, out TimeSpan reqTo);
            if (reqTo <= reqFrom)
            {
                reqTo = reqFrom.Add(TimeSpan.FromHours(1));
            }

            int startHour = reqFrom.Hours;
            int endHour = reqTo.Hours;
            if (reqTo.Minutes > 0 || reqTo.Seconds > 0)
            {
                endHour++;
            }
            if (endHour <= startHour)
            {
                endHour = startHour + 1;
            }

            var providerSubs = ((IEnumerable<dynamic>)await _context.Subscriptions
                .Where(row => row.ProviderId == providerId && row.Status == "ACTIVE")
                .Select(row => new { schedule = row.Schedule, visit_time = row.VisitTime, visit_end_time = row.VisitEndTime })
                .ToListAsync()).ToList();

            foreach (var day in requestedDays)
            {
                for (int h = startHour; h < endHour; h++)
                {
                    TimeSpan slotStart = TimeSpan.FromHours(h);
                    TimeSpan slotEnd = TimeSpan.FromHours(h + 1);

                    int booked = 0;
                    foreach (var sub in providerSubs)
                    {
                        string subSched = (string)(sub.schedule ?? "");
                        if (ServiceProviderController.DayMatches(subSched, day))
                        {
                            ServiceProviderController.TryParseTime((string)(sub.visit_time ?? ""), out TimeSpan sStart);
                            ServiceProviderController.TryParseTime((string)(sub.visit_end_time ?? ""), out TimeSpan sEnd);
                            if (sEnd <= sStart)
                            {
                                sEnd = sStart.Add(TimeSpan.FromHours(1));
                            }

                            if (ServiceProviderController.Overlaps(sStart, sEnd, slotStart, slotEnd))
                            {
                                booked++;
                            }
                        }
                    }

                    if (booked >= 6)
                    {
                        return true;
                    } // Max 6 clients reached
                }
            }
            return false;
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_CHECK_IF_PROVIDER_AT_CAPACITY

        // Helper 2: Read integer property from JSON safely
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_INT
        // JSON se poora number parhta hai.
        // Endpoint: Backend helper.
        private static int ReadInt(JsonElement body, params string[] names)
        {
            foreach (var name in names)
            {
                if (body.TryGetProperty(name, out var prop))
                {
                    if (prop.ValueKind == JsonValueKind.Number)
                    {
                        return prop.GetInt32();
                    }
                    if (int.TryParse(prop.GetString(), out var val))
                    {
                        return val;
                    }
                }
            }
            return 0;
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_INT

        // Helper 3: Read string property from JSON safely
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_STRING
        // JSON se text value parhta hai.
        // Endpoint: Backend helper.
        private static string ReadString(JsonElement body, params string[] names)
        {
            foreach (var name in names)
            {
                if (body.TryGetProperty(name, out var prop))
                {
                    return prop.GetString() ?? "";
                }
            }
            return "";
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_STRING

        // Helper 4: Read date (YYYY-MM-DD) from JSON safely
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_DATE
        // JSON se date parhta hai.
        // Endpoint: Backend helper.
        private string ReadDate(JsonElement body, params string[] names)
        {
            string raw = ReadString(body, names);
            if (DateTime.TryParse(raw, out DateTime dt))
            {
                return dt.ToString("yyyy-MM-dd");
            }
            if (raw.Length >= 10)
            {
                return raw.Substring(0, 10);
            }
            return _context.Clock.Now.ToString("yyyy-MM-dd");
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_DATE

        // Helper 5: Read list of days as comma-separated string
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_DAYS_LIST
        // Request se selected delivery days parhta hai.
        // Endpoint: Backend helper.
        private static string ReadDaysList(JsonElement body, params string[] names)
        {
            foreach (var name in names)
            {
                if (body.TryGetProperty(name, out var prop))
                {
                    if (prop.ValueKind == JsonValueKind.Array)
                    {
                        var list = new List<string>();
                        foreach (var item in prop.EnumerateArray())
                        {
                            var s = item.GetString();
                            if (!string.IsNullOrWhiteSpace(s))
                            {
                                list.Add(s);
                            }
                        }
                        return string.Join(",", list);
                    }
                    else if (prop.ValueKind == JsonValueKind.String)
                    {
                        return prop.GetString() ?? "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";
                    }
                }
            }
            return "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_READ_DAYS_LIST

        // Helper 6: Normalize time string to MySQL 24-hour "HH:mm:ss" format
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_NORMALIZE_TIME_TO24_HOUR
        // Time ko 24-hour format mein badalta hai.
        // Endpoint: Backend helper.
        private static string NormalizeTimeTo24Hour(string? rawTime, string defaultTime)
        {
            if (string.IsNullOrWhiteSpace(rawTime))
            {
                return defaultTime;
            }
            rawTime = rawTime.Trim();

            if (DateTime.TryParse(rawTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
            {
                return dt.ToString("HH:mm:ss");
            }
            if (DateTime.TryParse(rawTime, out DateTime dtLocal))
            {
                return dtLocal.ToString("HH:mm:ss");
            }
            if (TimeSpan.TryParse(rawTime, out TimeSpan ts))
            {
                return ts.ToString(@"hh\:mm\:ss");
            }

            try
            {
                bool isPm = rawTime.IndexOf("PM", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isAm = rawTime.IndexOf("AM", StringComparison.OrdinalIgnoreCase) >= 0;
                var clean = new string(rawTime.Where(c => char.IsDigit(c) || c == ':').ToArray());
                var parts = clean.Split(':');
                if (parts.Length > 0 && int.TryParse(parts[0], out int h))
                {
                    int m = parts.Length > 1 && int.TryParse(parts[1], out int parsedM) ? parsedM : 0;
                    if (isPm && h < 12)
                    {
                        h += 12;
                    }
                    if (isAm && h == 12)
                    {
                        h = 0;
                    }
                    return $"{h:D2}:{m:D2}:00";
                }
            }
            catch { }

            return defaultTime;
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_ACCEPT_AND_HELPERS_SERVICE_REQUEST_CONTROLLER_NORMALIZE_TIME_TO24_HOUR
    }
}
