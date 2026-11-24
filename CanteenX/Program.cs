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

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();