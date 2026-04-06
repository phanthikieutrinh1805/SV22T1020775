using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Models.Sales;
using SV22T1020775.Shop.Models;

namespace SV22T1020775.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string CART_SESSION_KEY = "MyCart";

        /// <summary>
        /// Danh sách đơn hàng của khách hàng (Lịch sử mua hàng)
        /// </summary>
        public async Task<IActionResult> Index(OrderSearchInput input)
        {
            int customerID = int.Parse(User.FindFirstValue(ClaimTypes.Name) ?? "0");
            input.CustomerID = customerID;
            input.PageSize = 10;

            var result = await SalesDataService.ListOrdersAsync(input);
            return View(result);
        }

        /// <summary>
        /// Chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Details(int id)
        {
            int customerID = int.Parse(User.FindFirstValue(ClaimTypes.Name) ?? "0");
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != customerID)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = details;

            return View(order);
        }

        /// <summary>
        /// Giao diện thanh toán và đặt hàng
        /// </summary>
        public IActionResult CheckOut()
        {
            var cart = GetCart();
            if (cart.Count == 0)
                return RedirectToAction("Index", "Cart");

            return View(cart);
        }

        /// <summary>
        /// Thực hiện đặt hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> PlaceOrder(string deliveryProvince, string deliveryAddress, string deliveryName, string deliveryPhone)
        {
            var cart = GetCart();
            if (cart.Count == 0)
                return RedirectToAction("Index", "Cart");
            
            deliveryName = (deliveryName ?? "").Trim();
            deliveryPhone = (deliveryPhone ?? "").Trim();
            deliveryProvince = (deliveryProvince ?? "").Trim();
            deliveryAddress = (deliveryAddress ?? "").Trim();

            if (string.IsNullOrEmpty(deliveryProvince) || string.IsNullOrEmpty(deliveryAddress) || string.IsNullOrEmpty(deliveryName) || string.IsNullOrEmpty(deliveryPhone))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin giao hàng.");
                return View("CheckOut", cart);
            }

            int customerID = int.Parse(User.FindFirstValue(ClaimTypes.Name) ?? "0");

            // 1. Tạo đơn hàng (Chỉ lưu Header của đơn hàng)
            // Lưu ý: Tạm thời chỉ lưu province và address vì database chưa được cập nhật DeliveryName/DeliveryPhone.
            // Thông tin người nhận tùy chỉnh vẫn có thể được hiển thị dựa trên hồ sơ khách hàng.
            int orderID = await SalesDataService.AddOrderAsync(customerID, deliveryProvince, deliveryAddress);

            if (orderID > 0)
            {
                // 2. Lưu chi tiết đơn hàng (Từ giỏ hàng chuyển sang)
                foreach (var item in cart)
                {
                    await SalesDataService.AddDetailAsync(new OrderDetail()
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    });
                }

                // 3. Xóa giỏ hàng sau khi đặt thành công
                HttpContext.Session.Remove(CART_SESSION_KEY);

                return RedirectToAction("Details", new { id = orderID });
            }

            ModelState.AddModelError("Error", "Có lỗi xảy ra trong quá trình đặt hàng. Vui lòng thử lại sau.");
            return View("CheckOut", cart);
        }

        [HttpPost]
        public async Task<IActionResult> CancelOrder(int id)
        {
            int customerID = int.Parse(User.FindFirstValue(ClaimTypes.Name) ?? "0");
            var order = await SalesDataService.GetOrderAsync(id);

            if (order == null || order.CustomerID != customerID)
                return RedirectToAction("Index");

            if (order.Status == OrderStatusEnum.New || order.Status == OrderStatusEnum.Accepted)
            {
                bool result = await SalesDataService.CancelOrderAsync(id);
                if (result)
                {
                    TempData["SuccessMessage"] = "Đã gửi tín hiệu hủy đơn hàng thành công trên hệ thống.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Không thể hủy đơn hàng này vào lúc này. Vui lòng liên hệ CSKH.";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Đơn hàng đang trên đường đi lưu lạc hoặc đã xử lý, không thể thu hồi!";
            }

            return RedirectToAction("Details", new { id = id });
        }

        #region Private Methods

        private List<CartItem> GetCart()
        {
            string? value = HttpContext.Session.GetString(CART_SESSION_KEY);
            if (string.IsNullOrEmpty(value))
                return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(value) ?? new List<CartItem>();
        }

        #endregion
    }
}
