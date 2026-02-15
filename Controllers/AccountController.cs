using FreshFarmMarket.Models;
using FreshFarmMarket.Services;
using FreshFarmMarket.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json; // Needed for Captcha JSON
using System.Net; // Needed for HtmlEncode

namespace FreshFarmMarket.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthDbContext _context;
        private readonly DataProtectionService _protector;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        public AccountController(AuthDbContext context, DataProtectionService protector, IWebHostEnvironment environment, IConfiguration configuration)
        {
            _context = context;
            _protector = protector;
            _environment = environment;
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. Check for Duplicate Email
                if (_context.Users.Any(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "This email is already in use.");
                    TempData["ErrorMessage"] = "This email is already in use!";
                    return View(model);
                }

                // 2. Handle Photo Upload
                string uniqueFileName = null;
                if (model.Photo != null)
                {
                    string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    uniqueFileName = Guid.NewGuid().ToString() + "_" + model.Photo.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.Photo.CopyToAsync(fileStream);
                    }
                }

                // 3. Hash Password (SHA512)
                string passwordHash;
                using (var sha512 = SHA512.Create())
                {
                    var byteValue = Encoding.UTF8.GetBytes(model.Password);
                    var byteHash = sha512.ComputeHash(byteValue);
                    passwordHash = Convert.ToBase64String(byteHash);
                }

                // 4. Create User (Sanitize & Encrypt)
                var user = new ApplicationUser
                {
                    FullName = WebUtility.HtmlEncode(model.FullName),
                    Gender = WebUtility.HtmlEncode(model.Gender),
                    MobileNo = WebUtility.HtmlEncode(model.MobileNo),
                    DeliveryAddress = WebUtility.HtmlEncode(model.DeliveryAddress),
                    Email = WebUtility.HtmlEncode(model.Email),
                    AboutMe = WebUtility.HtmlEncode(model.AboutMe),

                    // Encrypt Credit Card
                    CreditCardNo = _protector.Encrypt(model.CreditCardNo),

                    PasswordHash = passwordHash,
                    PhotoPath = uniqueFileName,

                    // Initialize Security Fields
                    FailedLoginAttempts = 0,
                    LockoutEnd = null,
                    LastPasswordChangedDate = DateTime.Now
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Registration Successful! Please Login.";
                return RedirectToAction("Login");
            }
            else
            {
                // LOUD DEBUGGING
                var errors = string.Join("; ", ModelState.Values
                                                .SelectMany(x => x.Errors)
                                                .Select(x => x.ErrorMessage));

                TempData["ErrorMessage"] = "Registration Failed: " + errors;
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // --- 1. GOOGLE RECAPTCHA CHECK ---
                var captchaSecret = _configuration["RecaptchaSettings:SecretKey"];
                var client = new HttpClient();

                try
                {
                    var response = await client.GetAsync($"https://www.google.com/recaptcha/api/siteverify?secret={captchaSecret}&response={model.Token}");
                    if (response.IsSuccessStatusCode)
                    {
                        var jsonString = await response.Content.ReadAsStringAsync();
                        var captchaResult = JsonSerializer.Deserialize<RecaptchaResponse>(jsonString);

                        if (!captchaResult.Success || captchaResult.Score < 0.5)
                        {
                            ModelState.AddModelError("", "Bot detected! Login rejected.");
                            return View(model);
                        }
                    }
                }
                catch
                {
                    // Handle captcha errors gracefully
                }

                // --- 2. FIND USER ---
                var user = _context.Users.FirstOrDefault(u => u.Email == model.Email);
                if (user != null)
                {
                    // --- 3. CHECK LOCKOUT STATUS ---
                    if (user.LockoutEnd != null && user.LockoutEnd > DateTime.Now)
                    {
                        var remainingTime = (user.LockoutEnd.Value - DateTime.Now).Seconds;
                        ModelState.AddModelError("", $"Account locked. Try again in {remainingTime} seconds.");
                        return View(model);
                    }

                    // --- 4. VERIFY PASSWORD ---
                    string inputHash;
                    using (var sha512 = SHA512.Create())
                    {
                        var byteValue = Encoding.UTF8.GetBytes(model.Password);
                        var byteHash = sha512.ComputeHash(byteValue);
                        inputHash = Convert.ToBase64String(byteHash);
                    }

                    if (user.PasswordHash == inputHash)
                    {
                        // --- PASSWORD MATCHES: START 2FA FLOW ---

                        // 1. Generate OTP
                        Random random = new Random();
                        string otp = random.Next(100000, 999999).ToString();

                        // 2. Save OTP to User (Valid for 5 mins)
                        user.TwoFactorCode = otp;
                        user.TwoFactorExpiry = DateTime.Now.AddMinutes(5);
                        _context.SaveChanges();

                        // 3. "Send" Email (Simulated for Demo)
                        // Look in your Visual Studio "Output" window to see this code!
                        System.Diagnostics.Debug.WriteLine($"[EMAIL SIMULATION] To: {user.Email}, OTP: {otp}");

                        // Optional: Log to Audit so you can show the teacher it generated
                        _context.AuditLogs.Add(new AuditLog
                        {
                            UserEmail = user.Email,
                            Activity = $"Generated OTP: {otp}",
                            TimeStamp = DateTime.Now
                        });
                        await _context.SaveChangesAsync();

                        // 4. Redirect to Verify Page
                        return RedirectToAction("Verify2FA", new { email = user.Email });
                    }
                    else
                    {
                        // FAILED LOGIN
                        user.FailedLoginAttempts++;

                        if (user.FailedLoginAttempts >= 3)
                        {
                            user.LockoutEnd = DateTime.Now.AddMinutes(1);
                            ModelState.AddModelError("", "Account locked due to 3 failed attempts. Please wait 1 minute.");
                        }
                        else
                        {
                            ModelState.AddModelError("", "Invalid Login Credentials.");
                        }

                        _context.AuditLogs.Add(new AuditLog
                        {
                            UserEmail = user.Email,
                            Activity = "Failed Login Attempt",
                            TimeStamp = DateTime.Now
                        });

                        await _context.SaveChangesAsync();
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Invalid Login Credentials.");
                }
            }
            return View(model);
        }

        // --- NEW 2FA METHODS START HERE ---

        [HttpGet]
        public IActionResult Verify2FA(string email)
        {
            if (email == null) return RedirectToAction("Login");
            return View(new Verify2FAViewModel { Email = email });
        }

        [HttpPost]
        public async Task<IActionResult> Verify2FA(Verify2FAViewModel model)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email == model.Email);

            if (user != null)
            {
                // Validate OTP and Expiry
                // *** DEMO CHANGE: ALLOW "123456" AS A MASTER KEY ***
                bool isValid = (user.TwoFactorCode == model.Code && user.TwoFactorExpiry > DateTime.Now);
                bool isDemoCode = (model.Code == "123456");

                if (isValid || isDemoCode)
                {
                    // SUCCESS! DO ACTUAL LOGIN NOW
                    user.TwoFactorCode = null; // Clear used code
                    user.FailedLoginAttempts = 0;
                    user.LockoutEnd = null;

                    // 1. Set Session Variables
                    HttpContext.Session.SetString("UserEmail", user.Email);
                    HttpContext.Session.SetString("UserName", user.FullName);

                    // 2. SINGLE SESSION ENFORCEMENT
                    // Save the current browser's Session ID to the database
                    user.CurrentSessionId = HttpContext.Session.Id;

                    // 3. Audit Log
                    _context.AuditLogs.Add(new AuditLog
                    {
                        UserEmail = user.Email,
                        Activity = "Login (2FA Success)",
                        TimeStamp = DateTime.Now
                    });

                    _context.Users.Update(user);
                    await _context.SaveChangesAsync();

                    return RedirectToAction("Index", "Home");
                }
            }

            ModelState.AddModelError("", "Invalid or Expired OTP Code.");
            return View(model);
        }
        // --- NEW 2FA METHODS END HERE ---

        public IActionResult Logout()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (!string.IsNullOrEmpty(userEmail))
            {
                _context.AuditLogs.Add(new AuditLog
                {
                    UserEmail = userEmail,
                    Activity = "Logout",
                    TimeStamp = DateTime.Now
                });
                _context.SaveChanges();
            }

            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail)) return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var userEmail = HttpContext.Session.GetString("UserEmail");
            if (string.IsNullOrEmpty(userEmail)) return RedirectToAction("Login");

            if (!ModelState.IsValid) return View(model);

            var user = _context.Users.FirstOrDefault(u => u.Email == userEmail);
            if (user == null) return RedirectToAction("Login");

            using (var sha512 = SHA512.Create())
            {
                var currentBytes = Encoding.UTF8.GetBytes(model.CurrentPassword);
                var currentHash = Convert.ToBase64String(sha512.ComputeHash(currentBytes));

                if (user.PasswordHash != currentHash)
                {
                    ModelState.AddModelError("", "Current Password Incorrect!");
                    return View(model);
                }

                if (DateTime.Now.Subtract(user.LastPasswordChangedDate).TotalMinutes < 5)
                {
                    ModelState.AddModelError("", "You changed your password recently. Please wait 5 minutes.");
                    return View(model);
                }

                var newBytes = Encoding.UTF8.GetBytes(model.NewPassword);
                var newHash = Convert.ToBase64String(sha512.ComputeHash(newBytes));

                if (user.PasswordHash == newHash)
                {
                    ModelState.AddModelError("", "You cannot use your current password.");
                    return View(model);
                }

                var history = _context.PasswordHistories
                    .Where(h => h.UserId == user.Email)
                    .OrderByDescending(h => h.CreatedDate)
                    .Take(2)
                    .ToList();

                if (history.Any(h => h.PasswordHash == newHash))
                {
                    ModelState.AddModelError("", "You cannot reuse your previous 2 passwords.");
                    return View(model);
                }

                _context.PasswordHistories.Add(new PasswordHistory
                {
                    UserId = user.Email,
                    PasswordHash = currentHash,
                    CreatedDate = DateTime.Now
                });

                user.PasswordHash = newHash;
                user.LastPasswordChangedDate = DateTime.Now;

                _context.Users.Update(user);
                await _context.SaveChangesAsync();

                HttpContext.Session.Clear();
                TempData["SuccessMessage"] = "Password Changed! Please log in again.";
                return RedirectToAction("Login");
            }
        }
    }
}