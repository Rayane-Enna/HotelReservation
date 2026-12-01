using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

// TACHE 3 : reservations du client connecte. Toutes les pages exigent une connexion.
[Authorize]
public class ReservationsController : Controller
{
    public IActionResult Create(int chambreId, string arrivee, string depart, int nbPersonnes) =>
        Content("Tache 3 : nouvelle reservation (a faire)");
    public IActionResult MesReservations() => Content("Tache 3 : mes reservations (a faire)");
    public IActionResult Details(int id) => Content("Tache 3 : detail de la reservation " + id + " (a faire)");
    public IActionResult Bon(int id) => Content("Tache 3 : bon PDF " + id + " (a faire)");
}
