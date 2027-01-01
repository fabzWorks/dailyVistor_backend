using fyp2.Data;
using fyp2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Controllers;

[ApiController]
[Route("api/split-service")]
public sealed class SplitServiceController(AppDbContext context) : ControllerBase
{
    private const string NeighboursPending = "NEIGHBOURS_PENDING";
    private const string ProviderPending = "PROVIDER_PENDING";
    private const string Assigned = "ASSIGNED";
    private const string Skipped = "SKIPPED";

    [HttpGet("options/{subscriptionId:int}")]
    public async Task<IActionResult> GetOptions(int subscriptionId, int userId)
    {
        var delivery = await Deliveries(userId, subscriptionId).SingleOrDefaultAsync();
        if (delivery == null) return NotFound(new { message = "Active service not found." });

        return Ok(await ConnectedNeighbours(delivery.Subscription.ResidentId).ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSplit input)
    {
        var date = input.ServiceDate.Date;
        if (date < context.Clock.Today || input.FirstNeighbourId == input.SecondNeighbourId)
            return BadRequest(new { message = "Select a current or future delivery date and two different neighbours." });

        await using var transaction = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
        var delivery = await Deliveries(input.UserId, input.SubscriptionId).SingleOrDefaultAsync();
        if (delivery == null) return NotFound(new { message = "Active service not found." });
        var subscription = delivery.Subscription;

        // Serialize requests for this subscription, including retries and late visit requests.
        await context.Subscriptions.Where(row => row.SubscriptionId == input.SubscriptionId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, row => row.Status));

        var duplicate = await (
            from existingPeriod in context.OutOfStationPeriods
            join existingSplit in context.SplitServices on existingPeriod.OosId equals existingSplit.SplitServiceId
            where existingPeriod.SubscriptionId == input.SubscriptionId && existingPeriod.StartDate == date
                && existingPeriod.Status == "ACTIVE" && existingSplit.InitiatorId == input.UserId
                && ((existingSplit.FirstNeighbourId == input.FirstNeighbourId && existingSplit.SecondNeighbourId == input.SecondNeighbourId)
                    || (existingSplit.FirstNeighbourId == input.SecondNeighbourId && existingSplit.SecondNeighbourId == input.FirstNeighbourId))
            select existingSplit.SplitServiceId).SingleOrDefaultAsync();
        if (duplicate != 0)
            return Ok(new { splitServiceId = duplicate, message = "A split request already exists for this delivery." });

        if (subscription.StartDate > date || !AttendanceController.IsScheduledForDate(subscription.Schedule, date))
            return BadRequest(new { message = "This service is not scheduled on the selected date." });

        var neighbours = await ConnectedNeighbours(subscription.ResidentId, [input.FirstNeighbourId, input.SecondNeighbourId])
            .ToListAsync();
        if (neighbours.Count != 2)
            return BadRequest(new { message = "Select two connected resident neighbours with delivery addresses." });

        var hasLeave = await context.OutOfStationPeriods.AnyAsync(period =>
            (period.UserId == subscription.ResidentId || period.UserId == delivery.ProviderUserId)
            && (period.SubscriptionId == null || period.SubscriptionId == input.SubscriptionId)
            && period.StartDate <= date && period.EndDate >= date
            && (period.Status == "ACTIVE" || period.Status == "PENDING" || (period.Action == "LATE" && period.Status != "CANCELLED")));
        var hasAdjustment = await context.AttendanceRecords.AnyAsync(record => record.SubscriptionId == input.SubscriptionId
            && record.AttendanceDate == date && (record.RequestedAt != null || record.IsSkipped == true
                || (record.Status != "PENDING" && !(record.Status == "ABSENT" && record.VisitStatus == "DELAYED"))
                || (record.VisitStatus != "SCHEDULED" && record.VisitStatus != "UPCOMING" && record.VisitStatus != "DELAYED")));
        var hasExtraService = await context.ExtraServiceRequests.AnyAsync(request => request.RecipientName == null && request.SubscriptionId == input.SubscriptionId
            && request.ServiceDate == date && (request.Status == "PENDING" || request.Status == "ACCEPTED"));
        if (hasLeave || hasAdjustment || hasExtraService)
            return Conflict(new { message = "This delivery already started or has another service arrangement." });

        var period = new OutOfStation
        {
            UserId = subscription.ResidentId, UserRole = "RESIDENT", SubscriptionId = input.SubscriptionId,
            StartDate = date, EndDate = date, Action = "PAUSE", Status = "ACTIVE",
        };
        context.OutOfStationPeriods.Add(period);
        await context.SaveChangesAsync();

        var split = new SplitService
        {
            SplitServiceId = period.OosId, InitiatorId = input.UserId, ProviderUserId = delivery.ProviderUserId,
            FirstNeighbourId = input.FirstNeighbourId, SecondNeighbourId = input.SecondNeighbourId,
        };
        context.SplitServices.Add(split);
        foreach (var neighbour in neighbours)
            Notify(neighbour.UserId, "Split Service Request",
                $"Can you receive 50% of {delivery.ResidentName}'s {delivery.ServiceName} on {date:dd MMM yyyy}?", split.SplitServiceId);
        if (input.UserId != subscription.ResidentId)
            Notify(subscription.ResidentId, "Split Service Requested",
                $"Your visitor requested to split your {delivery.ServiceName} on {date:dd MMM yyyy} between {neighbours[0].Name} and {neighbours[1].Name}.",
                split.SplitServiceId);

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { split.SplitServiceId, message = "Split service requests sent to both neighbours." });
    }

    [HttpPost("{id:int}/respond")]
    public async Task<IActionResult> Respond(int id, SplitResponse input)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var changed = await context.SplitServices.Where(split => split.SplitServiceId == id
            && (split.FirstNeighbourId == input.UserId || split.SecondNeighbourId == input.UserId || split.ProviderUserId == input.UserId))
            .ExecuteUpdateAsync(update => update.SetProperty(split => split.Status, split => split.Status));
        if (changed == 0) return NotFound(new { message = "Split service request not found." });

        var split = await context.SplitServices.AsTracking().SingleAsync(row => row.SplitServiceId == id);
        var period = await context.OutOfStationPeriods.SingleAsync(row => row.OosId == id);
        var delivery = await Deliveries(period.UserId, period.SubscriptionId).SingleOrDefaultAsync();
        if (period.Status != "ACTIVE" || period.StartDate < context.Clock.Today
            || delivery == null || delivery.ProviderUserId != split.ProviderUserId)
            return Conflict(new { message = "This split is no longer available." });

        var providerReply = input.UserId == split.ProviderUserId;
        var firstNeighbour = input.UserId == split.FirstNeighbourId;
        if (providerReply ? split.Status != ProviderPending
            : split.Status != NeighboursPending || (firstNeighbour ? split.FirstAccepted : split.SecondAccepted))
            return Conflict(new { message = "This request is no longer awaiting your response." });

        var description = $"{delivery.ResidentName}'s {delivery.ServiceName} on {period.StartDate:dd MMM yyyy}";
        if (providerReply || !input.Accept)
        {
            split.Status = input.Accept ? Assigned : Skipped;
            string message = input.Accept
                ? $"{description} is assigned. Each neighbour will receive 50%."
                : $"{description} was declined. The delivery is skipped.";
            foreach (int recipient in new[] { period.UserId, split.FirstNeighbourId, split.SecondNeighbourId }.Where(id => id != input.UserId))
                Notify(recipient, input.Accept ? "Split Service Assigned" : "Split Service Skipped", message, id);
            if (split.InitiatorId == split.ProviderUserId && !providerReply)
                Notify(split.ProviderUserId, "Split Service Skipped", message, id);
        }
        else
        {
            if (firstNeighbour) split.FirstAccepted = true;
            else split.SecondAccepted = true;

            var neighbours = await Destinations(split).ToListAsync();
            var acceptingNeighbour = neighbours.Single(neighbour => neighbour.UserId == input.UserId);
            Notify(period.UserId, "Neighbour Accepted Split Service",
                $"{acceptingNeighbour.Name} accepted their 50% share of {delivery.ServiceName} on {period.StartDate:dd MMM yyyy}.", id);

            if (split.FirstAccepted && split.SecondAccepted)
            {
                split.Status = ProviderPending;
                Notify(split.ProviderUserId, "Approve Split Delivery",
                    $"Both neighbours accepted {description}. Deliver 50% to {neighbours[0].Name} and 50% to {neighbours[1].Name}.", id);
            }
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(new { split.Status });
    }

    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetForUser(int userId)
    {
        var rows = await (
            from split in context.SplitServices
            join period in context.OutOfStationPeriods on split.SplitServiceId equals period.OosId
            join subscription in context.Subscriptions on period.SubscriptionId equals (int?)subscription.SubscriptionId
            join provider in context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
            join service in context.Services on subscription.ServiceId equals service.ServiceId
            join resident in context.Users on period.UserId equals resident.UserId
            where period.UserId == userId || split.ProviderUserId == userId
                || split.FirstNeighbourId == userId || split.SecondNeighbourId == userId
            orderby period.StartDate, split.SplitServiceId
            select new { Split = split, Period = period, Subscription = subscription, provider.UserId, ServiceName = service.Service, ResidentName = resident.UserName }
        ).ToListAsync();

        var destinationIds = rows.SelectMany(row => new[] { row.Split.FirstNeighbourId, row.Split.SecondNeighbourId }).Distinct().ToArray();
        var destinations = await DestinationDetails(destinationIds).ToDictionaryAsync(row => row.UserId);
        var today = context.Clock.Today;

        return Ok(rows.Select(row =>
        {
            var split = row.Split;
            bool provider = split.ProviderUserId == userId;
            bool active = row.Period.Status != "CANCELLED" && row.UserId == split.ProviderUserId && row.Subscription.Status == "ACTIVE";
            string status = !active ? "CANCELLED"
                : row.Period.StartDate < today && (split.Status == NeighboursPending || split.Status == ProviderPending) ? Skipped
                : split.Status;
            bool canRespond = active && row.Period.StartDate >= today && (provider ? status == ProviderPending
                : status == NeighboursPending && ((split.FirstNeighbourId == userId && !split.FirstAccepted)
                    || (split.SecondNeighbourId == userId && !split.SecondAccepted)));
            var visibleIds = new[] { split.FirstNeighbourId, split.SecondNeighbourId }
                .Where(id => id == userId || row.Period.UserId == userId || (provider && (status == ProviderPending || status == Assigned)));
            return new
            {
                split.SplitServiceId, row.Subscription.SubscriptionId, row.ServiceName, row.ResidentName,
                ServiceDate = row.Period.StartDate.ToString("yyyy-MM-dd"),
                VisitTime = row.Subscription.VisitTime, VisitEndTime = row.Subscription.VisitEndTime,
                IsProvider = provider, IsResident = row.Period.UserId == userId, CanRespond = canRespond, Status = status,
                Neighbours = visibleIds.Where(destinations.ContainsKey).Select(id => destinations[id]),
            };
        }));
    }

    private IQueryable<Delivery> Deliveries(int userId, int? subscriptionId) =>
        from subscription in context.Subscriptions
        join provider in context.ServiceProviders on subscription.ProviderId equals provider.ProviderId
        join service in context.Services on subscription.ServiceId equals service.ServiceId
        join resident in context.Users on subscription.ResidentId equals resident.UserId
        where subscription.SubscriptionId == subscriptionId && subscription.Status == "ACTIVE"
            && (subscription.ResidentId == userId || provider.UserId == userId)
        select new Delivery(subscription, provider.UserId, resident.UserName, service.Service);

    private IQueryable<Neighbour> DestinationDetails(int[] ids) =>
        from user in context.Users
        from address in context.LatestAddresses.Where(address => address.UserId == user.UserId).DefaultIfEmpty()
        where ids.Contains(user.UserId) && user.Role == "RESIDENT"
        select new Neighbour(user.UserId, user.UserName,
            address == null ? null : (address.AddressLine != null && address.AddressLine != "" ? address.AddressLine : address.Area));

    private IQueryable<Neighbour> Destinations(SplitService split) =>
        DestinationDetails([split.FirstNeighbourId, split.SecondNeighbourId]);

    private IQueryable<Neighbour> ConnectedNeighbours(int residentId, int[]? neighbourIds = null)
    {
        var users = context.Users.AsQueryable();
        if (neighbourIds != null) users = users.Where(user => neighbourIds.Contains(user.UserId));
        return from user in users
        join address in context.LatestAddresses on user.UserId equals address.UserId
        where user.Role == "RESIDENT" && user.UserId != residentId
            && ((address.AddressLine != null && address.AddressLine != "") || (address.Area != null && address.Area != ""))
            && context.Alternates.Any(alternate => alternate.UserId == residentId && alternate.LinkedUserId == user.UserId
                && alternate.Status == "ACTIVE" && alternate.AlternateType == "NEIGHBOUR")
        orderby user.UserName
        select new Neighbour(user.UserId, user.UserName,
            address.AddressLine != null && address.AddressLine != "" ? address.AddressLine : address.Area);
    }

    private void Notify(int userId, string title, string message, int splitId) =>
        context.Notifications.Add(new Notification
        {
            UserId = userId, Title = title, Message = message.Length > 500 ? message[..497] + "..." : message,
            Type = "OUT_OF_STATION", SplitServiceId = splitId, CreatedAt = context.Clock.LocalTime.DateTime,
        });

    public sealed record CreateSplit(int UserId, int SubscriptionId, DateTime ServiceDate, int FirstNeighbourId, int SecondNeighbourId);
    public sealed record SplitResponse(int UserId, bool Accept);
    private sealed record Delivery(Subscription Subscription, int ProviderUserId, string ResidentName, string ServiceName);
    private sealed record Neighbour(int UserId, string Name, string? Address);
}
