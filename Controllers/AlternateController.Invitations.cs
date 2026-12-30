using fyp2.Models;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace fyp2.Controllers;

public partial class AlternateController
{
    // User ki bheji aur mili hui alternate invitations parhta hai.
    // Endpoint: Backend helper.
    private async Task<IEnumerable<dynamic>> GetInvitationsAlternate(int userId)
    {
        var invitations =
            from invitation in _context.AlternateInvitations
            join requester in _context.Users on invitation.RequesterId equals requester.UserId
            join invitee in _context.Users on invitation.InviteeId equals invitee.UserId
            where invitation.RequesterId == userId || invitation.InviteeId == userId
            orderby invitation.CreatedAt descending, invitation.InvitationId descending
            select new
            {
                invitation.InvitationId,
                invitation.RequesterId,
                invitation.InviteeId,
                invitation.Status,
                invitation.CreatedAt,
                RequesterName = requester.UserName,
                InviteeName = invitee.UserName,
                RequesterLocation = _context.Addresses
                    .Where(a => a.UserId == invitation.RequesterId)
                    .OrderByDescending(a => a.AddressId)
                    .Select(a => a.AddressLine ?? a.Area)
                    .FirstOrDefault() ?? "",
                RequesterLatitude = _context.Addresses
                    .Where(a => a.UserId == invitation.RequesterId)
                    .OrderByDescending(a => a.AddressId)
                    .Select(a => (decimal?)a.Latitude)
                    .FirstOrDefault(),
                RequesterLongitude = _context.Addresses
                    .Where(a => a.UserId == invitation.RequesterId)
                    .OrderByDescending(a => a.AddressId)
                    .Select(a => (decimal?)a.Longitude)
                    .FirstOrDefault()
            };

        return await invitations.ToListAsync();
    }

    // Pending invitation check karke invitation aur notification save karta hai.
    // Endpoint: Backend helper.
    private async Task SendInvitationAlternate(int requesterId, int inviteeId, int radiusMeters)
    {
        string? role = await _context.Users.Where(u => u.UserId == requesterId)
            .Select(u => u.Role).FirstOrDefaultAsync();
        if (role is null)
        {
            throw new InvalidOperationException("Requester was not found.");
        }

        var candidates = await GetNearbyCandidatesAlternate(requesterId, role, radiusMeters);
        if (!candidates.Cast<dynamic>().Any(candidate => (int)candidate.UserId == inviteeId))
        {
            throw new InvalidOperationException("Choose an available nearby account.");
        }

        var invitations = _context.AlternateInvitations.Where(i => i.RequesterId == requesterId && i.InviteeId == inviteeId);
        var retryable = invitations.Where(i => i.Status == "REJECTED" || i.Status == "CANCELLED");
        // Purani invitation ko dobara pending karta hai.
        // Endpoint: Backend helper.
        Task<int> ReopenInvitation()
        {
            return retryable.ExecuteUpdateAsync(u => u
                .SetProperty(i => i.CreatedAt, _context.Clock.Now)
                .SetProperty(i => i.RespondedAt, (DateTime?)null)
                .SetProperty(i => i.Status, "PENDING"));
        }

        if (await ReopenInvitation() > 0 || await invitations.AnyAsync())
        {
            return;
        }

        var invitation = new AlternateInvitation { RequesterId = requesterId, InviteeId = inviteeId };
        _context.AlternateInvitations.Add(invitation);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException
            { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
        {
            _context.Entry(invitation).State = EntityState.Detached;
            await ReopenInvitation();
        }
    }

    // Invitation ka response save karta hai aur acceptance par alternate link banata hai.
    // Endpoint: Backend helper.
    private async Task<bool> RespondToInvitationAlternate(int id, int userId, string status)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var invitations = _context.AlternateInvitations.Where(i => i.InvitationId == id && i.Status == "PENDING"
            && (status == "CANCELLED" ? i.RequesterId : i.InviteeId) == userId);
        // The condition and update run together so only one response can win.
        int updated = await invitations.ExecuteUpdateAsync(u => u
            .SetProperty(i => i.Status, status)
            .SetProperty(i => i.RespondedAt, _context.Clock.Now));
        if (updated == 0)
        {
            return false;
        }

        if (status == "ACCEPTED")
        {
            var invitation = await _context.AlternateInvitations.SingleAsync(i => i.InvitationId == id);
            foreach (int ownerId in new[] { invitation.RequesterId, invitation.InviteeId }.OrderBy(x => x))
            {
                await _context.Users.Where(u => u.UserId == ownerId)
                    .ExecuteUpdateAsync(u => u.SetProperty(p => p.UserName, p => p.UserName));
            }
            await SaveLinkedAlternate(invitation.RequesterId, invitation.InviteeId);
            await SaveLinkedAlternate(invitation.InviteeId, invitation.RequesterId);
            await _context.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return true;
    }

    // Do users ke darmiyan alternate link save karta hai.
    // Endpoint: Backend helper.
    private async Task SaveLinkedAlternate(int ownerId, int linkedId)
    {
        var linked = await _context.Users.FirstOrDefaultAsync(u => u.UserId == linkedId);
        var owner = await _context.Users.FirstOrDefaultAsync(u => u.UserId == ownerId);
        if (owner == null || linked == null)
        {
            return;
        }

        int updated = await _context.Alternates.Where(a => a.UserId == ownerId
            && (a.LinkedUserId == linkedId || (a.LinkedUserId == null && a.Name == linked.UserName)))
            .ExecuteUpdateAsync(u => u
                .SetProperty(a => a.Status, "ACTIVE").SetProperty(a => a.LinkedUserId, linkedId));
        if (updated > 0)
        {
            return;
        }

        string? address = await _context.Addresses.Where(a => a.UserId == linkedId)
            .OrderByDescending(a => a.AddressId)
            .Select(a => a.AddressLine ?? a.Area).FirstOrDefaultAsync();
        _context.Alternates.Add(new Alternate
        {
            UserId = ownerId, UserRole = owner.Role, Name = linked.UserName, Phone = linked.ContactNo ?? "",
            Address = address, AlternateType = owner.Role == "PROVIDER" ? "COLLEAGUE" : "NEIGHBOUR",
            Status = "ACTIVE", LinkedUserId = linkedId
        });
    }
}
