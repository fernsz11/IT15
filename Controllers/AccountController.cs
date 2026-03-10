using System.Collections.Concurrent;
using System.Security.Claims;
using IT15_HotelSafe.Data;
using IT15_HotelSafe.Models;
using IT15_HotelSafe.Models.ViewModels;
using IT15_HotelSafe.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IT15_HotelSafe.Controllers
{
    public class AccountController : Controller
    {
        // ── QR Login session store ────────────────────────────
        private class QrLoginSession
        {
            public string Token { get; set; } = string.Empty;
            public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string? Username { get; set; }
            public string? FullName { get; set; }
            public string? Email { get; set; }
            public string? Role { get; set; }
        }
        private static readonly ConcurrentDictionary<string, QrLoginSession> _qrSessions = new();
        private readonly ApplicationDbContext _context;
        private readonly Services.AuthenticationService _authService;
        private readonly EmailService _emailService;
        private readonly TotpService _totpService;

        public AccountController(ApplicationDbContext context, Services.AuthenticationService authService, EmailService emailService, TotpService totpService)
        {
            _context = context;
            _authService = authService;
            _emailService = emailService;
            _totpService = totpService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Dashboard", "Home");

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _authService.ValidateUser(model.Username, model.Password);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            // If 2FA is enabled, redirect to verification page instead of signing in
            if (user.TwoFactorEnabled && !string.IsNullOrEmpty(user.TwoFactorSecret))
            {
                var verifyModel = new TwoFactorVerifyViewModel
                {
                    UserId = user.UserID,
                    Username = user.Username,
                    RememberMe = model.RememberMe,
                    ReturnUrl = returnUrl
                };
                return View("VerifyTwoFactor", verifyModel);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role),
                new("FullName", user.FullName),
                new(ClaimTypes.Email, user.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Dashboard", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Super Admin,Admin")]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Super Admin,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (await _context.Users_HotelSafe.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError("Username", "Username already exists.");
                return View(model);
            }

            if (await _context.Users_HotelSafe.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email already exists.");
                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                PasswordHash = _authService.HashPassword(model.Password),
                FirstName = model.FirstName,
                LastName = model.LastName,
                Role = model.Role,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            _context.Users_HotelSafe.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User registered successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ── User Management ────────────────────────────────────
        [HttpGet]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> Index(string? search = null, string? role = null)
        {
            var query = _context.Users_HotelSafe.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(u => u.Username.Contains(search) ||
                    u.FirstName.Contains(search) ||
                    u.LastName.Contains(search) ||
                    u.Email.Contains(search));

            if (!string.IsNullOrWhiteSpace(role))
                query = query.Where(u => u.Role == role);

            var users = await query.OrderBy(u => u.Role).ThenBy(u => u.Username).ToListAsync();

            ViewBag.SearchQuery = search ?? "";
            ViewBag.SelectedRole = role ?? "";
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var user = await _context.Users_HotelSafe.FindAsync(id);
            if (user == null) return NotFound();

            // Prevent deactivating yourself
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (user.UserID == currentUserId)
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction(nameof(Index));
            }

            // Admin cannot deactivate Super Admin
            if (user.Role == "Super Admin" && !User.IsInRole("Super Admin"))
            {
                TempData["Error"] = "Only Super Admin can manage other Super Admin accounts.";
                return RedirectToAction(nameof(Index));
            }

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"User {user.Username} has been {(user.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin")]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var user = await _context.Users_HotelSafe.FindAsync(id);
            if (user == null) return NotFound();

            // Generate a random temporary password
            var newPassword = GenerateTemporaryPassword();
            user.PasswordHash = _authService.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            // Send email with new password
            try
            {
                await _emailService.SendPasswordResetEmailAsync(user.Email, user.FullName, newPassword);
                TempData["Success"] = $"Password reset for {user.Username}. New password sent to {user.Email}.";
            }
            catch
            {
                TempData["Success"] = $"Password reset for {user.Username}. New temporary password: {newPassword}";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Admin,Admin")]
        public async Task<IActionResult> UpdateRole(int id, string newRole)
        {
            var user = await _context.Users_HotelSafe.FindAsync(id);
            if (user == null) return NotFound();

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (user.UserID == currentUserId)
            {
                TempData["Error"] = "You cannot change your own role.";
                return RedirectToAction(nameof(Index));
            }

            // Only Super Admin can assign Super Admin role
            if ((newRole == "Super Admin" || user.Role == "Super Admin") && !User.IsInRole("Super Admin"))
            {
                TempData["Error"] = "Only Super Admin can manage Super Admin roles.";
                return RedirectToAction(nameof(Index));
            }

            user.Role = newRole;
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Role updated for {user.Username} to {newRole}.";
            return RedirectToAction(nameof(Index));
        }

        private static string GenerateTemporaryPassword()
        {
            const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string lower = "abcdefghijklmnopqrstuvwxyz";
            const string digits = "0123456789";
            const string special = "@#$!%&";
            var random = new Random();
            var password = new char[10];
            password[0] = upper[random.Next(upper.Length)];
            password[1] = lower[random.Next(lower.Length)];
            password[2] = digits[random.Next(digits.Length)];
            password[3] = special[random.Next(special.Length)];
            var all = upper + lower + digits + special;
            for (int i = 4; i < 10; i++)
                password[i] = all[random.Next(all.Length)];
            return new string(password.OrderBy(_ => random.Next()).ToArray());
        }

        // ── Two-Factor Authentication ──────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyTwoFactor(TwoFactorVerifyViewModel model)
        {
            var user = await _context.Users_HotelSafe.FindAsync(model.UserId);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Invalid verification attempt.");
                return View(model);
            }

            bool isValid = false;

            if (model.UseRecoveryCode)
            {
                // Validate recovery code
                var (valid, remaining) = _totpService.ValidateRecoveryCode(user.RecoveryCodes ?? "", model.Code);
                if (valid)
                {
                    user.RecoveryCodes = remaining;
                    await _context.SaveChangesAsync();
                    isValid = true;
                }
            }
            else
            {
                // Validate TOTP code
                isValid = _totpService.ValidateCode(user.TwoFactorSecret ?? "", model.Code);
            }

            if (!isValid)
            {
                ModelState.AddModelError(string.Empty, model.UseRecoveryCode
                    ? "Invalid recovery code."
                    : "Invalid verification code. Please try again.");
                return View(model);
            }

            // Sign in the user
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role),
                new("FullName", user.FullName),
                new(ClaimTypes.Email, user.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);

            return RedirectToAction("Dashboard", "Home");
        }

        // ── Settings Page ──────────────────────────────────────
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Settings()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users_HotelSafe.FindAsync(userId);
            if (user == null) return NotFound();

            var model = new TwoFactorSettingsViewModel
            {
                IsEnabled = user.TwoFactorEnabled
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> SetupTwoFactor()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users_HotelSafe.FindAsync(userId);
            if (user == null) return NotFound();

            // Generate a new secret
            var secret = _totpService.GenerateSecret();
            var qrUri = _totpService.GetQrCodeUri(secret, user.Username);

            var model = new TwoFactorSettingsViewModel
            {
                IsEnabled = user.TwoFactorEnabled,
                QrCodeUri = qrUri,
                Secret = secret,
                ShowSetup = true
            };

            return View("Settings", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> EnableTwoFactor(string secret, string verifyCode)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users_HotelSafe.FindAsync(userId);
            if (user == null) return NotFound();

            // Verify the code before enabling
            if (!_totpService.ValidateCode(secret, verifyCode))
            {
                var qrUri = _totpService.GetQrCodeUri(secret, user.Username);
                var model = new TwoFactorSettingsViewModel
                {
                    IsEnabled = false,
                    QrCodeUri = qrUri,
                    Secret = secret,
                    ShowSetup = true,
                    VerifyCode = verifyCode
                };
                TempData["Error"] = "Invalid verification code. Please scan the QR code and enter the code from your authenticator app.";
                return View("Settings", model);
            }

            // Generate recovery codes
            var recoveryCodes = _totpService.GenerateRecoveryCodes();

            user.TwoFactorEnabled = true;
            user.TwoFactorSecret = secret;
            user.RecoveryCodes = string.Join(",", recoveryCodes);
            await _context.SaveChangesAsync();

            var resultModel = new TwoFactorSettingsViewModel
            {
                IsEnabled = true,
                RecoveryCodes = recoveryCodes,
                ShowRecoveryCodes = true
            };

            TempData["Success"] = "Two-factor authentication has been enabled successfully!";
            return View("Settings", resultModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> DisableTwoFactor()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users_HotelSafe.FindAsync(userId);
            if (user == null) return NotFound();

            user.TwoFactorEnabled = false;
            user.TwoFactorSecret = null;
            user.RecoveryCodes = null;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Two-factor authentication has been disabled.";
            return RedirectToAction(nameof(Settings));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> RegenerateRecoveryCodes()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users_HotelSafe.FindAsync(userId);
            if (user == null || !user.TwoFactorEnabled) return NotFound();

            var recoveryCodes = _totpService.GenerateRecoveryCodes();
            user.RecoveryCodes = string.Join(",", recoveryCodes);
            await _context.SaveChangesAsync();

            var model = new TwoFactorSettingsViewModel
            {
                IsEnabled = true,
                RecoveryCodes = recoveryCodes,
                ShowRecoveryCodes = true
            };

            TempData["Success"] = "New recovery codes generated. Save them in a safe place!";
            return View("Settings", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> ViewRecoveryCodes()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users_HotelSafe.FindAsync(userId);
            if (user == null || !user.TwoFactorEnabled) return NotFound();

            var codes = (user.RecoveryCodes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

            var model = new TwoFactorSettingsViewModel
            {
                IsEnabled = true,
                RecoveryCodes = codes,
                ShowRecoveryCodes = true
            };

            return View("Settings", model);
        }

        // ── QR Code Login Flow ─────────────────────────────────
        [HttpGet]
        public IActionResult GenerateQrToken()
        {
            // Clean up expired sessions (older than 5 minutes)
            var expired = _qrSessions.Where(x => x.Value.CreatedAt < DateTime.UtcNow.AddMinutes(-5)).Select(x => x.Key).ToList();
            foreach (var key in expired) _qrSessions.TryRemove(key, out _);

            var token = Guid.NewGuid().ToString("N");
            _qrSessions[token] = new QrLoginSession { Token = token };

            var url = $"{Request.Scheme}://{Request.Host}/Account/QrLogin?token={token}";
            return Json(new { token, url });
        }

        [HttpGet]
        public IActionResult QrLogin(string token)
        {
            if (string.IsNullOrEmpty(token) || !_qrSessions.ContainsKey(token))
            {
                ViewBag.Error = "This QR code has expired. Please generate a new one.";
                return View("QrLogin");
            }

            var session = _qrSessions[token];
            if (session.CreatedAt < DateTime.UtcNow.AddMinutes(-5))
            {
                _qrSessions.TryRemove(token, out _);
                ViewBag.Error = "This QR code has expired. Please generate a new one.";
                return View("QrLogin");
            }

            ViewBag.Token = token;
            return View("QrLogin");
        }

        [HttpPost]
        public async Task<IActionResult> QrLoginVerify([FromBody] QrLoginRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Token) || string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Code))
                return Json(new { success = false, message = "All fields are required." });

            if (!_qrSessions.TryGetValue(request.Token, out var session))
                return Json(new { success = false, message = "QR session expired. Please try again." });

            if (session.CreatedAt < DateTime.UtcNow.AddMinutes(-5))
            {
                _qrSessions.TryRemove(request.Token, out _);
                return Json(new { success = false, message = "QR session expired. Please try again." });
            }

            // Find user
            var user = await _context.Users_HotelSafe
                .FirstOrDefaultAsync(u => u.Username == request.Username && u.IsActive);

            if (user == null)
                return Json(new { success = false, message = "User not found." });

            if (!user.TwoFactorEnabled || string.IsNullOrEmpty(user.TwoFactorSecret))
                return Json(new { success = false, message = "Two-factor authentication is not enabled for this account. Please use the standard login." });

            // Validate TOTP code
            if (!_totpService.ValidateCode(user.TwoFactorSecret, request.Code))
                return Json(new { success = false, message = "Invalid verification code." });

            // Mark session as authenticated
            session.IsAuthenticated = true;
            session.UserId = user.UserID;
            session.Username = user.Username;
            session.FullName = user.FullName;
            session.Email = user.Email;
            session.Role = user.Role;

            return Json(new { success = true, message = "Verified! You will be signed in on your desktop." });
        }

        [HttpGet]
        public IActionResult CheckQrLogin(string token)
        {
            if (string.IsNullOrEmpty(token) || !_qrSessions.TryGetValue(token, out var session))
                return Json(new { authenticated = false, expired = true });

            if (session.CreatedAt < DateTime.UtcNow.AddMinutes(-5))
            {
                _qrSessions.TryRemove(token, out _);
                return Json(new { authenticated = false, expired = true });
            }

            return Json(new { authenticated = session.IsAuthenticated, expired = false });
        }

        [HttpGet]
        public async Task<IActionResult> CompleteQrLogin(string token)
        {
            if (string.IsNullOrEmpty(token) || !_qrSessions.TryGetValue(token, out var session))
                return RedirectToAction("Login");

            if (!session.IsAuthenticated || session.UserId == null)
                return RedirectToAction("Login");

            // Remove the session token
            _qrSessions.TryRemove(token, out _);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, session.UserId.Value.ToString()),
                new(ClaimTypes.Name, session.Username ?? ""),
                new(ClaimTypes.Role, session.Role ?? ""),
                new("FullName", session.FullName ?? ""),
                new(ClaimTypes.Email, session.Email ?? "")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = false,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });

            return RedirectToAction("Dashboard", "Home");
        }
    }

    public class QrLoginRequest
    {
        public string Token { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}
