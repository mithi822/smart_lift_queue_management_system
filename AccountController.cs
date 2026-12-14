using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.EntityFrameworkCore;
using SmartLiftQueueSystem.Data;
using SmartLiftQueueSystem.Models;

namespace SmartLiftQueueSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Account/Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        public async Task<IActionResult> Register(Student student, string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Password is required.");
                return View(student);
            }

            if (ModelState.IsValid)
            {
                bool emailExists = await _context.Students.AnyAsync(s => s.Email == student.Email);
                if (emailExists)
                {
                    ModelState.AddModelError("", "This email is already registered.");
                    return View(student);
                }

                student.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
                _context.Students.Add(student);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Registration successful! Please login below.";
                return RedirectToAction("Login");
            }

            return View(student);
        }

        // GET: /Account/Login
        public IActionResult Login()
        {
            return View();
        }
        // POST: /Account/Login
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var student = await _context.Students.FirstOrDefaultAsync(s => s.Email == email);

            if (student == null || !BCrypt.Net.BCrypt.Verify(password, student.PasswordHash))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            // Login successful - store student info in session
            HttpContext.Session.SetInt32("StudentId", student.StudentId);
            HttpContext.Session.SetString("StudentName", student.FullName);
            return RedirectToAction("Dashboard", "Queue");
        }
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
        // GET: /Account/GuardLogin
        public IActionResult GuardLogin()
        {
            return View();
        }

        // POST: /Account/GuardLogin
        [HttpPost]
        public async Task<IActionResult> GuardLogin(string email, string password)
        {
            var guard = await _context.Guards.FirstOrDefaultAsync(g => g.Email == email);

            if (guard == null || !BCrypt.Net.BCrypt.Verify(password, guard.PasswordHash))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            HttpContext.Session.SetInt32("GuardId", guard.GuardId);
            HttpContext.Session.SetString("GuardName", guard.FullName);

            return RedirectToAction("Dashboard", "Guard");
        }
        public IActionResult GuardLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("GuardLogin");
        }
        // GET: /Account/AdminLogin
        public IActionResult AdminLogin()
        {
            return View();
        }
        // GET: /Account/GuardRegister
        public IActionResult GuardRegister()
        {
            return View();
        }

        // POST: /Account/GuardRegister
        [HttpPost]
        public async Task<IActionResult> GuardRegister(Guard guard, string password, string code)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Password is required.");
                return View(guard);
            }

            if (ModelState.IsValid)
            {
                var guardCode = await _context.GuardCodes
                    .FirstOrDefaultAsync(c => c.Code == code && !c.IsUsed);

                if (guardCode == null)
                {
                    ModelState.AddModelError("", "Invalid or already used registration code.");
                    return View(guard);
                }

                bool emailExists = await _context.Guards.AnyAsync(g => g.Email == guard.Email);
                if (emailExists)
                {
                    ModelState.AddModelError("", "This email is already registered.");
                    return View(guard);
                }

                guard.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
                _context.Guards.Add(guard);

                guardCode.IsUsed = true;
                guardCode.UsedAt = DateTime.Now;

                await _context.SaveChangesAsync();

                TempData["Message"] = "Registration successful! Please login below.";
                return RedirectToAction("GuardLogin");
            }

            return View(guard);
        }

        // POST: /Account/AdminLogin
        [HttpPost]
        public async Task<IActionResult> AdminLogin(string email, string password)
        {
            var admin = await _context.Admins.FirstOrDefaultAsync(a => a.Email == email);

            if (admin == null || !BCrypt.Net.BCrypt.Verify(password, admin.PasswordHash))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            HttpContext.Session.SetInt32("AdminId", admin.AdminId);
            HttpContext.Session.SetString("AdminName", admin.FullName);

            return RedirectToAction("Dashboard", "Admin");
        }

        public IActionResult AdminLogout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("AdminLogin");
        }
    }
}