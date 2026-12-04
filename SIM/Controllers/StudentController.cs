using Microsoft.AspNetCore.Mvc;

namespace SIM.Controllers
{
    public class StudentController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
