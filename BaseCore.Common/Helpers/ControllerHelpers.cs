using System.Security.Claims;

namespace BaseCore.Common.Helpers
{
    public static class PagingHelper
    {
        public static (int Page, int Limit) Normalize(int page, int limit, int defaultLimit = 10, int maxLimit = 100)
        {
            page = Math.Max(1, page);
            limit = limit <= 0 ? defaultLimit : limit;
            limit = Math.Min(limit, maxLimit);

            return (page, limit);
        }
    }

    public static class UserClaimsHelper
    {
        public static int? GetUserId(ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var userId) ? userId : null;
        }
    }
}
