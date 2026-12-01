using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
