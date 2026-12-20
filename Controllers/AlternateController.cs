// Neighbours aur coworkers ke links, search aur invitations ke API routes.

// 🎓 BEGINNER GUIDE — CONTROLLER: AlternateController.cs
// 📖 Role in Architecture: Receives HTTP requests from the iOS app (APIService) and delegates database work to its Repository.
// 📱 Every function below has a 'USED IN SCREEN:' comment showing which iOS screen calls it.

using Microsoft.EntityFrameworkCore;
using fyp2.Models;
using fyp2.Data;
using Microsoft.AspNetCore.Mvc;

namespace fyp2.Controllers
{
    // 👥 ALTERNATE CONTROLLER (/api/alternates)
    // Endpoints for neighbours (residents) and backup colleagues (providers)
    [ApiController]
    [Route("api/[controller]")]
    public partial class AlternateController : ControllerBase
    {

        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER
        private readonly AppDbContext _context;

        public AlternateController(AppDbContext context)
        {
            _context = context;
        }
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER

        // 📌 WHAT THIS ENDPOINT DOES: Returns list of alternates (neighbours or backup providers).
        // 🔗 ROUTE: GET /api/alternates/user/1
        // 📥 INPUTS: userId.
        // 📤 RETURNS: Array of alternates added by this user.
        // 📱 USED IN SCREEN: Resident Profile -> Neighbors (ResidentProfileView), Visitor Profile -> Co-workers (VisitorProfileView), Out of Station Modal
        // SEARCH ID: ALTERNATE_LIST
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var list = await GetByUserAlternate(userId);
            return Ok(list);
        }
        // SEARCH ID: ALTERNATE_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Adds a new alternate.
        // 🔗 ROUTE: POST /api/alternates
        // 📥 INPUTS: userId, userRole, name, phone, address, locationNote, alternateType.
        // 💾 SAVES: Writes a new row to Alternate table.
        // 📤 RETURNS: The newly created alternateId.
        // 📱 USED IN SCREEN: Add Neighbor (ResidentProfileView) & Add Co-worker (VisitorProfileView)
        // SEARCH ID: ALTERNATE_LIST
        [HttpPost]
        public async Task<IActionResult> Create(
            int userId,
            string userRole,
            string name,
            string phone,
            string? address = null,
            string? locationNote = null,
            string alternateType = "NEIGHBOUR")
        {
            int altId = await InsertAlternate(userId, userRole, name, phone, address, locationNote, alternateType);
            return Ok(new { message = "Alternate added successfully!", alternateId = altId });
        }
        // SEARCH ID: ALTERNATE_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Removes an alternate.
        // 🔗 ROUTE: DELETE /api/alternates/1?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Deletes row from Alternate table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Resident Profile -> Neighbors & Visitor Profile -> Co-workers (Delete Button)
        // SEARCH ID: ALTERNATE_LIST
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id, int userId)
        {
            await _context.Alternates
                .Where(alternate => alternate.AlternateId == id && alternate.UserId == userId)
                .ExecuteDeleteAsync();
            return Ok(new { message = "Alternate removed successfully!" });
        }
        // SEARCH ID: ALTERNATE_LIST

        // 📌 WHAT THIS ENDPOINT DOES: Updates status of an alternate (e.g., Accepting request).
        // 🔗 ROUTE: PUT /api/alternates/1/status?status=ACTIVE
        // 📥 INPUTS: id, status.
        // 💾 SAVES: Updates status in Alternate table.
        // 📤 RETURNS: Success message.
        // 📱 USED IN SCREEN: Notifications -> Alternate Connection Request (ResidentNotificationsView, VisitorNotificationsView)
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_UPDATE_STATUS
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, string status = "ACTIVE")
        {
            await _context.Alternates
                .Where(alternate => alternate.AlternateId == id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(alternate => alternate.Status, status));
            return Ok(new { message = "Alternate status updated", status });
        }
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_UPDATE_STATUS

        // 📌 ENDPOINT: Accept alternate / neighbour request mutually
        // 🔗 ROUTE: POST /api/alternates/accept-request?userId=1&requesterName=anum&notificationId=12
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_ACCEPT_REQUEST
        [HttpPost("accept-request")]
        public async Task<IActionResult> AcceptRequest(
            [FromQuery] int userId,
            [FromQuery] string requesterName,
            [FromQuery] int notificationId = 0)
        {
            var (success, message, neighbour) = await AcceptNeighbourRequest(userId, requesterName, notificationId);
            if (!success)
            {
                return BadRequest(new { message });
            }
            return Ok(new { message, neighbour });
        }
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_ACCEPT_REQUEST

        // 📱 USED IN SCREEN: Resident Notifications (ResidentNotificationsView) & Visitor Notifications (VisitorNotificationsView)
        // 📌 ENDPOINT: Reject alternate / neighbour request
        // 🔗 ROUTE: POST /api/alternates/reject-request?userId=1&requesterName=anum&notificationId=12
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_REJECT_REQUEST
        [HttpPost("reject-request")]
        public async Task<IActionResult> RejectRequest(
            [FromQuery] int userId,
            [FromQuery] string requesterName,
            [FromQuery] int notificationId = 0)
        {
            await RejectNeighbourRequest(userId, requesterName, notificationId);
            return Ok(new { message = "Request rejected" });
        }
        // SEARCH ID: BACKEND_ALTERNATE_CONTROLLER_ALTERNATE_CONTROLLER_REJECT_REQUEST

        // 📱 USED IN SCREEN: Resident Profile -> Add Neighbor (ResidentProfileView) & Visitor Profile -> Find Nearby Service Providers (VisitorProfileView)
        // 📌 WHAT THIS ENDPOINT DOES: Searches registered nearby residents or same-service co-workers within radiusMeters, sorted nearest first.
        // 🔗 ROUTE: GET /api/alternates/nearby?userId=1&role=PROVIDER&radiusMeters=5000
        // SEARCH ID: ALTERNATE_SEARCH
        [HttpGet("nearby")]
        public async Task<IActionResult> GetNearbyCandidates([FromQuery] int userId, [FromQuery] string role = "RESIDENT", [FromQuery] int radiusMeters = 5000)
        {
            var candidates = await GetNearbyCandidatesAlternate(userId, role, Math.Max(50, radiusMeters));
            return Ok(candidates);
        }
        // SEARCH ID: ALTERNATE_SEARCH

        // SEARCH ID: ALTERNATE_INVITE
        [HttpGet("invitations/user/{userId:int}")]
        public async Task<IActionResult> GetInvitations(int userId) => Ok(await GetInvitationsAlternate(userId));
        // SEARCH ID: ALTERNATE_INVITE

        // SEARCH ID: ALTERNATE_INVITE
        [HttpPost("invitations")]
        // Requester aur invitee ki IDs se nearby account ko invitation bhejta hai.
        public async Task<IActionResult> SendInvitation(InvitationRequest request)
        {
            if (request.RequesterId <= 0 || request.InviteeId <= 0 || request.RequesterId == request.InviteeId)
                return BadRequest(new { message = "Choose another account to invite." });

            try
            {
                int radius = (int)Math.Clamp(request.RadiusKm * 1000, 50, 100000);
                await SendInvitationAlternate(request.RequesterId, request.InviteeId, radius);
                return Ok(new { message = "Invitation sent." });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
        // SEARCH ID: ALTERNATE_INVITE

        // SEARCH ID: ALTERNATE_INVITE_REPLY
        [HttpPut("invitations/{id:int}")]
        public async Task<IActionResult> RespondToInvitation(int id, InvitationResponse response)
        {
            if (response.Status is not ("ACCEPTED" or "REJECTED" or "CANCELLED"))
                return BadRequest(new { message = "Invalid invitation status." });

            if (!await RespondToInvitationAlternate(id, response.UserId, response.Status))
                return NotFound(new { message = "The pending invitation was not found." });

            return Ok(new { message = "Invitation updated." });
        }
        // SEARCH ID: ALTERNATE_INVITE_REPLY

        // 📌 WHAT THIS FUNCTION DOES: Adds a new alternate (neighbour or colleague).
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The resident or provider adding the alternate.
        //    - userRole: 'RESIDENT' or 'PROVIDER'.
        //    - name: Name of the alternate (e.g. "Ahmad Raza").
        //    - phone: Contact number (e.g. "0300-1234567").
        //    - address: Delivery address.
        //    - locationNote: e.g. "Next door (right)".
        //    - alternateType: 'NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP'.
        // 💾 WHAT IT SAVES: Inserts a new row into the Alternate table.
        // 📤 WHAT IT RETURNS: The newly generated alternate_id.
        // 📱 USED IN SCREEN: Add Neighbor (ResidentProfileView) & Add Co-worker (VisitorProfileView)
        private async Task<int> InsertAlternate(int userId, string userRole, string name, string phone, string? address, string? locationNote, string alternateType)
        {

            var existingId = await _context.Alternates
                .Where(row => row.UserId == userId && row.Name.ToLower() == name.ToLower())
                .Select(row => (int?)row.AlternateId)
                .FirstOrDefaultAsync();
            if (existingId.HasValue && existingId.Value > 0)
            {

                await _context.Alternates
                    .Where(row => row.AlternateId == existingId.Value)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.Phone, phone)
                        .SetProperty(row => row.Address, address)
                        .SetProperty(row => row.LocationNote, locationNote)
                        .SetProperty(row => row.AlternateType, alternateType)
                        .SetProperty(row => row.Status, "ACTIVE"));
                return existingId.Value;
            }

            var alternate = new Alternate
            {
                UserId = userId, UserRole = userRole, Name = name, Phone = phone,
                Address = address, LocationNote = locationNote, AlternateType = alternateType
            };
            _context.Alternates.Add(alternate);
            await _context.SaveChangesAsync();
            return alternate.AlternateId;
        }

        // 📌 WHAT THIS FUNCTION DOES: Gets all alternates added by a user.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The ID of the resident or provider.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of neighbours or backup colleagues for this user.
        // 📱 USED IN SCREEN: Resident Profile -> Neighbors, Visitor Profile -> Co-workers, Out of Station Modal
        private async Task<IEnumerable<dynamic>> GetByUserAlternate(int userId)
        {

            var rows = await _context.Alternates.Where(a => a.UserId == userId)
                .OrderByDescending(a => a.AlternateId)
                .Select(a => new
                {
                    a.AlternateId, a.UserId, a.UserRole, a.Name, a.Phone, a.Address,
                    a.LocationNote, a.AlternateType, a.Status, a.CreatedAt,
                    LinkedUserId = a.LinkedUserId ?? _context.Users
                        .Where(u => u.UserId != a.UserId && u.Role == a.UserRole
                            && (u.UserName == a.Name || (a.Phone != "" && u.ContactNo == a.Phone)))
                        .OrderByDescending(u => u.UserName == a.Name)
                        .ThenBy(u => u.UserId)
                        .Select(u => (int?)u.UserId).FirstOrDefault()
                }).ToListAsync();
            var result = new List<dynamic>();

            foreach (var row in rows)
            {
                string role = ((string)(row.UserRole ?? "RESIDENT")).ToUpperInvariant();
                string? serviceName = null;

                if (role == "PROVIDER")
                {
                    string altName = ((string)(row.Name ?? "")).Trim();
                    string altPhone = ((string)(row.Phone ?? "")).Trim();
                    serviceName = await (from u in _context.Users
                    join sp in _context.ServiceProviders on u.UserId equals sp.UserId
                    join srv in _context.Services on sp.ServiceId equals srv.ServiceId
                    where u.Role.ToUpper() == "PROVIDER" && ((u.UserName.ToLower().Trim() == altName.ToLower().Trim() && altName != "") || (u.ContactNo!.Trim() == altPhone.Trim() && altPhone != ""))
                    select (string?)srv.Service)
                        .FirstOrDefaultAsync();
                }

                result.Add(new
                {
                    AlternateId = (int)row.AlternateId,
                    UserId = (int)row.UserId,
                    UserRole = (string)(row.UserRole ?? "RESIDENT"),
                    Name = (string)(row.Name ?? ""),
                    Phone = (string)(row.Phone ?? ""),
                    Address = (string?)row.Address,
                    LocationNote = (string?)row.LocationNote,
                    AlternateType = (string)(row.AlternateType ?? "NEIGHBOUR"),
                    Status = (string)(row.Status ?? "ACTIVE"),
                    ServiceName = serviceName,
                    LinkedUserId = (int?)row.LinkedUserId,
                    CreatedAt = row.CreatedAt
                });
            }

            return result;
        }

        // 📌 FUNCTION: Accept neighbour/alternate request mutually
        // 📥 INPUTS: userId (accepter), requesterName, notificationId
        // 💾 DATABASE:
        //    1. Inserts requester into accepter's Alternate table
        //    2. Inserts accepter into requester's Alternate table
        //    3. Deletes notification for accepter
        //    4. Sends informational confirmation to requester (NO 'Request' in title)
        // 📤 OUTPUT: (bool success, string message, dynamic neighbour)
        // 📱 USED IN SCREEN: Notifications -> Accept Neighbor / Co-worker Request (Mutual Connection)
        private async Task<(bool success, string message, dynamic? neighbour)> AcceptNeighbourRequest(int userId, string requesterName, int notificationId = 0)
        {

            // 1. Resolve accepter user
            var accepter = (dynamic?)await (from u in _context.Users
            from a in _context.Addresses.Where(a => u.UserId == a.UserId).DefaultIfEmpty()
            where u.UserId == userId
            orderby a.AddressId descending
            select new
                {
                    user_id = u.UserId,
                    user_name = u.UserName,
                    contact_no = u.ContactNo,
                    role = u.Role,
                    area = a.Area,
                    address_line = a.AddressLine
                })
                .FirstOrDefaultAsync();

            if (accepter == null)
            {
                return (false, "Accepter user not found", null);
            }

            // 2. Resolve requester user
            var requester = (dynamic?)await (from u in _context.Users
            from a in _context.Addresses.Where(a => u.UserId == a.UserId).DefaultIfEmpty()
            where u.UserName.Trim().ToLower() == requesterName.Trim().ToLower()
            orderby a.AddressId descending
            select new
                {
                    user_id = u.UserId,
                    user_name = u.UserName,
                    contact_no = u.ContactNo,
                    role = u.Role,
                    area = a.Area,
                    address_line = a.AddressLine
                })
                .FirstOrDefaultAsync();

            if (requester == null)
            {
                return (false, "Requester user not found", null);
            }

            int reqUserId = (int)requester.user_id;
            string accName = (string)(accepter.user_name ?? "Resident");
            string accPhone = (string)(accepter.contact_no ?? "0300-0000000");
            string accAddress = (string)(accepter.area ?? accepter.address_line ?? "Same Sector");
            string accRole = (string)(accepter.role ?? "RESIDENT");

            string reqName = (string)(requester.user_name ?? requesterName);
            string reqPhone = (string)(requester.contact_no ?? "0300-0000000");
            string reqAddress = (string)(requester.area ?? requester.address_line ?? "Same Sector");
            string reqRole = (string)(requester.role ?? "RESIDENT");

            // 3. Add requester as alternate for accepter (user_id = userId)
            var existingForAccepter = await _context.Alternates
                .Where(row => row.UserId == userId && row.Name.Trim().ToLower() == reqName.Trim().ToLower())
                .Select(row => (int?)row.AlternateId)
                .FirstOrDefaultAsync();

            int accepterAltId;
            if (existingForAccepter.HasValue)
            {
                accepterAltId = existingForAccepter.Value;
                await _context.Alternates
                    .Where(row => row.AlternateId == accepterAltId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.Status, "ACTIVE")
                        .SetProperty(row => row.Phone, reqPhone)
                        .SetProperty(row => row.Address, reqAddress));
            }
            else
            {
                var alternate = new Alternate
                {
                    UserId = userId, UserRole = accRole, Name = reqName, Phone = reqPhone,
                    Address = reqAddress, LocationNote = "Neighbour", AlternateType = "NEIGHBOUR"
                };
                _context.Alternates.Add(alternate);
                await _context.SaveChangesAsync();
                accepterAltId = alternate.AlternateId;
            }

            // 4. Add accepter as alternate for requester (user_id = reqUserId)
            var existingForRequester = await _context.Alternates
                .Where(row => row.UserId == reqUserId && row.Name.Trim().ToLower() == accName.Trim().ToLower())
                .Select(row => (int?)row.AlternateId)
                .FirstOrDefaultAsync();

            if (existingForRequester.HasValue)
            {
                await _context.Alternates
                    .Where(row => row.AlternateId == existingForRequester.Value)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(row => row.Status, "ACTIVE")
                        .SetProperty(row => row.Phone, accPhone)
                        .SetProperty(row => row.Address, accAddress));
            }
            else
            {
                {
                    var model = new Alternate
                    {
                        UserId = reqUserId,
                        UserRole = reqRole,
                        Name = accName,
                        Phone = accPhone,
                        Address = accAddress,
                        LocationNote = "Neighbour",
                        AlternateType = "NEIGHBOUR",
                        Status = "ACTIVE"
                    };
                    _context.Alternates.Add(model);
                    await _context.SaveChangesAsync();
                }
            }

            // 5. Clean up the notification for accepter
            if (notificationId > 0)
            {
                await _context.Notifications
                    .Where(row => row.NotificationId == notificationId && row.UserId == userId)
                    .ExecuteDeleteAsync();
            }
            await _context.Notifications
                .Where(row => row.UserId == userId && row.Type == "ALTERNATE" && (EF.Functions.Like(row.Title, "%Request%") || EF.Functions.Like(row.Message, ("%" + reqName + "%"))))
                .ExecuteDeleteAsync();

            // 6. Send a CONFIRMATION notification to the requester (Title WITHOUT 'Request'!)
            {
                var model = new Notification
                {
                    UserId = reqUserId,
                    Title = "Alternate Connected! 🤝",
                    Message = (accName + " accepted your alternate request. You are now trusted neighbours!"),
                    Type = "ALTERNATE",
                    IsRead = false
                };
                _context.Notifications.Add(model);
                await _context.SaveChangesAsync();
            }

            return (true, "Alternate accepted and mutual connection established.", new
            {
                alternateId = accepterAltId,
                name = reqName,
                phone = reqPhone,
                address = reqAddress
            });
        }

        // 📱 USED IN SCREEN: Notifications -> Reject Neighbor / Co-worker Request
        private async Task<bool> RejectNeighbourRequest(int userId, string requesterName, int notificationId = 0)
        {

            var requester = (dynamic?)await _context.Users
                .Where(row => row.UserName.Trim().ToLower() == requesterName.Trim().ToLower())
                .Select(row => new { user_id = row.UserId })
                .FirstOrDefaultAsync();

            var accepter = (dynamic?)await _context.Users
                .Where(row => row.UserId == userId)
                .Select(row => new { user_name = row.UserName })
                .FirstOrDefaultAsync();

            string myName = accepter != null ? (string)(accepter.user_name ?? "Resident") : "Resident";

            if (notificationId > 0)
            {
                await _context.Notifications
                    .Where(row => row.NotificationId == notificationId && row.UserId == userId)
                    .ExecuteDeleteAsync();
            }
            await _context.Notifications
                .Where(row => row.UserId == userId && row.Type == "ALTERNATE" && (EF.Functions.Like(row.Title, "%Request%") || EF.Functions.Like(row.Message, ("%" + requesterName + "%"))))
                .ExecuteDeleteAsync();

            if (requester != null)
            {
                int reqUserId = (int)requester.user_id;
                {
                    var model = new Notification
                    {
                        UserId = reqUserId,
                        Title = "Alternate Request Declined ⚠️",
                        Message = (myName + " declined your alternate request."),
                        Type = "ALTERNATE",
                        IsRead = false
                    };
                    _context.Notifications.Add(model);
                    await _context.SaveChangesAsync();
                }
            }

            return true;
        }

        // 📱 USED IN SCREEN: Resident Profile -> Add Neighbor (ResidentProfileView) & Visitor Profile -> Find Nearby Service Providers (VisitorProfileView)
        // 📌 WHAT THIS FUNCTION DOES: Searches registered nearby residents or same-service providers
        //    within a custom radius in meters using Haversine distance, sorted nearest first.
        private async Task<IEnumerable<object>> GetNearbyCandidatesAlternate(int userId, string role, int radiusMeters = 5000)
        {
            string roleUpper = (role ?? "RESIDENT").ToUpperInvariant();
            bool isProvider = roleUpper == "PROVIDER" || roleUpper == "VISITOR";

            var meAddr = (dynamic?)await _context.Addresses
                .Where(row => row.UserId == userId)
                .OrderByDescending(row => row.AddressId)
                .Select(row => new { latitude = row.Latitude, longitude = row.Longitude })
                .FirstOrDefaultAsync();
            double myLat = meAddr?.latitude != null ? Convert.ToDouble(meAddr.latitude) : 33.65411671;
            double myLng = meAddr?.longitude != null ? Convert.ToDouble(meAddr.longitude) : 73.08904356;

            int myServiceId = 0;
            if (isProvider)
            {
                myServiceId = await _context.ServiceProviders
                    .Where(row => row.UserId == userId)
                    .Select(row => row.ServiceId)
                    .FirstOrDefaultAsync();
            }

            var existingNames = new HashSet<string>(
                (await _context.Alternates
                    .Where(row => row.UserId == userId)
                    .Select(row => row.Name.Trim().ToLower())
                    .ToListAsync())
                .Where(n => !string.IsNullOrWhiteSpace(n))
            );

            var latestAddressIds = _context.Addresses.GroupBy(a => a.UserId)
                .Select(g => new { UserId = g.Key, AddressId = g.Max(a => a.AddressId) });
            var usersWithAddress =
                from user in _context.Users
                where user.UserId != userId
                join latest in latestAddressIds on user.UserId equals latest.UserId into addressesByUser
                from latest in addressesByUser.DefaultIfEmpty()
                join address in _context.Addresses on latest.AddressId equals address.AddressId into addresses
                from address in addresses.DefaultIfEmpty()
                select new { User = user, Address = address };

            var candidates = isProvider
                ? from row in usersWithAddress
                  join provider in _context.ServiceProviders on row.User.UserId equals provider.UserId
                  from service in _context.Services.Where(s => s.ServiceId == provider.ServiceId).DefaultIfEmpty()
                  where myServiceId == 0 || provider.ServiceId == myServiceId
                  select new { row.User, row.Address, ServiceName = (string?)service.Service }
                : from row in usersWithAddress
                  where row.User.Role.ToUpper() == "RESIDENT"
                  select new { row.User, row.Address, ServiceName = (string?)null };

            var rows = await candidates.Select(row => new
            {
                user_id = row.User.UserId, user_name = row.User.UserName, contact_no = row.User.ContactNo,
                role = row.User.Role, area = row.Address.Area, city = row.Address.City,
                latitude = (decimal?)row.Address.Latitude, longitude = (decimal?)row.Address.Longitude,
                service_name = row.ServiceName
            }).ToListAsync();

            var list = new List<(double dist, object dto)>();
            foreach (var r in rows)
            {
                string name = (string)(r.user_name ?? "");
                if (string.IsNullOrWhiteSpace(name) || existingNames.Contains(name.Trim().ToLowerInvariant())) continue;

                double lat = r.latitude != null ? Convert.ToDouble(r.latitude) : myLat;
                double lng = r.longitude != null ? Convert.ToDouble(r.longitude) : myLng;
                double dist = CalculateDistanceMeters(myLat, myLng, lat, lng);
                if (dist > radiusMeters) continue;

                list.Add((dist, new
                {
                    UserId = (int)r.user_id,
                    UserName = name,
                    ContactNo = (string)(r.contact_no ?? ""),
                    Role = (string)(r.role ?? ""),
                    ServiceName = (string?)(r.service_name),
                    Area = (string)(r.area ?? r.city ?? "Nearby"),
                    Latitude = lat,
                    Longitude = lng,
                    DistanceMeters = (int)Math.Round(dist)
                }));
            }

            return list.OrderBy(x => x.dist).Select(x => x.dto).ToList();
        }

        private static double CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLon = (lon2 - lon1) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                     + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                     * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }
    }
}
