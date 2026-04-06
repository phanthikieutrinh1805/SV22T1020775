using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Shop.Models;

namespace SV22T1020775.Shop.Controllers
{
    public class CartController : Controller
    {
        private const string CART_SESSION_KEY = "MyCart";

        /// <summary>
        /// Hiển thị giỏ hàng
        /// </summary>
        public IActionResult Index()
        {
            return View(GetCart());
        }

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng
        /// </summary>
        public async Task<IActionResult> Add(int id, int quantity = 1)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);

            if (item == null)
            {
                var product = await CatalogDataService.GetProductAsync(id);
                if (product != null)
                {
                    item = new CartItem()
                    {
                        ProductID = product.ProductID,
                        ProductName = product.ProductName ?? "",
                        Photo = product.Photo ?? "",
                        Unit = product.Unit ?? "",
                        Quantity = quantity,
                        SalePrice = product.Price
                    };
                    cart.Add(item);
                }
            }
            else
            {
                item.Quantity += quantity;
            }

            SaveCart(cart);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, cartCount = cart.Sum(c => c.Quantity) });
            }

            string referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
            {
                return Redirect(referer);
            }
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Cập nhật số lượng sản phẩm trong giỏ hàng
        /// </summary>
        public IActionResult Update(int id, int quantity)
        {
            if (quantity <= 0)
                return Remove(id);

            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                item.Quantity = quantity;
            }
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Xóa sản phẩm khỏi giỏ hàng
        /// </summary>
        public IActionResult Remove(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null)
            {
                cart.Remove(item);
            }
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        /// <summary>
        /// Xóa sạch giỏ hàng
        /// </summary>
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CART_SESSION_KEY);
            return RedirectToAction("Index");
        }

        #region Private Methods

        private List<CartItem> GetCart()
        {
            string? value = HttpContext.Session.GetString(CART_SESSION_KEY);
            if (string.IsNullOrEmpty(value))
                return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(value) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            string value = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString(CART_SESSION_KEY, value);
        }

        #endregion
    }
}
