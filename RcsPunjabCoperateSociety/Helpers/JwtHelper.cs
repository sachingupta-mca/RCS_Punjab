using System.Security.Claims;

namespace RcsPunjabCoperateSociety.Helpers
{
    public static class JwtHelper
    {
        public static Guid GetUserId(ClaimsPrincipal user)
        {
            var id = user.FindFirst("sub")?.Value
                     ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return Guid.Parse(id);
        }
    }
}
