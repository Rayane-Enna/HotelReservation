using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

// TACHE 1 : inscription, connexion, deconnexion, profil.
public class AccountController : Controller
{
    public IActionResult Login() => Content("Tache 1 : connexion (a faire)");
    public IActionResult Register() => Content("Tache 1 : inscription (a faire)");
    public IActionResult Logout() => Content("Tache 1 : deconnexion (a faire)");
    public IActionResult Profil() => Content("Tache 1 : profil (a faire)");
}
