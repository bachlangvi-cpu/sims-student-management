using Microsoft.AspNetCore.Mvc;
using SIM.Models;

namespace SIM.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            ViewData["age"] = 20;
            ViewData["name"] = " Bình";
            var product = new ProductViewModel { Id = 1, Name = "Iphoen", Price= 111 };

            return View(product);
        }
    }
}
