using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

namespace ECommerce.API.Caching;

public sealed class CacheResponseFilter(IMemoryCache memoryCache, IDistributedCache distributedCache, int durationSeconds, ILogger<CacheResponseFilter> logger) : IAsyncActionFilter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.HttpContext.Request;
        var endpoint = context.HttpContext.GetEndpoint();
        if (!HttpMethods.IsGet(request.Method)
            || context.HttpContext.User.Identity?.IsAuthenticated == true
            || endpoint?.Metadata.GetMetadata<IAuthorizeData>() is not null
            || durationSeconds <= 0)
        {
            await next();
            return;
        }

        var key = CacheKeyBuilder.ForRequest(request);
        if (memoryCache.TryGetValue(key, out string? localCached) && localCached is not null)
        {
            context.Result = CachedResult(localCached);
            return;
        }

        string? cached;
        try
        {
            cached = await distributedCache.GetStringAsync(key, context.HttpContext.RequestAborted);
        }
        catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Response cache read failed for {Path}; executing the action without a cache hit.", request.Path);
            await next();
            return;
        }
        if (cached is not null)
        {
            memoryCache.Set(key, cached, TimeSpan.FromSeconds(durationSeconds));
            context.Result = CachedResult(cached);
            return;
        }

        var executed = await next();
        if (executed.Exception is not null || executed.Canceled || executed.Result is not ObjectResult { Value: not null } result)
            return;

        var statusCode = result.StatusCode ?? StatusCodes.Status200OK;
        if (statusCode is < 200 or >= 300)
            return;

        var json = JsonSerializer.Serialize(result.Value, result.Value.GetType(), JsonOptions);
        memoryCache.Set(key, json, TimeSpan.FromSeconds(durationSeconds));
        try
        {
            await distributedCache.SetStringAsync(key, json, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(durationSeconds)
            }, context.HttpContext.RequestAborted);
        }
        catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Response cache write failed for {Path}; returning the action response uncached.", request.Path);
        }
    }

    private static ContentResult CachedResult(string content) => new()
    {
        Content = content,
        ContentType = "application/json",
        StatusCode = StatusCodes.Status200OK
    };
}
