using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Models.Catalog;
using SV22T1020775.Models.Common;

namespace SV22T1020775.Admin.Controllers
{
    [Authorize(Roles = WebUserRoles.Administrator + "," + WebUserRoles.DataManager + "," + WebUserRoles.Sales)]
    public class ProductController : Controller
    {
        private const int PAGESIZE = 10;
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        // Trang chính
        public async Task<IActionResult> Index()
        {
            ViewBag.Title = "Quản lý mặt hàng";

            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);

            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                };
            }

            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = 100, // Show all or a large list
                });
            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = 100, // Show all or a large list
                });

            return View(input);
        }

        // Tìm kiếm
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);

            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);

            return View(result);
        }

        // Thêm
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Thêm mặt hàng";

            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 100 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 100 });

            return View("Edit", new Product());
        }

        // Sửa
        public async Task<IActionResult> Edit(int id)
        {
            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Cập nhật mặt hàng";

            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 100 });

            ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput() { Page = 1, PageSize = 100 });

            return View(data);
        }

        // Lưu
        [HttpPost]
        public async Task<IActionResult> Save(Product data, IFormFile? uploadPhoto)
        {
            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Vui lòng nhập tên mặt hàng");
            if (data.CategoryID == 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");
            if (data.SupplierID == 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");
            if (string.IsNullOrWhiteSpace(data.Unit))
                ModelState.AddModelError(nameof(data.Unit), "Vui lòng nhập đơn vị tính");
            if (data.Price <= 0)
                ModelState.AddModelError(nameof(data.Price), "Vui lòng nhập giá bán lớn hơn 0");

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput() { Page = 1, PageSize = 100 });
                ViewBag.Suppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput() { Page = 1, PageSize = 100 });
                return View("Edit", data);
            }

            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string filePath = Path.Combine(ApplicationContext.WWWRootPath, @"images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            if (data.ProductID == 0)
            {
                int id = await CatalogDataService.AddProductAsync(data);
                return RedirectToAction("Edit", new { id = id });
            }
            else
            {
                await CatalogDataService.UpdateProductAsync(data);
                return RedirectToAction("Index");
            }
        }

        // Xóa
        public async Task<IActionResult> Delete(int id)
        {
            var data = await CatalogDataService.GetProductAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa mặt hàng";
            ViewBag.CanDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(Product data)
        {
            var product = await CatalogDataService.GetProductAsync(data.ProductID);
            if (product == null)
                return RedirectToAction("Index");

            bool deleted = await CatalogDataService.DeleteProductAsync(data.ProductID);
            if (deleted)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa mặt hàng";
            ViewBag.CanDelete = false;
            ModelState.AddModelError(string.Empty, "Mặt hàng này đang có dữ liệu liên quan nên không thể xóa.");
            return View(product);
        }

        // --- QUẢN LÝ ẢNH ---
        public async Task<IActionResult> Photo(int id, string method, long photoId = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null) return RedirectToAction("Index");

            switch (method)
            {
                case "add":
                    ViewBag.Title = "Bổ sung ảnh cho mặt hàng";
                    ViewBag.ProductId = id;
                    return View("EditPhoto", new ProductPhoto() { ProductID = id });
                case "edit":
                    ViewBag.Title = "Cập nhật ảnh của mặt hàng";
                    var photo = await CatalogDataService.GetPhotoAsync(photoId);
                    if (photo == null) return RedirectToAction("Edit", new { id = id });
                    ViewBag.ProductId = id;
                    return View("EditPhoto", photo);
                case "delete":
                    await CatalogDataService.DeletePhotoAsync(photoId);
                    return RedirectToAction("Edit", new { id = id });
                default:
                    return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            if (data.ProductID == 0)
                return RedirectToAction("Index");

            if (data.PhotoID == 0 && uploadPhoto == null && string.IsNullOrWhiteSpace(data.Photo))
                ModelState.AddModelError(nameof(data.Photo), "Vui lòng chọn ảnh cần tải lên");
            if (data.DisplayOrder < 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị không hợp lệ");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.PhotoID == 0 ? "Bổ sung ảnh cho mặt hàng" : "Cập nhật ảnh của mặt hàng";
                ViewBag.ProductId = data.ProductID;
                return View("EditPhoto", data);
            }

            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string filePath = Path.Combine(ApplicationContext.WWWRootPath, @"images/products", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        // --- QUẢN LÝ THUỘC TÍNH ---
        public async Task<IActionResult> Attribute(int id, string method, long attributeId = 0)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null) return RedirectToAction("Index");

            switch (method)
            {
                case "add":
                    ViewBag.Title = "Bổ sung thuộc tính cho mặt hàng";
                    ViewBag.ProductId = id;
                    return View("EditAttribute", new ProductAttribute() { ProductID = id });
                case "edit":
                    ViewBag.Title = "Cập nhật thuộc tính của mặt hàng";
                    var attr = await CatalogDataService.GetAttributeAsync(attributeId);
                    if (attr == null) return RedirectToAction("Edit", new { id = id });
                    ViewBag.ProductId = id;
                    return View("EditAttribute", attr);
                case "delete":
                    await CatalogDataService.DeleteAttributeAsync(attributeId);
                    return RedirectToAction("Edit", new { id = id });
                default:
                    return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (data.ProductID == 0)
                return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Vui lòng nhập tên thuộc tính");
            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Vui lòng nhập giá trị thuộc tính");
            if (data.DisplayOrder < 0)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị không hợp lệ");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính cho mặt hàng" : "Cập nhật thuộc tính của mặt hàng";
                ViewBag.ProductId = data.ProductID;
                return View("EditAttribute", data);
            }

            if (data.AttributeID == 0)
                await CatalogDataService.AddAttributeAsync(data);
            else
                await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }
    }
}
