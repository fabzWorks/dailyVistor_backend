using System.Globalization;
using System.Text.Json;
using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Route("api/extra-service-requests")]
public sealed class ExtraServiceRequestController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly AppDbContext _context;
    private readonly ClockReading _clock;

    public ExtraServiceRequestController(AppDbContext context, ClockReading clock)
    {
        _context = context;
        _clock = clock;
    }

    [HttpGet("resident/{residentId:int}")]
    public async Task<IActionResult> ForResident(int residentId)
    {
        var requests = await (from request in _context.ExtraServiceRequests
                              join subscription in _context.Subscriptions on request.SubscriptionId equals subscription.SubscriptionId
                              join provider in _context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
                              join user in _context.Users on provider.UserId equals user.UserId
                              join service in _context.Services on subscription.ServiceId equals service.ServiceId
                              where subscription.ResidentId == residentId
                              orderby request.ServiceDate descending, request.CreatedAt descending
                              select new { request, ProviderName = user.UserName, ServiceName = service.Service })
            .Take(100).ToListAsync();

        return Ok(requests.Select(row => ToResponse(row.request, row.ProviderName, row.ServiceName)));
    }

    [HttpGet("provider/{providerId:int}")]
    public async Task<IActionResult> ForProvider(int providerId)
    {
        var requests = await (from request in _context.ExtraServiceRequests
                              join subscription in _context.Subscriptions on request.SubscriptionId equals subscription.SubscriptionId
                              join provider in _context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
                              join resident in _context.Users on subscription.ResidentId equals resident.UserId
                              join service in _context.Services on subscription.ServiceId equals service.ServiceId
                              where subscription.ProviderId == providerId
                              orderby request.Status == "PENDING" descending, request.ServiceDate, request.CreatedAt descending
                              select new { request, ResidentName = resident.UserName, ServiceName = service.Service })
            .Take(100).ToListAsync();

        return Ok(requests.Select(row => ToResponse(row.request, row.ResidentName, row.ServiceName)));
    }

    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateExtraServiceRequest input) => CreateRequest(input, nextDayMilk: false);

    [HttpPost("next-day-milk")]
    public Task<IActionResult> CreateNextDayMilk([FromBody] CreateExtraServiceRequest input) => CreateRequest(input, nextDayMilk: true);

    private async Task<IActionResult> CreateRequest(CreateExtraServiceRequest input, bool nextDayMilk)
    {
        if (input.ResidentId <= 0 || input.SubscriptionId <= 0 || input.Items is not { Count: > 0 })
            return BadRequest(new { message = "Select at least one product for an active service." });

        await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        var subscriptionQuery = _context.Subscriptions.Where(row => row.SubscriptionId == input.SubscriptionId
            && row.ResidentId == input.ResidentId && row.Status == "ACTIVE");
        if (await subscriptionQuery.ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, row => row.Status)) == 0)
            return BadRequest(new { message = "Active resident subscription not found." });
        var subscription = await subscriptionQuery.SingleAsync();

        DateTime serviceDate = input.ServiceDate.Date;
        if (serviceDate < _clock.Today || subscription.StartDate.Date > serviceDate)
            return BadRequest(new { message = "Extra service date must be today or a future date after this subscription starts." });

        DeliveryRecipient? recipient = null;
        if (nextDayMilk)
        {
            if (serviceDate != _clock.Today.AddDays(1))
                return BadRequest(new { message = "Request extra milk one calendar day before delivery." });
            if (!await _context.Services.AnyAsync(row => row.ServiceId == subscription.ServiceId && row.Service == "Milk Delivery"))
                return BadRequest(new { message = "Select an active Milk Delivery subscription." });
            recipient = await FindRecipient(subscription, input.NeighbourId);
            if (recipient == null)
                return BadRequest(new { message = "Choose a saved neighbour with a delivery address, or add an address for yourself." });
        }

        var cutoff = DeliveryCutoff(serviceDate, subscription.VisitTime);
        if (cutoff.HasValue && _clock.Now >= cutoff.Value)
            return BadRequest(new { message = "Extra service requests close 30 minutes before delivery." });

        if (!nextDayMilk && await _context.AttendanceRecords.AnyAsync(row =>
            row.SubscriptionId == input.SubscriptionId && row.AttendanceDate == serviceDate
            && (row.Status == "OUT_OF_STATION" || row.VisitStatus == "ARRIVED" || row.VisitStatus == "COMPLETED")))
            return BadRequest(new { message = "This delivery has already started or is out of station." });

        bool pendingExists = await _context.ExtraServiceRequests.AnyAsync(row =>
            row.SubscriptionId == input.SubscriptionId && row.ServiceDate == serviceDate && row.Status == "PENDING"
            && (row.RecipientName != null) == nextDayMilk);
        if (pendingExists)
            return Conflict(new { message = "An extra service request is already waiting for the visitor." });

        var requestedIds = input.Items.Select(item => item.ProductId).Distinct().ToArray();
        if (requestedIds.Length != input.Items.Count || input.Items.Any(item => item.ProductId <= 0 || item.Quantity <= 0 || item.Quantity > 999))
            return BadRequest(new { message = "Product quantities or selection are invalid." });

        var catalog = await (from price in _context.ProviderPrices
                             join product in _context.Products on price.ProductId equals product.ProductId
                             where price.ProviderId == subscription.ProviderId
                                   && product.ServiceId == subscription.ServiceId
                                   && requestedIds.Contains(product.ProductId)
                             select new { product.ProductId, product.ProductName, product.Unit, price.Price })
            .ToListAsync();
        if (catalog.Count != requestedIds.Length)
            return BadRequest(new { message = "One or more products are not offered by this visitor for the subscribed service." });
        if (nextDayMilk && catalog.Any(product => !product.ProductName.Contains("milk", StringComparison.OrdinalIgnoreCase)))
            return BadRequest(new { message = "Choose milk products for this request." });

        var items = input.Items.Select(inputItem =>
        {
            var product = catalog.Single(row => row.ProductId == inputItem.ProductId);
            decimal total = Math.Round(product.Price * inputItem.Quantity, 2);
            return new ExtraServiceRequestItem(product.ProductId, product.ProductName, product.Unit,
                inputItem.Quantity, product.Price, total);
        }).ToList();

        var request = new ExtraServiceRequest
        {
            SubscriptionId = input.SubscriptionId,
            ServiceDate = serviceDate,
            NeighbourId = nextDayMilk ? input.NeighbourId : null,
            RecipientName = recipient?.Name,
            RecipientAddress = recipient?.Address,
            ItemsJson = JsonSerializer.Serialize(items, JsonOptions),
            TotalAmount = items.Sum(item => item.TotalPrice),
            Status = "PENDING",
            CreatedAt = _clock.Now,
        };
        _context.ExtraServiceRequests.Add(request);

        int providerUserId = await _context.ServiceProviders.Where(row => row.ProviderId == subscription.ProviderId)
            .Select(row => row.UserId).FirstOrDefaultAsync();
        if (providerUserId > 0)
        {
            string residentName = await _context.Users.Where(row => row.UserId == input.ResidentId)
                .Select(row => row.UserName).FirstOrDefaultAsync() ?? "Resident";
            _context.Notifications.Add(new Notification
            {
                UserId = providerUserId,
                Title = "Extra Service Request",
                Message = recipient == null
                    ? $"{residentName} requested extra products for {serviceDate:ddd, dd MMM} ({request.TotalAmount:0.00} Rs.)."
                    : $"{residentName} requested extra milk for {recipient.Name} on {serviceDate:ddd, dd MMM} ({request.TotalAmount:0.00} Rs.).",
                Type = "REQUEST",
            });
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(ToResponse(request, null, null));
    }

    [HttpPost("{requestId:int}/respond")]
    public async Task<IActionResult> Respond(int requestId, [FromBody] RespondExtraServiceRequest input)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var row = await (from request in _context.ExtraServiceRequests
                         join subscription in _context.Subscriptions on request.SubscriptionId equals subscription.SubscriptionId
                         where request.ExtraServiceRequestId == requestId
                         select new { Request = request, subscription.ProviderId, subscription.ResidentId, subscription.SubscriptionId, subscription.VisitTime })
            .FirstOrDefaultAsync();
        if (row == null) return NotFound(new { message = "Extra service request not found." });
        if (row.ProviderId != input.ProviderId) return BadRequest(new { message = "This request belongs to another visitor." });
        if (row.Request.Status != "PENDING") return Conflict(new { message = "This request has already been answered." });
        var cutoff = DeliveryCutoff(row.Request.ServiceDate, row.VisitTime);
        if (input.Accept && cutoff.HasValue && _clock.Now >= cutoff.Value)
            return BadRequest(new { message = "The request can no longer be accepted after the delivery cutoff." });

        row.Request.Status = input.Accept ? "ACCEPTED" : "DECLINED";
        row.Request.RespondedAt = _clock.Now;
        var updated = await _context.ExtraServiceRequests
            .Where(request => request.ExtraServiceRequestId == requestId && request.Status == "PENDING")
            .ExecuteUpdateAsync(update => update
                .SetProperty(request => request.Status, row.Request.Status)
                .SetProperty(request => request.RespondedAt, row.Request.RespondedAt));
        if (updated == 0) return Conflict(new { message = "This request has already been answered." });

        if (input.Accept && row.Request.RecipientName == null)
        {
            bool scheduledDateExists = await _context.AttendanceRecords.AnyAsync(attendance =>
                attendance.SubscriptionId == row.SubscriptionId && attendance.AttendanceDate == row.Request.ServiceDate.Date);
            if (!scheduledDateExists)
            {
                _context.AttendanceRecords.Add(new Attendance
                {
                    SubscriptionId = row.SubscriptionId,
                    AttendanceDate = row.Request.ServiceDate.Date,
                    Status = "PENDING",
                    VisitStatus = "SCHEDULED",
                    MarkedBy = "SYSTEM",
                    IsSkipped = false,
                    Quantity = 1m,
                });
            }
        }
        string action = input.Accept ? "accepted" : "declined";
        string delivery = row.Request.RecipientName == null ? "the extra service" : $"extra milk for {row.Request.RecipientName}";
        _context.Notifications.Add(new Notification
        {
            UserId = row.ResidentId,
            Title = input.Accept ? "Extra Service Request Accepted" : "Extra Service Request Declined",
            Message = input.Accept
                ? $"Your visitor accepted {delivery} on {row.Request.ServiceDate:ddd, dd MMM}. {row.Request.TotalAmount:0.00} Rs. has been added to this month's payment."
                : $"Your visitor declined {delivery} on {row.Request.ServiceDate:ddd, dd MMM}.",
            Type = "REQUEST",
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { message = $"Extra service request {action}.", Request = ToResponse(row.Request, null, null) });
    }

    private async Task<DeliveryRecipient?> FindRecipient(Subscription subscription, int? neighbourId)
    {
        string? savedAddress = null;
        string? name;
        int? userId;
        if (neighbourId.HasValue)
        {
            var neighbour = await _context.Alternates.SingleOrDefaultAsync(row => row.AlternateId == neighbourId
                && row.UserId == subscription.ResidentId && row.AlternateType == "NEIGHBOUR" && row.Status == "ACTIVE");
            if (neighbour == null) return null;
            name = neighbour.Name;
            userId = neighbour.LinkedUserId;
            savedAddress = neighbour.Address;
        }
        else
        {
            userId = subscription.ResidentId;
            name = await _context.Users.Where(user => user.UserId == userId).Select(user => user.UserName).SingleOrDefaultAsync();
        }

        var address = userId == null ? null : await _context.Addresses
            .Where(row => row.UserId == userId && ((row.AddressLine != null && row.AddressLine != "") || (row.Area != null && row.Area != "")))
            .OrderByDescending(row => neighbourId == null && row.AddressId == subscription.AddressId)
            .ThenByDescending(row => row.AddressId)
            .Select(row => row.AddressLine != null && row.AddressLine != "" ? row.AddressLine : row.Area)
            .FirstOrDefaultAsync();
        address = string.IsNullOrWhiteSpace(address) ? savedAddress : address;
        return string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(address) ? null : new DeliveryRecipient(name, address);
    }

    private static object ToResponse(ExtraServiceRequest request, string? otherPartyName, string? serviceName)
    {
        List<ExtraServiceRequestItem> items;
        try { items = JsonSerializer.Deserialize<List<ExtraServiceRequestItem>>(request.ItemsJson, JsonOptions) ?? []; }
        catch (JsonException) { items = []; }
        return new
        {
            request.ExtraServiceRequestId,
            request.SubscriptionId,
            request.ServiceDate,
            request.NeighbourId,
            request.RecipientName,
            request.RecipientAddress,
            Items = items,
            request.TotalAmount,
            request.Status,
            request.CreatedAt,
            request.RespondedAt,
            OtherPartyName = otherPartyName,
            ServiceName = serviceName,
        };
    }

    private static DateTime? DeliveryCutoff(DateTime serviceDate, string? visitTime)
    {
        var start = AttendanceController.ParseSlotTime(visitTime);
        return start.HasValue ? serviceDate.Date.Add(start.Value).AddMinutes(-30) : null;
    }

    private sealed record DeliveryRecipient(string Name, string Address);
}

public sealed record CreateExtraServiceRequest(int ResidentId, int SubscriptionId, DateTime ServiceDate, List<ExtraServiceRequestItemInput> Items, int? NeighbourId = null);
public sealed record ExtraServiceRequestItemInput(int ProductId, decimal Quantity);
public sealed record ExtraServiceRequestItem(int ProductId, string ProductName, string Unit, decimal Quantity, decimal UnitPrice, decimal TotalPrice);
public sealed record RespondExtraServiceRequest(int ProviderId, bool Accept);
