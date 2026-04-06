using Microsoft.AspNetCore.Mvc;
using SV22T1020775.BusinessLayers;
using SV22T1020775.Models.Catalog;

namespace SV22T1020775.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 12;

        /// <summary>
        /// Danh sách sản phẩm (hỗ trợ tìm kiếm, lọc)
        /// </summary>
        public async Task<IActionResult> Index(ProductSearchInput input)
        {
            if (input.Page <= 0) input.Page = 1;
            input.PageSize = PAGE_SIZE;

            var result = await CatalogDataService.ListProductsAsync(input);

            // Fetch categories for sidebar
            var categoryResult = await CatalogDataService.ListCategoriesAsync(new SV22T1020775.Models.Common.PaginationSearchInput
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            });
            ViewBag.Categories = categoryResult.DataItems;
            
            // Re-pass search values for view state
            ViewBag.CategoryID = input.CategoryID;
            ViewBag.SearchValue = input.SearchValue;
            ViewBag.MinPrice = input.MinPrice;
            ViewBag.MaxPrice = input.MaxPrice;

            return View(result);
        }

        /// <summary>
        /// AJAX search for products
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            if (input.Page <= 0) input.Page = 1;
            input.PageSize = PAGE_SIZE;

            var result = await CatalogDataService.ListProductsAsync(input);

            ViewBag.CategoryID = input.CategoryID;
            ViewBag.SearchValue = input.SearchValue;
            ViewBag.MinPrice = input.MinPrice;
            ViewBag.MaxPrice = input.MaxPrice;

            return PartialView("_ProductList", result);
        }

        /// <summary>
        /// Chi tiết sản phẩm
        /// </summary>
        public async Task<IActionResult> Details(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index");

            var attributes = await CatalogDataService.ListAttributesAsync(id);
            var photos = await CatalogDataService.ListPhotosAsync(id);

            ViewBag.Attributes = attributes;
            ViewBag.Photos = photos;

            return View(product);
        }
    }
}
