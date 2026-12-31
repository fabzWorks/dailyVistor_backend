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
    public async Task<IActionResult> Create([FromBody] CreateExtraServiceRequest input)
    {
        if (input.ResidentId <= 0 || input.SubscriptionId <= 0 || input.Items is not { Count: > 0 })
            return BadRequest(new { message = "Select at least one product for an active service." });

        var subscription = await _context.Subscriptions.FirstOrDefaultAsync(row => row.SubscriptionId == input.SubscriptionId);
        if (subscription == null || subscription.ResidentId != input.ResidentId || !string.Equals(subscription.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Active resident subscription not found." });

        DateTime serviceDate = input.ServiceDate.Date;
        if (serviceDate < _clock.Today || subscription.StartDate.Date > serviceDate)
            return BadRequest(new { message = "Extra service date must be today or a future date after this subscription starts." });

        var cutoff = DeliveryCutoff(serviceDate, subscription.VisitTime);
        if (cutoff.HasValue && _clock.Now >= cutoff.Value)
            return BadRequest(new { message = "Extra service requests close 30 minutes before delivery." });

        var attendance = await _context.AttendanceRecords.FirstOrDefaultAsync(row =>
            row.SubscriptionId == input.SubscriptionId && row.AttendanceDate == serviceDate);
        if (attendance?.Status == "OUT_OF_STATION" || attendance?.VisitStatus is "ARRIVED" or "COMPLETED")
            return BadRequest(new { message = "This delivery has already started or is out of station." });

        bool pendingExists = await _context.ExtraServiceRequests.AnyAsync(row =>
            row.SubscriptionId == input.SubscriptionId && row.ServiceDate == serviceDate && row.Status == "PENDING");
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
                Message = $"{residentName} requested extra products for {serviceDate:ddd, dd MMM} ({request.TotalAmount:0.00} Rs.).",
                Type = "REQUEST",
            });
        }

        await _context.SaveChangesAsync();
        return Ok(ToResponse(request, null, null));
    }

    [HttpPost("{requestId:int}/respond")]
    public async Task<IActionResult> Respond(int requestId, [FromBody] RespondExtraServiceRequest input)
    {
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
        if (input.Accept)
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
        _context.Notifications.Add(new Notification
        {
            UserId = row.ResidentId,
            Title = input.Accept ? "Extra Service Request Accepted" : "Extra Service Request Declined",
            Message = input.Accept
                ? $"Your visitor accepted the extra service for {row.Request.ServiceDate:ddd, dd MMM}. {row.Request.TotalAmount:0.00} Rs. has been added to this month's payment."
                : $"Your visitor declined the extra service request for {row.Request.ServiceDate:ddd, dd MMM}.",
            Type = "REQUEST",
        });

        await _context.SaveChangesAsync();
        return Ok(new { message = $"Extra service request {action}.", Request = ToResponse(row.Request, null, null) });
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
}

public sealed record CreateExtraServiceRequest(int ResidentId, int SubscriptionId, DateTime ServiceDate, List<ExtraServiceRequestItemInput> Items);
public sealed record ExtraServiceRequestItemInput(int ProductId, decimal Quantity);
public sealed record ExtraServiceRequestItem(int ProductId, string ProductName, string Unit, decimal Quantity, decimal UnitPrice, decimal TotalPrice);
public sealed record RespondExtraServiceRequest(int ProviderId, bool Accept);
