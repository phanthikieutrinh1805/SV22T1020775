using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Models.Catalog;
using SV22T1020775.Admin.AppCodes;
using SV22T1020775.Models.Sales;
using SV22T1020775.Admin;
using SV22T1020775.Models.Common;
using SV22T1020775.Models.Partner;

namespace SV22T1020775.Admin.Controllers
{

    /// <summary>
    /// Các chức năng liên quan đến nghiệp vụ bán hàng
    /// </summary>
    [Authorize(Roles = WebUserRoles.Sales + "," + WebUserRoles.Administrator)]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearchInput";

        private static bool CanAccept(OrderStatusEnum status) => status == OrderStatusEnum.New;
        private static bool CanReject(OrderStatusEnum status) => status == OrderStatusEnum.New;
        private static bool CanCancel(OrderStatusEnum status) => status == OrderStatusEnum.New || status == OrderStatusEnum.Accepted;
        private static bool CanShip(OrderStatusEnum status) => status == OrderStatusEnum.Accepted;
        private static bool CanFinish(OrderStatusEnum status) => status == OrderStatusEnum.Shipping;
        private static bool CanDelete(OrderStatusEnum status) => status == OrderStatusEnum.Cancelled || status == OrderStatusEnum.Rejected;

        private void PopulateOrderActionFlags(OrderViewInfo order)
        {
            ViewBag.CanAccept = CanAccept(order.Status);
            ViewBag.CanReject = CanReject(order.Status);
            ViewBag.CanCancel = CanCancel(order.Status);
            ViewBag.CanShip = CanShip(order.Status);
            ViewBag.CanFinish = CanFinish(order.Status);
            ViewBag.CanDelete = CanDelete(order.Status);
        }

