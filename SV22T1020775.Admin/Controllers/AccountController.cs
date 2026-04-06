using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using SV22T1020775.Models.Security;
using SV22T1020775.Admin.AppCodes;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Admin;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

namespace SV22T1020775.Admin.Controllers
{
    /// <summary>
    /// Quản lý chức năng đăng nhập và tài khoản người dùng.
    /// </summary>
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị trang đăng nhập hệ thống.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            ViewBag.username = username;
            
            if(string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Nhập email và mật khẩu");
                return View();
            }

           string encryptedPassword = ToMD5(password);
           var account = await UserAccountService.AuthorizeEmployeeAsync(username, encryptedPassword);
           if (account == null)
           {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                return View();
           }

           // Tách danh sách quyền từ chuỗi RoleNames trong DB
           var roles = new List<string>();
           if (!string.IsNullOrWhiteSpace(account.RoleNames))
           {
               roles = account.RoleNames.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                                        .Select(r => r.Trim().ToLowerInvariant())
                                        .ToList();
           }

           var userData = new WebUserData()
           {
                UserId = account.UserId,
                UserName = account.UserName,
                DisplayName = account.DisplayName,
                Email = account.Email,
                Photo = account.Photo,
                Roles = roles
           };

           var principal = userData.CreatePrincipal();
           await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
           
           return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Thực hiện đăng xuất và chuyển về trang phù hợp.
        /// </summary>
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Clear();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Hiển thị trang đổi mật khẩu của người dùng.
        /// </summary>
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        /// <summary>
        /// Thực hiện đổi mật khẩu cho người dùng đang đăng nhập.
        /// </summary>
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("", "Xác nhận mật khẩu mới không đúng");
                return View();
            }

            var userData = User.GetUserData();
            if (userData == null)
                return RedirectToAction("Login");

            // Kiểm tra mật khẩu cũ
            var account = await UserAccountService.AuthorizeEmployeeAsync(userData.UserName!, ToMD5(oldPassword));
            if (account == null)
            {
                ModelState.AddModelError("", "Mật khẩu cũ không chính xác");
                return View();
            }

            // Cập nhật mật khẩu mới
            bool result = await UserAccountService.ChangeEmployeePasswordAsync(userData.UserName!, ToMD5(newPassword));
            if (result)
            {
                ViewBag.Message = "Đổi mật khẩu thành công";
                return View();
            }
            else
            {
                ModelState.AddModelError("", "Hệ thống lỗi, vui lòng thử lại sau");
                return View();
            }
        }

        /// <summary>
        /// Hiển thị trang thông báo từ chối truy cập.
        /// </summary>
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private static string ToMD5(string value)
        {
            using var md5 = MD5.Create();
            byte[] inputBytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            byte[] hashBytes = md5.ComputeHash(inputBytes);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }
    }
}
