using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PerfumeShop.Data;
using PerfumeShop.Models;
using PerfumeShop.Services;

// The shop works in US dollars: "C" formats as $1,234.50 and decimals use a dot, whatever the PC's language is
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = new("en-US");
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = new("en-US");

var builder = WebApplication.CreateBuilder(args);
// User Secrets normally load only in Development; load them in every run so the Gemini key is found however the app is started
builder.Configuration.AddUserSecrets<Program>(optional: true);

// Add services to the container.
builder.Services.AddControllersWithViews();

// EF Core: one ShopDbContext per request, connected to SQL Server Express
builder.Services.AddDbContext<ShopDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ShopDb")));

// Log in with a cookie: after a correct password the server issues an encrypted cookie.
// HttpOnly = JavaScript can't read it; Secure = only sent over HTTPS.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";              // not logged in -> sent here (then back with ReturnUrl)
        o.AccessDeniedPath = "/Account/AccessDenied"; // logged in but wrong role -> 403 page
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
    });
builder.Services.AddAuthorization();

// Session: a small server-side store per visitor, used for the guest cart
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(2);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<CartService>();

// fetch() requests send the anti-forgery token in this header instead of a form field
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");

// HttpClient for the Gemini REST API, with a time limit so a slow AI never hangs the page
builder.Services.AddHttpClient<GeminiClient>(c =>
{
    c.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    c.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("Gemini:TimeoutSeconds", 15.0));
});

var app = builder.Build();

// On a new PC this creates the database, its tables and the catalog (same as Update-Database); when it is up to date it does nothing.
// Then: demo accounts + past orders, only the first time (see Data/DbSeeder.cs)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// empty error responses (404, 400, 403...) get a readable page; JSON answers from the API keep their own body
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthentication();   // reads the login cookie -> User
app.UseAuthorization();    // checks [Authorize] rules

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
