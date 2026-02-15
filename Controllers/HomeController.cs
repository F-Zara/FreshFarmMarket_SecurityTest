using FreshFarmMarket.Models;
using FreshFarmMarket.Services;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace FreshFarmMarket.Controllers
{
    [SessionCheck]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        // We need the Database and the Encryption Service here too!
        private readonly AuthDbContext _context;
        private readonly DataProtectionService _protector;

        public HomeController(ILogger<HomeController> logger, AuthDbContext context, DataProtectionService protector)
        {
            _logger = logger;
            _context = context;
            _protector = protector;
        }

        public IActionResult Index()
        {
            // 1. Check if Session exists
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail))
            {
                // No session? Redirect to Login
                return RedirectToAction("Login", "Account");
            }

            // 2. Retrieve User from Database
            var user = _context.Users.FirstOrDefault(u => u.Email == userEmail);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 3. DECRYPT the Credit Card (Requirement: Display decrypted data)
            // We are NOT saving this back to the DB, just showing it in memory.
            user.CreditCardNo = _protector.Decrypt(user.CreditCardNo);

            return View(user);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? statusCode)
        {
            if (statusCode.HasValue)
            {
                if (statusCode.Value == 404)
                {
                    ViewBag.ErrorMessage = "Sorry, the resource you requested could not be found.";
                    ViewBag.ErrorTitle = "Page Not Found";
                }
                else
                {
                    ViewBag.ErrorMessage = "An unexpected error occurred.";
                    ViewBag.ErrorTitle = "Error";
                }
            }
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}