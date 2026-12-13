using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Caching;

[AttributeUsage(AttributeTargets.Method)]
public sealed class CacheResponseAttribute : TypeFilterAttribute
{
    public CacheResponseAttribute(int durationSeconds = 60) : base(typeof(CacheResponseFilter))
    {
        Arguments = [durationSeconds];
    }
}
