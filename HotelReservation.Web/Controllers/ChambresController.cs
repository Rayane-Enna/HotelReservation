using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

// TACHE 2 : catalogue, recherche de disponibilite, detail d'une chambre.
public class ChambresController : Controller
{
    public IActionResult Index() => Content("Tache 2 : catalogue des chambres (a faire)");
    public IActionResult Details(int id) => Content("Tache 2 : detail de la chambre " + id + " (a faire)");
}
