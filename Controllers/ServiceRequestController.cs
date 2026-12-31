// Service booking requests create karta hai aur resident aur provider ki lists deta hai.

using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using fyp2.Data;
using System.Text.Json;
using System.Globalization;

namespace fyp2.Controllers
{
    // Handles the flow of:
    // 1. Resident sending a service request to a provider (Milkman, Newspaper, etc.)
    // 2. Provider viewing pending requests
    // 3. Provider accepting request -> creates active Subscription
    // 4. Provider rejecting request -> notifies resident
    [ApiController]
    [Route("api/[controller]")]
    public partial class ServiceRequestController : ControllerBase
    {

        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER
        private readonly AppDbContext _context;

        // Controller ko uski database aur service dependencies deta hai.
        public ServiceRequestController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER_SERVICE_REQUEST_CONTROLLER

        // SEARCH ID: REQUEST_SERVICE_SEND

        [HttpPost("one-time")]
        public async Task<IActionResult> CreateOneTimeOrder([FromBody] JsonElement body)
        {
        try
        {
            int residentId = ReadInt(body, "residentId", "ResidentId");
            int providerId = ReadInt(body, "providerId", "ProviderId");
            string notes = ReadString(body, "notes", "Notes");
            if (residentId <= 0 || providerId <= 0 || !body.TryGetProperty("items", out var itemsJson) || itemsJson.ValueKind != JsonValueKind.Array)
                return BadRequest(new { message = "Resident, provider, and service items are required." });

            int actualProviderId = await _context.ServiceProviders.Where(row => row.ProviderId == providerId)
                .Select(row => row.ProviderId).FirstOrDefaultAsync();
            if (actualProviderId <= 0) return NotFound(new { message = "Service provider not found." });

            int serviceId = await _context.ServiceProviders.Where(row => row.ProviderId == actualProviderId)
                .Select(row => row.ServiceId).FirstOrDefaultAsync();
            var service = await _context.Services.Where(row => row.ServiceId == serviceId)
                .Select(row => row.Service).FirstOrDefaultAsync();
            if (service == null) return BadRequest(new { message = "Provider service was not found." });

            var requestedItems = new List<(string Name, decimal Quantity)>();
            foreach (var item in itemsJson.EnumerateArray())
            {
                string name = item.TryGetProperty("productName", out var productName) ? productName.GetString()?.Trim() ?? "" : "";
                decimal quantity = item.TryGetProperty("quantity", out var quantityJson) && quantityJson.TryGetDecimal(out var parsed) ? parsed : 0m;
                if (string.IsNullOrWhiteSpace(name) || quantity <= 0m || quantity > 20m)
                    return BadRequest(new { message = "Each service item needs a valid name and quantity." });
                requestedItems.Add((name, quantity));
            }
            if (requestedItems.Count == 0) return BadRequest(new { message = "Choose at least one service item." });

            var prices = await (
                from price in _context.ProviderPrices
                join product in _context.Products on price.ProductId equals product.ProductId
                where price.ProviderId == actualProviderId && product.ServiceId == serviceId
                select new { product.ProductName, product.Unit, price.Price })
                .ToListAsync();
            var pricedItems = new List<object>();
            decimal total = 0m;
            foreach (var item in requestedItems)
            {
                var price = prices.FirstOrDefault(row => string.Equals(row.ProductName, item.Name, StringComparison.OrdinalIgnoreCase));
                if (price == null) return BadRequest(new { message = $"{item.Name} has no saved price for this provider." });
                decimal lineTotal = Math.Round(price.Price * item.Quantity, 2);
                total += lineTotal;
                pricedItems.Add(new { productName = price.ProductName, unit = price.Unit, quantity = item.Quantity, unitPrice = price.Price, lineTotal });
            }

            DateTime today = _context.Clock.Today;
            string fromTime = NormalizeTimeTo24Hour(ReadString(body, "fromTime", "FromTime"), "06:00:00");
            string toTime = NormalizeTimeTo24Hour(ReadString(body, "toTime", "ToTime"), "07:00:00");
            string itemSummary = string.Join(", ", requestedItems.Select(item => $"{item.Name} ({item.Quantity})"));
            var order = new ServiceRequest
            {
                ResidentId = residentId,
                ProviderId = actualProviderId,
                ServiceId = serviceId,
                StartDate = today,
                SelectedDays = today.ToString("dddd", CultureInfo.InvariantCulture),
                FromTime = TimeSpan.Parse(fromTime, CultureInfo.InvariantCulture),
                ToTime = TimeSpan.Parse(toTime, CultureInfo.InvariantCulture),
                Status = "PENDING",
                RequestType = "ONE_TIME",
                BillingCycle = "DAILY",
                TotalAmount = Math.Round(total, 2),
                PaymentStatus = "UNPAID",
                Notes = $"{JsonSerializer.Serialize(pricedItems)}{(string.IsNullOrWhiteSpace(notes) ? "" : $" • Note: {notes.Trim()}")}".Length <= 500
                    ? $"{JsonSerializer.Serialize(pricedItems)}{(string.IsNullOrWhiteSpace(notes) ? "" : $" • Note: {notes.Trim()}")}"
                    : JsonSerializer.Serialize(pricedItems)
            };
            _context.ServiceRequests.Add(order);
            await _context.SaveChangesAsync();

            int providerUserId = await _context.ServiceProviders.Where(row => row.ProviderId == actualProviderId)
                .Select(row => row.UserId).FirstOrDefaultAsync();
            string residentName = await _context.Users.Where(row => row.UserId == residentId)
                .Select(row => row.UserName).FirstOrDefaultAsync() ?? "Resident";
            _context.Notifications.Add(new Notification
            {
                UserId = providerUserId,
                Title = $"One-time {service} order",
                Message = $"{residentName} ordered {itemSummary} for today. Total: Rs. {order.TotalAmount:0.00}.",
                Type = "REQUEST",
                IsRead = false,
                CreatedAt = _context.Clock.Now
            });
            await _context.SaveChangesAsync();

            return StatusCode(201, new { requestId = order.RequestId, status = order.Status, totalAmount = order.TotalAmount, paymentMethod = "CASH" });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        [HttpPost("{requestId}/ensure-delivery")]
        public async Task<IActionResult> EnsureAcceptedOneTimeDelivery(int requestId)
        {
        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            // Lock the order row so two retries cannot both see "no delivery" and insert duplicates.
            var order = await _context.ServiceRequests
                .FromSqlInterpolated($"SELECT * FROM ServiceRequest WHERE request_id = {requestId} FOR UPDATE")
                .FirstOrDefaultAsync(row => row.RequestType == "ONE_TIME");
            if (order == null) return NotFound(new { message = "One-time order not found." });
            if (order.Status is not ("ACCEPTED" or "DELIVERED" or "COMPLETED"))
                return Conflict(new { message = "Only an accepted order can be added to the delivery route." });
            if (order.StartDate.Date != _context.Clock.Today)
                return Conflict(new { message = "This one-time order is not for today." });

            var subscription = await _context.Subscriptions.FirstOrDefaultAsync(row => row.RequestId == order.RequestId);
            if (subscription == null)
            {
                subscription = BuildOneTimeDeliverySubscription(order);
                _context.Subscriptions.Add(subscription);
                await _context.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return Ok(new { requestId = order.RequestId, subscriptionId = subscription.SubscriptionId, status = order.Status });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        private Subscription BuildOneTimeDeliverySubscription(ServiceRequest order)
        {
            string productDetails = order.Notes ?? "Service order";
            try
            {
                using var document = JsonDocument.Parse(productDetails.Split(" • Note: ", StringSplitOptions.None)[0]);
                if (document.RootElement.ValueKind == JsonValueKind.Array)
                {
                    productDetails = string.Join(", ", document.RootElement.EnumerateArray().Select(item =>
                    {
                        string name = item.TryGetProperty("productName", out var product) ? product.GetString() ?? "Service item" : "Service item";
                        string unit = item.TryGetProperty("unit", out var unitValue) ? unitValue.GetString() ?? "" : "";
                        decimal quantity = item.TryGetProperty("quantity", out var quantityValue) && quantityValue.TryGetDecimal(out var parsed) ? parsed : 1m;
                        return $"{name} ({quantity:0.##} {unit})".Trim();
                    }));
                }
            }
            catch { }

            return new Subscription
            {
                RequestId = order.RequestId,
                ResidentId = order.ResidentId,
                ProviderId = order.ProviderId,
                ServiceId = order.ServiceId,
                AddressId = order.AddressId,
                StartDate = order.StartDate.Date,
                Schedule = order.StartDate.ToString("dddd", CultureInfo.InvariantCulture),
                BillingCycle = "DAILY",
                VisitTime = order.FromTime.ToString(@"hh\:mm"),
                VisitEndTime = order.ToTime.ToString(@"hh\:mm"),
                DailyRate = order.TotalAmount ?? 0m,
                ProductDetails = productDetails,
                Status = "ACTIVE"
            };
        }
        // DATABASE: ServiceProvider, Service, ServiceRequest, User, Notification.
        // Resident ki new service request validate aur save karta hai.
        // Frontend: Resident Request Service.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/servicerequest
        // Endpoint: POST /api/servicerequest/create
        // Endpoint: POST /api/residents/service-request
        [HttpPost("create")]
        public async Task<IActionResult> CreateServiceRequest([FromBody] JsonElement body)
        {
        try
        {
            // STEP 1: READ INPUT PARAMETERS SAFELY FROM JSON BODY
            int residentId = ReadInt(body, "residentId", "ResidentId");
            int providerId = ReadInt(body, "providerId", "ProviderId");
            string serviceType = ReadString(body, "serviceType", "ServiceType");

            if (residentId <= 0 || providerId <= 0)
            {
                return BadRequest(new { message = "ResidentId and ProviderId are required." });
            }

            try
            {

                // STEP 2: FIND EXACT PROVIDER ID (CHECK provider_id FIRST, FALLBACK TO user_id ONLY IF NOT FOUND)
                int actualProvId = await _context.ServiceProviders
                    .Where(row => row.ProviderId == providerId)
                    .Select(row => row.ProviderId)
                    .FirstOrDefaultAsync();
                if (actualProvId <= 0)
                {
                    actualProvId = await _context.ServiceProviders
                        .Where(row => row.UserId == providerId)
                        .Select(row => row.ProviderId)
                        .FirstOrDefaultAsync();
                }
                if (actualProvId > 0)
                {
                    providerId = actualProvId;
                }

                // STEP 3: FIND SERVICE ID (FROM PROVIDER OR SERVICE NAME)
                int provServiceId = await _context.ServiceProviders
                    .Where(row => row.ProviderId == providerId)
                    .Select(row => row.ServiceId)
                    .FirstOrDefaultAsync();
                int serviceId = provServiceId > 0 ? provServiceId : 1;

                if (provServiceId <= 0 && !string.IsNullOrWhiteSpace(serviceType))
                {

                    var foundId = await _context.Services
                        .Where(row => row.Service == serviceType.Trim())
                        .Select(row => (int?)row.ServiceId)
                        .FirstOrDefaultAsync();
                    if (foundId.HasValue)
                    {
                        serviceId = foundId.Value;
                    }
                    else
                    {
                        string search = $"%{serviceType.Trim()}%";
                        var altId = await _context.Services.Where(item => EF.Functions.Like(item.Service, search))
                            .Select(item => (int?)item.ServiceId).FirstOrDefaultAsync();
                        if (altId.HasValue)
                        {
                            serviceId = altId.Value;
                        }
                    }
                }

                // STEP 4: PARSE START DATE, DAYS, AND DELIVERY TIME WINDOW
                string startDate = ReadDate(body, "startDate", "StartDate");
                string selectedDays = ReadDaysList(body, "selectedDays", "SelectedDays");
                string fromTime = NormalizeTimeTo24Hour(ReadString(body, "fromTime", "FromTime"), "06:00:00");
                string toTime = NormalizeTimeTo24Hour(ReadString(body, "toTime", "ToTime"), "11:00:00");
                string notes = ReadString(body, "notes", "Notes");
                string billingCycle = ReadString(body, "billingCycle", "BillingCycle").Trim().ToUpperInvariant();
                if (billingCycle is not ("MONTHLY" or "WEEKLY")) billingCycle = "MONTHLY";
                string? safeNotes = string.IsNullOrWhiteSpace(notes) ? null : (notes.Length > 500 ? notes.Substring(0, 500) : notes);

                // STEP 5: SAVE TO DATABASE (TABLE: ServiceRequest)
                // SEARCH ID: REQUEST_SERVICE_DATABASE_INSERT
                // RELATED SEARCH ID: REQUEST_SERVICE_SEND
                var request = new ServiceRequest
                {
                    ResidentId = residentId,
                    ProviderId = providerId,
                    ServiceId = serviceId,
                    StartDate = DateTime.ParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    SelectedDays = selectedDays,
                    FromTime = TimeSpan.Parse(fromTime, CultureInfo.InvariantCulture),
                    ToTime = TimeSpan.Parse(toTime, CultureInfo.InvariantCulture),
                    Status = "PENDING",
                    BillingCycle = billingCycle,
                    Notes = safeNotes
                };
                _context.ServiceRequests.Add(request);
                await _context.SaveChangesAsync();
                int requestId = request.RequestId;

                // STEP 6: SEND IN-APP NOTIFICATION TO THE PROVIDER
                try
                {
                    int? provUserId = await _context.ServiceProviders
                        .Where(row => row.ProviderId == providerId)
                        .Select(row => (int?)row.UserId)
                        .FirstOrDefaultAsync();
                    if (provUserId.HasValue)
                    {
                        string resName = await _context.Users
                            .Where(row => row.UserId == residentId)
                            .Select(row => row.UserName)
                            .FirstOrDefaultAsync() ?? "Resident";

                        var notification = new Notification

                        {

                            UserId = provUserId.Value,

                            Title = "New Service Request",

                            Message = $"{resName} sent a subscription request starting on {startDate}.",

                            Type = "REQUEST"

                        };

                        _context.Notifications.Add(notification);

                        await _context.SaveChangesAsync();
                    }
                }
                catch { }

                // STEP 7: RETURN SUCCESS RESPONSE
                return StatusCode(201, new
                {
                    message = "Service request sent successfully",
                    requestId = requestId,
                    status = "PENDING"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Service request failed: " + ex.Message });
            }

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: REQUEST_SERVICE_SEND

        // SEARCH ID: REQUEST_SERVICE_LIST
        // DATABASE: ServiceRequest, User, Address, Service, ServiceProvider.
        // Provider ki incoming service requests list karta hai.
        // Frontend: Visitor Portal.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/servicerequest/provider/{providerId}
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {
        try
        {

            // 1. Get service requests strictly for this provider_id (never collide with another provider's user_id)

            var rawRequests = ((IEnumerable<dynamic>)await _context.ServiceRequests
                .Where(sr => sr.ProviderId == providerId)
                .OrderByDescending(sr => sr.RequestId)
                .Select(sr => new
                {
                    request_id = sr.RequestId,
                    resident_id = sr.ResidentId,
                    provider_id = sr.ProviderId,
                    service_id = sr.ServiceId,
                    start_date = sr.StartDate,
                    address_id = sr.AddressId,
                    selected_days = sr.SelectedDays,
                    from_time = sr.FromTime,
                    to_time = sr.ToTime,
                    status = sr.Status,
                    request_type = sr.RequestType,
                    billing_cycle = sr.BillingCycle,
                    total_amount = sr.TotalAmount,
                    payment_status = sr.PaymentStatus,
                    payment_method = sr.PaymentMethod,
                    paid_at = sr.PaidAt,
                    delivered_at = sr.DeliveredAt,
                    notes = sr.Notes,
                    created_at = sr.CreatedAt
                })
                .ToListAsync()).ToList();
            var result = new List<dynamic>();
            int providerUserIdForMap = await _context.ServiceProviders.Where(row => row.ProviderId == providerId)
                .Select(row => row.UserId).FirstOrDefaultAsync();
            var providerAddress = (dynamic?)await _context.Addresses
                .Where(row => row.UserId == providerUserIdForMap)
                .OrderByDescending(row => row.AddressId)
                .Select(row => new { latitude = row.Latitude, longitude = row.Longitude })
                .FirstOrDefaultAsync();

            // 2. In a simple loop, look up resident name, address, and service name
            foreach (var r in rawRequests)
            {
                int resId = (int)r.resident_id;
                int srvId = (int)r.service_id;

                var resident = (dynamic?)await _context.Users
                    .Where(row => row.UserId == resId)
                    .Select(row => new { user_name = row.UserName, contact_no = row.ContactNo })
                    .FirstOrDefaultAsync();

                var address = (dynamic?)await _context.Addresses
                    .Where(row => row.UserId == resId)
                    .OrderByDescending(row => row.AddressId)
                    .Select(row => new { area = row.Area, address_line = row.AddressLine, latitude = row.Latitude, longitude = row.Longitude })
                    .FirstOrDefaultAsync();

                string resArea = "Islamabad";
                if (address != null)
                {
                    try { if (address.area != null)
                    {
                        resArea = (string)(address.address_line ?? address.area);
                    } } catch {}
                }

                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                result.Add(new
                {
                    RequestId = (int)r.request_id,
                    ResidentId = resId,
                    ResidentName = resident != null ? (string)resident.user_name : "Resident",
                    ResidentContact = resident != null ? (string)resident.contact_no : "",
                    ResidentAddress = resArea,
                    ResidentLatitude = address != null ? (decimal?)address.latitude : null,
                    ResidentLongitude = address != null ? (decimal?)address.longitude : null,
                    ProviderLatitude = providerAddress != null ? (decimal?)providerAddress.latitude : null,
                    ProviderLongitude = providerAddress != null ? (decimal?)providerAddress.longitude : null,
                    ProviderId = (int)r.provider_id,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    StartDate = r.start_date != null ? Convert.ToDateTime(r.start_date).ToString("yyyy-MM-dd") : null,
                    SelectedDays = (string)(r.selected_days ?? "Daily"),
                    FromTime = (string)(r.from_time?.ToString() ?? "07:00 AM"),
                    ToTime = (string)(r.to_time?.ToString() ?? "08:00 AM"),
                    Status = (string)r.status,
                    RequestType = (string)(r.request_type ?? "SUBSCRIPTION"),
                    BillingCycle = (string)(r.billing_cycle ?? "MONTHLY"),
                    TotalAmount = (decimal?)r.total_amount,
                    PaymentStatus = (string?)(r.payment_status ?? "NONE"),
                    PaymentMethod = (string?)r.payment_method,
                    PaidAt = r.paid_at,
                    DeliveredAt = r.delivered_at,
                    Notes = (string)(r.notes ?? ""),
                    CreatedAt = r.created_at
                });
            }

            return Ok(result);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: REQUEST_SERVICE_LIST
        // DATABASE: ServiceRequest, ServiceProvider, User, Service, Address.
        // Resident ki service requests list karta hai.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: GET /api/servicerequest/resident/{residentId}
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {
        try
        {

            // 1. Get service requests sent by this resident

            var rawRequests = ((IEnumerable<dynamic>)await _context.ServiceRequests
                .Where(row => row.ResidentId == residentId)
                .OrderByDescending(row => row.RequestId)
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
                    payment_status = row.PaymentStatus,
                    payment_method = row.PaymentMethod,
                    paid_at = row.PaidAt,
                    delivered_at = row.DeliveredAt,
                    notes = row.Notes,
                    created_at = row.CreatedAt
                })
                .ToListAsync()).ToList();
            var result = new List<dynamic>();

            // 2. In a simple loop, look up provider name and service name
            foreach (var r in rawRequests)
            {
                int provId = (int)r.provider_id;
                int srvId = (int)r.service_id;

                var provider = (dynamic?)await (from sp in _context.ServiceProviders
                join u in _context.Users on sp.UserId equals u.UserId
                where sp.ProviderId == provId
                select new { user_name = u.UserName, contact_no = u.ContactNo })
                    .FirstOrDefaultAsync();

                string serviceName = await _context.Services
                    .Where(row => row.ServiceId == srvId)
                    .Select(row => row.Service)
                    .FirstOrDefaultAsync() ?? "Service";

                result.Add(new
                {
                    RequestId = (int)r.request_id,
                    ResidentId = (int)r.resident_id,
                    ProviderId = provId,
                    ProviderName = provider != null ? (string)provider.user_name : "Service Provider",
                    ProviderContact = provider != null ? (string)provider.contact_no : "",
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    StartDate = r.start_date != null ? Convert.ToDateTime(r.start_date).ToString("yyyy-MM-dd") : null,
                    SelectedDays = (string)(r.selected_days ?? "Daily"),
                    FromTime = (string)(r.from_time?.ToString() ?? "07:00 AM"),
                    ToTime = (string)(r.to_time?.ToString() ?? "08:00 AM"),
                    Status = (string)r.status,
                    RequestType = (string)(r.request_type ?? "SUBSCRIPTION"),
                    BillingCycle = (string)(r.billing_cycle ?? "MONTHLY"),
                    TotalAmount = (decimal?)r.total_amount,
                    PaymentStatus = (string?)(r.payment_status ?? "NONE"),
                    PaymentMethod = (string?)r.payment_method,
                    PaidAt = r.paid_at,
                    DeliveredAt = r.delivered_at,
                    Notes = (string)(r.notes ?? ""),
                    CreatedAt = r.created_at
                });
            }

            return Ok(result);

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: REQUEST_SERVICE_LIST

        [HttpPost("{requestId}/delivered")]
        public async Task<IActionResult> MarkOneTimeDelivered(int requestId)
        {
        try
        {
            var order = await _context.ServiceRequests.FirstOrDefaultAsync(row => row.RequestId == requestId && row.RequestType == "ONE_TIME");
            if (order == null) return NotFound(new { message = "One-time order not found." });
            if (order.Status != "ACCEPTED") return Conflict(new { message = "Only an accepted order can be marked delivered." });
            order.Status = "DELIVERED";
            order.DeliveredAt = _context.Clock.Now;
            await _context.SaveChangesAsync();
            string serviceName = await _context.Services.Where(row => row.ServiceId == order.ServiceId).Select(row => row.Service).FirstOrDefaultAsync() ?? "Service";
            _context.Notifications.Add(new Notification
            {
                UserId = order.ResidentId,
                Title = "Milk delivered",
                Message = $"Your one-time {serviceName} order arrived. Please pay Rs. {order.TotalAmount:0.00} in cash.",
                Type = "PAYMENT",
                IsRead = false,
                CreatedAt = _context.Clock.Now
            });
            await _context.SaveChangesAsync();
            return Ok(new { message = "Order marked delivered." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        [HttpPost("{requestId}/pay")]
        public async Task<IActionResult> RecordCashPayment(int requestId)
        {
        try
        {
            var order = await _context.ServiceRequests.FirstOrDefaultAsync(row => row.RequestId == requestId && row.RequestType == "ONE_TIME");
            if (order == null) return NotFound(new { message = "One-time order not found." });
            if (order.Status != "DELIVERED") return Conflict(new { message = "Cash payment can be recorded after delivery." });
            if (order.PaymentStatus == "PAID") return Ok(new { message = "Payment is already confirmed." });
            order.PaymentStatus = "PAID_PENDING_CONFIRMATION";
            order.PaymentMethod = "CASH";
            order.PaidAt = _context.Clock.Now;
            await _context.SaveChangesAsync();
            int providerUserId = await _context.ServiceProviders.Where(row => row.ProviderId == order.ProviderId).Select(row => row.UserId).FirstOrDefaultAsync();
            _context.Notifications.Add(new Notification
            {
                UserId = providerUserId,
                Title = "Confirm cash payment",
                Message = $"Resident marked Rs. {order.TotalAmount:0.00} cash as paid for order #{order.RequestId}. Confirm when received.",
                Type = "PAYMENT",
                IsRead = false,
                CreatedAt = _context.Clock.Now
            });
            await _context.SaveChangesAsync();
            return Ok(new { message = "Cash payment recorded; waiting for provider confirmation." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        [HttpPost("{requestId}/confirm-payment")]
        public async Task<IActionResult> ConfirmCashPayment(int requestId)
        {
        try
        {
            var order = await _context.ServiceRequests.FirstOrDefaultAsync(row => row.RequestId == requestId && row.RequestType == "ONE_TIME");
            if (order == null) return NotFound(new { message = "One-time order not found." });
            if (order.PaymentStatus != "PAID_PENDING_CONFIRMATION") return Conflict(new { message = "There is no cash payment waiting for confirmation." });
            order.PaymentStatus = "PAID";
            order.Status = "COMPLETED";
            await _context.SaveChangesAsync();
            await _context.Database.ExecuteSqlInterpolatedAsync($@"INSERT INTO Payment (subscription_id, billing_month, present_days, daily_rate, total_amount, status, payment_method, payment_date, confirmed_by_provider)
                SELECT subscription_id, CONCAT('D', DATE_FORMAT(start_date, '%Y-%m-%d')), 1, {order.TotalAmount ?? 0}, {order.TotalAmount ?? 0}, 'PAID', 'CASH', CURDATE(), 1
                FROM Subscription WHERE request_id={requestId} LIMIT 1
                ON DUPLICATE KEY UPDATE total_amount=VALUES(total_amount), status='PAID', confirmed_by_provider=1");
            string receiptNumber = $"ORDER-{order.StartDate:yyyyMMdd}-{order.RequestId:D6}";
            _context.Notifications.Add(new Notification
            {
                UserId = order.ResidentId,
                Title = "Payment receipt ready",
                Message = $"Cash payment confirmed. Receipt {receiptNumber}: Rs. {order.TotalAmount:0.00}.",
                Type = "PAYMENT",
                IsRead = false,
                CreatedAt = _context.Clock.Now
            });
            await _context.SaveChangesAsync();
            return Ok(new { message = "Cash payment confirmed.", receiptNumber, amount = order.TotalAmount, paymentMethod = order.PaymentMethod, paidAt = order.PaidAt });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }

        // SEARCH ID: REQUEST_SERVICE_REJECT
        // DATABASE: ServiceRequest, Service, ServiceProvider, User, Notification.
        // Provider ki taraf se service request reject karta hai.
        // Frontend: Visitor Portal.
        // Base URL: http://127.0.0.1:5298
        // Endpoint: POST /api/servicerequest/{requestId}/reject
        [HttpPost("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(int requestId)
        {
        try
        {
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
                    notes = row.Notes,
                    created_at = row.CreatedAt
                })
                .FirstOrDefaultAsync();
            if (req == null)
            {
                return NotFound(new { message = "Service request not found." });
            }
            if (((string)req.status).ToUpperInvariant() != "PENDING")
            {
                return Conflict(new { message = $"Cannot reject request. It is already {req.status}." });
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

            // Mark request as REJECTED atomically (only if still PENDING)
            int rowsRejected = await _context.ServiceRequests
                .Where(row => row.RequestId == requestId && row.Status == "PENDING")
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Status, "REJECTED"));
            if (rowsRejected == 0)
            {
                return Conflict(new { message = "Cannot reject request. It is no longer pending." });
            }

            // Notify resident that request was declined
            var notification = new Notification
            {
                UserId = (int)req.resident_id,
                Title = "Service Request Declined",
                Message = $"{providerName} was unable to accept your {serviceName} request.",
                Type = "REQUEST"
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Request rejected." });

        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.Message);
        }
    }
        // SEARCH ID: REQUEST_SERVICE_REJECT

        // 🛠️ BEGINNER-FRIENDLY HELPER FUNCTIONS

    }
}
