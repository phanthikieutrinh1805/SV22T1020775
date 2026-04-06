using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Models.Partner;
using SV22T1020775.Models.Security;
using System.Security.Claims;

namespace SV22T1020775.Shop.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string userName, string password, bool remember = false)
        {
            userName = (userName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(userName) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            var userAccount = await AuthenticateCustomerAsync(userName, password);
            if (userAccount == null)
            {
                ModelState.AddModelError("", "Đăng nhập thất bại. Vui lòng kiểm tra lại Email và Mật khẩu.");
                return View();
            }

            await SignInCustomerAsync(userAccount, remember);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(Customer data, string confirmPassword)
        {
            if (string.IsNullOrEmpty(data.Email) || string.IsNullOrEmpty(data.Password) || string.IsNullOrEmpty(data.CustomerName) || string.IsNullOrEmpty(data.Province))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ Tên, Email, Mật khẩu và Tỉnh/Thành.");
                ViewBag.ActiveTab = "register";
                return View("Login");
            }

            if (data.Password != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu xác nhận không khớp.");
                ViewBag.ActiveTab = "register";
                return View("Login");
            }

            bool isValidEmail = await PartnerDataService.ValidateCustomerEmailAsync(data.Email);
            if (!isValidEmail)
            {
                ModelState.AddModelError("", "Email này đã được sử dụng bởi một tài khoản khác.");
                ViewBag.ActiveTab = "register";
                return View("Login");
            }

            // Secure Hash
            data.Password = SecurityUtility.ComputeMD5(data.Password);
            data.IsLocked = false;
            
            // Normalize Nullable texts
            if(data.ContactName == null) data.ContactName = string.Empty;
            if(data.Address == null) data.Address = string.Empty;
            if(data.Phone == null) data.Phone = string.Empty;

            int customerId = await PartnerDataService.AddCustomerAsync(data);

            if (customerId > 0)
            {
                TempData["SuccessMessage"] = "Tạo tài khoản thành công! Bạn có thể đăng nhập ngay bây giờ.";
                return RedirectToAction("Login");
            }
            
            ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình hệ thống ghi nhận. Vui lòng thử lại.");
            ViewBag.ActiveTab = "register";
            return View("Login");
        }

        [Authorize]
        public async Task<IActionResult> Profile()
        {
            int customerID = int.Parse(User.FindFirstValue(ClaimTypes.Name) ?? "0");
            var customer = await PartnerDataService.GetCustomerAsync(customerID);
            return View(customer);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(Customer data)
        {
            int customerID = int.Parse(User.FindFirstValue(ClaimTypes.Name) ?? "0");
            if (data.CustomerID != customerID)
                return RedirectToAction("Profile");

            var currentCustomer = await PartnerDataService.GetCustomerAsync(customerID);
            if (currentCustomer == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin tài khoản.";
                return RedirectToAction("Profile");
            }

            if (string.IsNullOrEmpty(data.CustomerName) || string.IsNullOrEmpty(data.Email))
            {
                TempData["ErrorMessage"] = "Tên và Email không được để trống.";
                return RedirectToAction("Profile");
            }

            bool isValidEmail = await PartnerDataService.ValidateCustomerEmailAsync(data.Email, customerID);
            if (!isValidEmail)
            {
                TempData["ErrorMessage"] = "Email này đã được sử dụng bởi một tài khoản khác.";
                return RedirectToAction("Profile");
            }

            currentCustomer.CustomerName = data.CustomerName.Trim();
            currentCustomer.ContactName = (data.ContactName ?? string.Empty).Trim();
            currentCustomer.Email = data.Email.Trim();
            currentCustomer.Phone = (data.Phone ?? string.Empty).Trim();
            currentCustomer.Address = (data.Address ?? string.Empty).Trim();
            currentCustomer.Province = string.IsNullOrWhiteSpace(data.Province) ? null : data.Province.Trim();

            bool isUpdated = await PartnerDataService.UpdateCustomerAsync(currentCustomer);
            if (isUpdated)
            {
                await SignInCustomerAsync(new UserAccount
                {
                    UserId = currentCustomer.CustomerID.ToString(),
                    UserName = currentCustomer.Email,
                    DisplayName = currentCustomer.CustomerName,
                    Email = currentCustomer.Email,
                    RoleNames = "customer"
                });

                TempData["SuccessMessage"] = "Cập nhật hồ sơ của bạn thành công!";
                return RedirectToAction("Profile");
            }

            TempData["ErrorMessage"] = "Có sự cố khi cập nhật hồ sơ. Vui lòng thử lại.";
            return RedirectToAction("Profile");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(oldPassword) || string.IsNullOrEmpty(newPassword))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập mật khẩu cũ và mật khẩu mới.";
                return RedirectToAction("Profile");
            }

            if (newPassword != confirmPassword)
            {
                TempData["ErrorMessage"] = "Xác nhận mật khẩu mới không khớp.";
                return RedirectToAction("Profile");
            }

            string email = User.FindFirstValue(ClaimTypes.Email) ?? "";

            // Kiểm tra mật khẩu cũ
            var user = await AuthenticateCustomerAsync(email, oldPassword);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Mật khẩu cũ không chính xác.";
                return RedirectToAction("Profile");
            }

            // Đổi mật khẩu
            string hashedNewPassword = SecurityUtility.ComputeMD5(newPassword);
            bool isChanged = await UserAccountService.ChangeCustomerPasswordAsync(email, hashedNewPassword);

            if (isChanged)
            {
                TempData["SuccessMessage"] = "Cập nhật bảo mật thành công!";
                return RedirectToAction("Profile");
            }

            TempData["ErrorMessage"] = "Đổi mật khẩu thất bại. Vui lòng thử lại.";
            return RedirectToAction("Profile");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private async Task SignInCustomerAsync(UserAccount userAccount, bool remember = false)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, userAccount.UserId),
                new Claim(ClaimTypes.GivenName, userAccount.DisplayName),
                new Claim(ClaimTypes.Email, userAccount.Email),
                new Claim(ClaimTypes.Role, userAccount.RoleNames)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = remember
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                                          new ClaimsPrincipal(claimsIdentity),
                                          authProperties);
        }

        private static async Task<UserAccount?> AuthenticateCustomerAsync(string userName, string password)
        {
            var userAccount = await UserAccountService.AuthorizeCustomerAsync(userName, password);
            if (userAccount != null)
                return userAccount;

            string hashedPassword = SecurityUtility.ComputeMD5(password);
            if (hashedPassword == password)
                return null;

            return await UserAccountService.AuthorizeCustomerAsync(userName, hashedPassword);
        }
    }
}
