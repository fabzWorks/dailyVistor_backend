using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace fyp2.Data
{
    public class BillingSessions(IDataProtectionProvider provider)
    {
        private readonly ITimeLimitedDataProtector protector = provider
            .CreateProtector("SmartVisitor.BillingSession.v1").ToTimeLimitedDataProtector();

        public string Issue(int userId) =>
            protector.Protect(userId.ToString(CultureInfo.InvariantCulture), TimeSpan.FromDays(7));

        public int? Read(HttpRequest request)
        {
            var header = request.Headers.Authorization.ToString();
            if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;

            try
            {
                return int.TryParse(protector.Unprotect(header[7..]), out int userId) ? userId : null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }
    }
}
