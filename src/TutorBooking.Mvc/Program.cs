using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySql.EntityFrameworkCore.Extensions;
using TutorBooking.Mvc.Data;
using TutorBooking.Mvc.Hubs;
using TutorBooking.Mvc.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Brak ConnectionStrings:DefaultConnection w appsettings.json.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySQL(connectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "TutorBooking.Auth";
    options.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ReservationHub>("/hubs/reservations");


app.MapGet("/Admin/UserDashboard", context =>
{
    context.Response.Redirect("/UserDashboard");
    return Task.CompletedTask;
});

app.MapGet("/Admin/UserDashboard/Reservations", context =>
{
    context.Response.Redirect("/UserDashboard/Reservations");
    return Task.CompletedTask;
});

app.MapGet("/Admin/UserDashboard/Edit/{id:int}", (HttpContext context, int id) =>
{
    context.Response.Redirect($"/UserDashboard/Edit/{id}");
    return Task.CompletedTask;
});

app.MapGet("/Admin/UserDashboard/Edit", context =>
{
    context.Response.Redirect("/UserDashboard/Reservations");
    return Task.CompletedTask;
});

app.MapGet("/Admin/UserDashboard/Cancel/{id:int}", (HttpContext context, int id) =>
{
    context.Response.Redirect("/UserDashboard/Reservations");
    return Task.CompletedTask;
});

app.MapGet("/Admin/UserDashboard/ExportCsv", context =>
{
    context.Response.Redirect("/UserDashboard/ExportCsv");
    return Task.CompletedTask;
});

app.MapControllerRoute(
    name: "admin-dashboard",
    pattern: "Admin",
    defaults: new { controller = "AdminDashboard", action = "Index" });

app.MapControllerRoute(
    name: "admin-dashboard-actions",
    pattern: "Admin/AdminDashboard/{action=Index}/{id?}",
    defaults: new { controller = "AdminDashboard" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
