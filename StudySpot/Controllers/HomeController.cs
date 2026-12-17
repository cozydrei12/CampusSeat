using Microsoft.AspNetCore.Mvc;
namespace StudySpot.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("Staff")) return RedirectToAction("Dashboard", "Admin");
        return RedirectToAction("Index", "Reservation");   
    }
}