        private async Task LoadOrderLookupDataAsync()
        {
            ViewBag.OrderStatuses = SelectListHelper.OrderStatus();
            var customerResult = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            });
            ViewBag.Customers = customerResult.DataItems;
        }

        // tim kiem
        /// <summary>
        /// Giao diện nhập đầu vào tìm kiếm đơn hàng và hiển thị kết quà tìm kiếm
        /// </summary>
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Quản lý đơn hàng";
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH) ?? new OrderSearchInput()
            {
                Page = 1,
                PageSize = ApplicationContext.PageSize,
                SearchValue = string.Empty
            };
            await LoadOrderLookupDataAsync();
            return View(input);
        }

        /// <summary>
        /// Tìm kiếm đơn hàng theo từ khóa.
        /// </summary>
        /// <param name="keyword">Từ khóa tìm kiếm (mã đơn, tên khách hàng,...).</param>
        public async Task<IActionResult> Search([FromQuery] OrderSearchInput input)
        {
            if (input.Page <= 0)
                input.Page = 1;
            if (input.PageSize <= 0)
                input.PageSize = ApplicationContext.PageSize;

            ApplicationContext.SetSessionData(ORDER_SEARCH, input);
            var result = await SalesDataService.ListOrdersAsync(input);
            return View(result);
        }

        /// <summary>
        /// Hiển thị chi tiết một đơn hàng và các chức năng xử lý khác
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xem chi tiết.</param>
        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết đơn hàng";
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(order);
            ViewBag.Details = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }
        #region tao don hang
        private const string PRODUCT_SEARCH = "SearchProductToSale";
        /// <summary>
        /// Giao diện cung cấp các chức năng nghiệp vụ lập đơn hàng mới.
        /// </summary>
        public async Task<IActionResult> Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 10
                };
            }

            // Lấy danh sách khách hàng để chọn (Tạm thời lấy 100 khách hàng đầu tiên)
            await LoadOrderLookupDataAsync();

            return View(input);
        }

        // tim kiem mat hang de ban

        public async Task<IActionResult> SearchProduct(ProductSearchInput input) { 
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }
        public IActionResult ShowCart(){
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        /// <summary>
        /// Hiển thị trang xác nhận xóa đơn hàng.
        /// </summary>
        /// <param name="id">Mã đơn hàng cần xóa.</param>
        public async Task<IActionResult> Delete(int id)
        {
            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(data);
            ViewBag.OrderId = id;
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, IFormCollection _)
        {
            await SalesDataService.DeleteOrderAsync(id);
            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        public async Task<IActionResult> AddToCart(int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));
            
            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            if(!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này ngưng bán"));

            var data = new OrderDetailViewInfo()
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? string.Empty,
                Quantity = quantity,
                SalePrice = salePrice
            };
            ShoppingCartService.AddItemToCart(data);

            return Json(new ApiResult(1));
        }

        public IActionResult RemoveFromCart(int id)
        {
            ShoppingCartService.RemoveCartItem(id);
            return Json(new ApiResult(1));
        }

        public IActionResult ClearCart()
        {
            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1));
        }
        public async Task<IActionResult> CreateOrder(int customerID, string province, string address)
        {
            if (customerID <= 0)
                return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));
            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành giao hàng"));
            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            var cart = ShoppingCartService.GetShoppingCart();
            if(cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống"));

            var order = new Order()
            {
                CustomerID = customerID,
                DeliveryProvince = province,
                DeliveryAddress = address,
                OrderTime = DateTime.Now,
                Status = OrderStatusEnum.New
            };
            int orderID = await SalesDataService.AddOrderAsync(order);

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

            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1, orderID.ToString()));
        }



        /// <summary>
        /// Cập nhật thông tin (số lượng, giá bán) của một mặt hàng
        /// trong giỏ hàng hoặc trong một đơn hàng
        /// </summary>
        /// <param name="id"> bằng 0: cập nhật giỏ hàng, 
        /// khác 0: cập nhật cho đơn hàng có mã id.</param>
        /// <param name="productId">Mã sản phẩm cần chỉnh sửa số lượng hoặc giá bán.</param>
        public IActionResult EditCartItem(int productId =0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }
        [HttpPost]
        public IActionResult UpdateCartItem(int ProductID, int Quantity, decimal SalePrice)
        {
            ShoppingCartService.UpdateCartItem(ProductID, Quantity, SalePrice);
            return Json(new ApiResult(1));
        }
        


        /// <summary>
        /// Xóa một sản phẩm khỏi giỏ hàng hoặc đơn hàng.
        /// </summary>
        /// <param name="id">0: xóa khỏi giỏ hàng, 
        /// khác 0: xóa khỏi cho đơn hàng có mã id.</param></param>
        /// <param name="productId">Mã sản phẩm cần xóa.</param>
        public IActionResult DeleteCartItem(int id, int productId)
        {
            if(Request.Method == "POST")
            {
                ShoppingCartService.RemoveCartItem(productId);
                return Json(new ApiResult(1));
            }
            var data = ShoppingCartService.GetCartItem(productId);
            return View(data);
        }

        #endregion

        #region xu ly don hang
        /// <summary>
        /// Duyệt đơn hàng (cập nhật trạng thái thành "Đã duyệt").
        /// </summary>
        /// <param name="id">Mã đơn hàng cần chấp nhận.</param>
        public async Task<IActionResult> Accept(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(order);
            ViewBag.OrderId = id;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Accept(int id, IFormCollection _)
        {
            var user = User.GetUserData();
            if (!int.TryParse(user?.UserId, out int employeeID))
                return RedirectToAction(nameof(Detail), new { id });

            await SalesDataService.AcceptOrderAsync(id, employeeID);
            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Đang giao".
        /// </summary>
        /// <param name="id">Mã đơn hàng đang giao.</param>
        public async Task<IActionResult> Shipping(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(order);
            var shipperResult = await PartnerDataService.ListShippersAsync(new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            });
            ViewBag.OrderId = id;
            ViewBag.Shippers = shipperResult.DataItems;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            if (shipperID > 0)
                await SalesDataService.ShipOrderAsync(id, shipperID);

            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Hoàn thành".
        /// </summary>
        /// <param name="id">Mã đơn hàng hoàn thành.</param>
        public async Task<IActionResult> Finish(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(order);
            ViewBag.OrderId = id;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Finish(int id, IFormCollection _)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Từ chối".
        /// </summary>
        /// <param name="id">Mã đơn hàng cần từ chối.</param>
        public async Task<IActionResult> Reject(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(order);
            ViewBag.OrderId = id;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id, IFormCollection _)
        {
            var user = User.GetUserData();
            if (!int.TryParse(user?.UserId, out int employeeID))
                return RedirectToAction(nameof(Detail), new { id });

            await SalesDataService.RejectOrderAsync(id, employeeID);
            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng thành "Hủy".
        /// </summary>
        /// <param name="id">Mã đơn hàng cần hủy.</param>
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction(nameof(Index));

            PopulateOrderActionFlags(order);
            ViewBag.OrderId = id;
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id, IFormCollection _)
        {
            await SalesDataService.CancelOrderAsync(id);
            return RedirectToAction(nameof(Detail), new { id });
        }
        #endregion
    }
}


