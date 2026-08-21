using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;

namespace taskmanager.Api.Startup
{
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    internal static class RateLimitingSetup
    {
        internal static IServiceCollection AddRateLimitingConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            var rateLimitConfig = configuration.GetSection("RateLimiting");

            int permitLimit = rateLimitConfig.GetValue("PermitLimit", 100);
            int windowInSeconds = rateLimitConfig.GetValue("WindowInSeconds", 60);

            int authPermitLimit = rateLimitConfig.GetValue("AuthPermitLimit", 10);
            int authWindowInSeconds = rateLimitConfig.GetValue("AuthWindowInSeconds", 60);

            int healthPermitLimit = rateLimitConfig.GetValue("HealthPermitLimit", 50);
            int healthWindowInSeconds = rateLimitConfig.GetValue("HealthWindowInSeconds", 60);

            services.AddRateLimiter(options =>
            {
                // Custom 429 OnRejected response handler
                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.ContentType = "application/json";

                    int retryAfterSeconds = windowInSeconds;
                    context.HttpContext.Response.Headers["Retry-After"] = retryAfterSeconds.ToString();

                    var clientIp = GetClientIpAddress(context.HttpContext);
                    var path = context.HttpContext.Request.Path;

                    Log.Warning("Rate limit exceeded for IP {ClientIp} on endpoint {Path}", clientIp, path);

                    var response = new
                    {
                        message = $"Too many requests. Please try again after {retryAfterSeconds} seconds.",
                        isError = true,
                        statusCode = StatusCodes.Status429TooManyRequests
                    };

                    await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken);
                };

                // 1. Global Rate Limiter Policy (Sliding Window partitioned per Client IP)
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    string partitionKey = GetClientIpAddress(httpContext);

                    return RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: partitionKey,
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = TimeSpan.FromSeconds(windowInSeconds),
                            SegmentsPerWindow = 4,
                            QueueLimit = 0
                        });
                });

                // 2. Strict Auth Rate Limiter Policy (Fixed Window for login, register, 2FA OTP per Client IP)
                options.AddPolicy("auth-policy", httpContext =>
                {
                    string partitionKey = GetClientIpAddress(httpContext);

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: partitionKey,
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = authPermitLimit,
                            Window = TimeSpan.FromSeconds(authWindowInSeconds),
                            QueueLimit = 0
                        });
                });

                // 3. Health Rate Limiter Policy (Fixed Window for health checks per Client IP)
                options.AddPolicy("health-policy", httpContext =>
                {
                    string partitionKey = GetClientIpAddress(httpContext);

                    return RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: partitionKey,
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = healthPermitLimit,
                            Window = TimeSpan.FromSeconds(healthWindowInSeconds),
                            QueueLimit = 0
                        });
                });
            });

            return services;
        }

        private static string GetClientIpAddress(HttpContext httpContext)
        {
            // 1. Connection.RemoteIpAddress (populated by UseForwardedHeaders when trusted)
            var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString();
            if (!string.IsNullOrWhiteSpace(remoteIp) && remoteIp != "::1" && remoteIp != "127.0.0.1")
            {
                return remoteIp;
            }

            // 2. Check X-Forwarded-For header (first entry in comma-separated chain)
            var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwardedFor))
            {
                var clientIp = forwardedFor.Split(',')[0].Trim();
                if (!string.IsNullOrWhiteSpace(clientIp))
                {
                    return clientIp;
                }
            }

            // 3. Check Cloudflare CF-Connecting-IP
            var cfIp = httpContext.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(cfIp))
            {
                return cfIp.Trim();
            }

            // 4. Check X-Real-IP (NGINX / Azure)
            var realIp = httpContext.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(realIp))
            {
                return realIp.Trim();
            }

            return remoteIp ?? "unknown_ip";
        }
    }
}
