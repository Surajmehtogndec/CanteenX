using CanteenX.Handlers;
using CanteenX.Service.CanteenOwner;
using CanteenX.Service.Home;
using CanteenX.Service.Interface;
using CanteenX.Service.Orders;
using CanteenX.Service.Payments;
using CanteenX.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddHttpClient("CanteenX.Api", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:BaseUrl"]!
    );
});

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            CookieAuthenticationDefaults.AuthenticationScheme;

        options.DefaultSignInScheme =
            CookieAuthenticationDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
          CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(
        CookieAuthenticationDefaults.AuthenticationScheme,
        options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.Cookie.Name = "CanteenX.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.Cookie.SameSite = SameSiteMode.Lax; // Google login redirect ke liye zaroori
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromHours(6); // API JWT expiry ke barabar rakhein
            options.SlidingExpiration = true;


        }
    )
    .AddCookie("GoogleExternal") 
    .AddOpenIdConnect(
        "Google",
        options =>
        {
            options.Authority = "https://accounts.google.com";

            options.ClientId =
                builder.Configuration[
                    "Authentication:Google:ClientId"
                ]!;

            options.ClientSecret =
                builder.Configuration[
                    "Authentication:Google:ClientSecret"
                ]!;

            options.SignInScheme = "GoogleExternal";
            options.CallbackPath = "/signin-google";
            options.ResponseType = "code";

            options.SaveTokens = true;

            options.Scope.Clear();
            options.Scope.Add("openid");
            options.Scope.Add("profile");
            options.Scope.Add("email");


            options.Events.OnRedirectToIdentityProvider = context =>
            {
                context.ProtocolMessage.Prompt = "select_account";
                return Task.CompletedTask;
            };
        }
    );

builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<IHomeService, HomeService>();
builder.Services.AddScoped<ICanteenOwnerService, CanteenOwnerService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<AuthInterceptor>();


// 1. Plain client (bina interceptor ke) — sirf refresh-token call ke liye
builder.Services.AddHttpClient("CanteenX.AuthApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]!);
});

// 2. Main API client — automatic JWT refresh active
builder.Services.AddHttpClient("CanteenX.Api", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiSettings:BaseUrl"]!);
})
.AddHttpMessageHandler<AuthInterceptor>();
builder.Services.AddMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(6);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<CanteenX.Middleware.PlatformStatusMiddleware>();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();