using HotelReservation.Data.Common;
using HotelReservation.Data.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Authentification par cookie (clients du site). Tache 1 : connexion / deconnexion dans AccountController.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// Chaine de connexion lue dans appsettings.json
string cs = builder.Configuration.GetConnectionString("HotelDB");
if (!string.IsNullOrWhiteSpace(cs)) Db.ConnectionString = cs;

// Tache 3 : parametres SMTP (fichier email.json non versionne).
EmailConfig.Charger(Path.Combine(builder.Environment.ContentRootPath, "email.json"));

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

Logger.Info("Application web demarree");
app.Run();
