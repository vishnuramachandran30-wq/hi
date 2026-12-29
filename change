
using App.Services;
using AppSuiteMVC.Common;
using AppSuiteMVC.Repository;
using DotNetEnv;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using NPOI.HPSF;
using AppSuiteMVC.Services;


var builder = WebApplication.CreateBuilder(args);
var mvcBuilder = builder.Services.AddRazorPages();


// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddTransient<DecryptionRepo>();
builder.Services.AddTransient<GetDataRepo>();
builder.Services.AddTransient<PostDataRepo>();
builder.Services.AddHttpClient<ApiService>();
builder.Services.AddTransient<CommonFunctions>();

builder.Services.AddTransient<Util>();
builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddScoped<DataEncryption>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<SecureChannelService>();
builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
});
Env.Load();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("ApiPolicy", context =>
    {
        // Employee account from existing HRMS session
        string userId =
            context.Session.GetString("ecode");

        // Client IP address
        string ipAddress =
            context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        // Apply both limits independently
        return RateLimitPartition.GetFixedWindowLimiter(
            !string.IsNullOrWhiteSpace(userId)
                ? $"USER:{userId}"
                : $"IP:{ipAddress}",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, token) =>
    {
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILogger<Program>>();

        string ipAddress =
            context.HttpContext.Connection.RemoteIpAddress?
                .ToString() ?? "unknown";

        logger.LogWarning(
            "Rate limit exceeded. IP: {IP}, Path: {Path}",
            ipAddress,
            context.HttpContext.Request.Path);

        context.HttpContext.Response.StatusCode = 429;
        context.HttpContext.Response.ContentType =
            "application/json";

        context.HttpContext.Response.Headers["Retry-After"] = "60";

        await context.HttpContext.Response.WriteAsync(
            "{\"message\":\"Too many requests. Please try again later.\"}",
            token);
    };
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;

    options.Cookie.Name = "AppSuiteAuth";
});

builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.Secure = CookieSecurePolicy.Always;
    options.HttpOnly = Microsoft.AspNetCore.CookiePolicy.HttpOnlyPolicy.Always;
    options.MinimumSameSitePolicy = SameSiteMode.Strict;
});
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;

    options.IdleTimeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});


var app = builder.Build();



//app.Use(async (context, next) =>
//{
//    context.Response.Headers.Remove("Server");
//    context.Response.Headers.Remove("X-Powered-By");
//    context.Response.Headers["X-Frame-Options"] = "DENY";
//    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
//    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
//    context.Response.Headers["Permissions-Policy"] =
//        "camera=(), microphone=(), geolocation=()";



//    await next();
//});

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";


    context.Response.Headers["Content-Security-Policy"] =
     "default-src * 'self' data: blob: 'unsafe-inline' 'unsafe-eval'; " +
     "script-src * 'self' 'unsafe-inline' 'unsafe-eval'; " +
     "style-src * 'self' 'unsafe-inline'; " +
     "img-src * data: blob:; " +
     "font-src * data:; " +
     "connect-src *; " +
     "frame-ancestors 'none'; " +
     "object-src 'none';";

    context.Response.Headers["Cross-Origin-Embedder-Policy"] = "unsafe-none";
    context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
    context.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";

    await next();
});
app.Use(async (context, next) =>
{
    context.Response.Headers.Remove("Server");
    context.Response.Headers.Remove("X-Powered-By");
    await next();
});


var awsAccessKey = Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID");
var awsSecretKey = Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY");
var awsRegion = Environment.GetEnvironmentVariable("AWS_REGION");
var bucketNamr = Environment.GetEnvironmentVariable("AWS_BUCKET_NAME");

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseCookiePolicy();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=LoginPage}/{id?}");


app.Run();
