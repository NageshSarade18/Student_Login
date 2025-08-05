using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Student_Login.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

using Student_Login.Data;
using Microsoft.EntityFrameworkCore;

namespace Student_Login.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;

        public HomeController(ILogger<HomeController> logger, AppDbContext context, IEmailService emailService)
        {
            _logger = logger;
            _context = context;
            _emailService = emailService;
        }





        public IActionResult AdminLogout()
        {
            HttpContext.Session.Remove("AdminSession");
            return RedirectToAction("AdminLogin");
        }

        public IActionResult AdminDashboard()
        {
            if (HttpContext.Session.GetString("AdminSession") != "true")
                return RedirectToAction("AdminLogin");

            var students = _context.Students.ToList();
            return View(students);
        }

        // GET: EditStudent
        [HttpGet]
        public async Task<IActionResult> EditStudent(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student == null)
            {
                return NotFound();
            }
            return View(student); // Now the Id will be passed to the form correctly
        }


        // POST: EditStudent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStudent(Student updatedStudent)
        {
            //if (!ModelState.IsValid)
            //{
            //    return View(updatedStudent);
            //}

            var existingStudent = await _context.Students.FindAsync(updatedStudent.Id);
            if (existingStudent == null)
            {
                return NotFound();
            }
            try
            {
                existingStudent.FirstName = updatedStudent.FirstName;
                existingStudent.LastName = updatedStudent.LastName;
                existingStudent.Class = updatedStudent.Class;
                existingStudent.Branch = updatedStudent.Branch;
                existingStudent.DOB = updatedStudent.DOB;
                existingStudent.Email = updatedStudent.Email;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Student updated successfully!";
                return RedirectToAction("AdminDashboard"); // Ensure this action shows TempData
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError("", "Unable to save changes. Try again.");
                return View(updatedStudent);
            }
        }




        public IActionResult DeleteStudent(int id)
        {
            var student = _context.Students.Find(id);
            _context.Students.Remove(student);
            _context.SaveChanges();
            return RedirectToAction("AdminDashboard");
        }

        public IActionResult StudentAnalytics()
        {
            var data = _context.Students
                .GroupBy(s => s.Branch)
                .Select(g => new
                {
                    Branch = g.Key,
                    Count = g.Count()
                }).ToList();

            ViewBag.BranchNames = data.Select(x => x.Branch).ToArray();
            ViewBag.BranchCounts = data.Select(x => x.Count).ToArray();

            return View();
        }




        public IActionResult Index()
        {
            return View();
        }

        // ---------- Student Registration ----------
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Register()
        {
            return View(new Student());
        }

        [HttpPost]
        public async Task<IActionResult> Register(Student student)
        {
            // Check for duplicate email
            if (_context.Students.Any(s => s.Email == student.Email))
            {
                TempData["ErrorMessage"] = "⚠️ This email is already registered.";
                return View(student);
            }

            // Generate email verification token
            student.EmailVerificationToken = Guid.NewGuid().ToString();
            student.IsEmailVerified = false;

            // Save to database
            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            // Generate verification URL
            string verifyUrl = Url.Action("VerifyEmail", "Home", new
            {
                token = student.EmailVerificationToken,
                email = student.Email
            }, Request.Scheme);

            // Prepare HTML email body
            string body = $@"
        <p>Hi <strong>{student.FirstName}</strong>,</p>
        <p>Thank you for registering. Please verify your email address by clicking the link below:</p>
        <p><a href='{verifyUrl}'>Verify Email</a></p>
        <p>If the above link doesn't work, copy and paste the following URL into your browser:</p>
        <p>{verifyUrl}</p>
        <p><i>Note: If you're using a mobile device, long press the link and choose 'Open in browser.'</i></p>
        <br>
        <p>Best Regards,<br>Your Application Team</p>
    ";

            // Send email
            try
            {
                await _emailService.SendEmailAsync(student.Email, "Email Verification", body);
                TempData["Message"] = "✅ Registration successful! Please check your email for verification.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "⚠️ Registered successfully, but verification email could not be sent. Please contact support.";
            }

            return RedirectToAction("Login");
        }



        public async Task<IActionResult> VerifyEmail(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return BadRequest("Invalid verification token.");
            }

            var student = _context.Students.FirstOrDefault(s => s.EmailVerificationToken == token);
            if (student == null)
            {
                return NotFound("Verification token not found.");
            }

            student.IsEmailVerified = true;
            student.EmailVerificationToken = null; // clear token after verification
            await _context.SaveChangesAsync();

            return View("EmailVerified"); // show a confirmation view
        }




        // ---------- Student Login ----------
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Login()
        {
            HttpContext.Session.Clear(); // ✅ Clear any previous session

            if (HttpContext.Session.GetString("StudentSession") != null)
                return RedirectToAction("Dashboard");

            if (HttpContext.Session.GetString("AdminSession") == "true")
                return RedirectToAction("AdminDashboard");

            return View(new Student());
        }


        [HttpPost]
        public IActionResult Login(Student model)
        {
            if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Password))
            {
                TempData["ErrorMessage"] = "⚠️ Email and Password cannot be empty!";
                return View(new Student());
            }

            // 1. Check for Admin (hardcoded for now)
            if (model.Email.ToLower() == "nageshsarade@gmail.com" && model.Password == "Nagesh")
            {
                HttpContext.Session.SetString("AdminSession", "true");
                return RedirectToAction("AdminDashboard");
            }

            // 2. Check for Student
            var user = _context.Students.FirstOrDefault(x =>
                x.Email.ToLower() == model.Email.ToLower() && x.Password == model.Password);

            if (user == null)
            {
                TempData["ErrorMessage"] = "❌ Invalid login credentials.";
                return View(new Student());
            }

            // Check if email verified
            if (!user.IsEmailVerified)
            {
                TempData["ErrorMessage"] = "Please verify your email before logging in.";
                return View(new Student());
            }

            // All good - login success
            HttpContext.Session.SetString("StudentSession", user.Email);
            return RedirectToAction("Dashboard");
        }




        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }





        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var user = _context.Students.FirstOrDefault(u => u.Email == email);
            if (user == null) return View("ForgotPasswordConfirmation");

            user.PasswordResetToken = Guid.NewGuid().ToString();
            user.TokenExpiryTime = DateTime.UtcNow.AddMinutes(15);

            await _context.SaveChangesAsync();

            var resetLink = Url.Action("ResetPassword", "Home", new { token = user.PasswordResetToken }, Request.Scheme);
            var body = $"Click <a href='{resetLink}'>here</a> to reset your password.";

            await _emailService.SendEmailAsync(user.Email, "Reset Password", body);

            return View("ForgotPasswordConfirmation");
        }


        [HttpGet]
        public IActionResult ResetPassword(string token)
        {
            return View(new ResetPasswordViewModel { Token = token });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            var user = _context.Students.FirstOrDefault(x => x.PasswordResetToken == model.Token && x.TokenExpiryTime > DateTime.UtcNow);
            if (user == null) return NotFound("Invalid or expired token.");

            user.Password = model.NewPassword;
            user.PasswordResetToken = null;
            user.TokenExpiryTime = null;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Password reset successfully!";
            return RedirectToAction("Login");
        }





        // ---------- Dashboard ----------
        public IActionResult Dashboard()
        {
            var email = HttpContext.Session.GetString("StudentSession");
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("Login");
            }

            var student = _context.Students.FirstOrDefault(s => s.Email == email);

            if (student == null)
            {
                return RedirectToAction("Login");
            }

            return View(student); // send student model to dashboard view
        }


        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // ---------- Privacy/Error ----------







        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
