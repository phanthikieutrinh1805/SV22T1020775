using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020775.DataLayers.Interfaces;
using SV22T1020775.Models.Catalog;
using SV22T1020775.Models.Common;

namespace SV22T1020775.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu cho bảng Products
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy danh sách sản phẩm có phân trang
        /// </summary>
        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(*)
                        FROM Products
                        WHERE (@SearchValue = '' OR ProductName LIKE @SearchValue)
AND (@CategoryID = 0 OR CategoryID = @CategoryID)
AND (@SupplierID = 0 OR SupplierID = @SupplierID)
AND (@MinPrice = 0 OR Price >= @MinPrice)
AND (@MaxPrice = 0 OR Price <= @MaxPrice)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(
                countSql,
                new
                {
                    SearchValue = $"%{input.SearchValue}%",
                    CategoryID = input.CategoryID,
                    SupplierID = input.SupplierID,
                    MinPrice = input.MinPrice,
                    MaxPrice = input.MaxPrice
                });

            if (result.RowCount == 0)
                return result;

            string dataSql = @"SELECT *,
                               (SELECT CategoryName FROM Categories WHERE CategoryID = Products.CategoryID) AS CategoryName,
                               (SELECT SupplierName FROM Suppliers WHERE SupplierID = Products.SupplierID) AS SupplierName
                       FROM Products
                       WHERE (@SearchValue = '' OR ProductName LIKE @SearchValue)
AND (@CategoryID = 0 OR CategoryID = @CategoryID)
AND (@SupplierID = 0 OR SupplierID = @SupplierID)
AND (@MinPrice = 0 OR Price >= @MinPrice)
AND (@MaxPrice = 0 OR Price <= @MaxPrice)
                       ORDER BY ProductName
                       OFFSET @Offset ROWS
                       FETCH NEXT @PageSize ROWS ONLY";

            var data = await connection.QueryAsync<Product>(
    dataSql,
    new
    {
        SearchValue = $"%{input.SearchValue}%",
        CategoryID = input.CategoryID,
        SupplierID = input.SupplierID,
        MinPrice = input.MinPrice,
        MaxPrice = input.MaxPrice,
        Offset = input.Offset,
        PageSize = input.PageSize
    });

            result.DataItems = data.ToList();

            return result;
        }

        /// <summary>
        /// Lấy thông tin một sản phẩm
        /// </summary>
        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *,
                           (SELECT CategoryName FROM Categories WHERE CategoryID = Products.CategoryID) AS CategoryName,
                           (SELECT SupplierName FROM Suppliers WHERE SupplierID = Products.SupplierID) AS SupplierName
                           FROM Products
                           WHERE ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<Product>(sql, new { productID });
        }

        /// <summary>
        /// Thêm sản phẩm
        /// </summary>
        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Products
                           (ProductName, ProductDescription, SupplierID, CategoryID, Unit, Price, Photo, IsSelling)
                           VALUES
                           (@ProductName, @ProductDescription, @SupplierID, @CategoryID, @Unit, @Price, @Photo, @IsSelling);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật sản phẩm
        /// </summary>
        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Products
                           SET ProductName = @ProductName,
                               ProductDescription = @ProductDescription,
                               SupplierID = @SupplierID,
                               CategoryID = @CategoryID,
                               Unit = @Unit,
                               Price = @Price,
                               Photo = @Photo,
                               IsSelling = @IsSelling
                           WHERE ProductID = @ProductID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa sản phẩm
        /// </summary>
        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Products
                           WHERE ProductID = @productID";

            int rows = await connection.ExecuteAsync(sql, new { productID });
            return rows > 0;
        }

        /// <summary>
        /// Kiểm tra sản phẩm có dữ liệu liên quan hay không
        /// </summary>
        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT COUNT(*)
                           FROM OrderDetails
                           WHERE ProductID = @productID";

            int count = await connection.ExecuteScalarAsync<int>(sql, new { productID });
            return count > 0;
        }

        // =============================
        // PRODUCT ATTRIBUTES
        // =============================

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductAttributes
                           WHERE ProductID = @productID
                           ORDER BY DisplayOrder";

            var data = await connection.QueryAsync<ProductAttribute>(sql, new { productID });
            return data.ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductAttributes
                           WHERE AttributeID = @attributeID";

            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(sql, new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO ProductAttributes
                           (ProductID, AttributeName, AttributeValue, DisplayOrder)
                           VALUES
                           (@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE ProductAttributes
                           SET AttributeName = @AttributeName,
                               AttributeValue = @AttributeValue,
                               DisplayOrder = @DisplayOrder
                           WHERE AttributeID = @AttributeID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM ProductAttributes
                           WHERE AttributeID = @attributeID";

            int rows = await connection.ExecuteAsync(sql, new { attributeID });
            return rows > 0;
        }

        // =============================
        // PRODUCT PHOTOS
        // =============================

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductPhotos
                           WHERE ProductID = @productID
                           ORDER BY DisplayOrder";

            var data = await connection.QueryAsync<ProductPhoto>(sql, new { productID });
            return data.ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT *
                           FROM ProductPhotos
                           WHERE PhotoID = @photoID";

            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(sql, new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO ProductPhotos
                           (ProductID, Photo, Description, DisplayOrder, IsHidden)
                           VALUES
                           (@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE ProductPhotos
                           SET Photo = @Photo,
                               Description = @Description,
                               DisplayOrder = @DisplayOrder,
                               IsHidden = @IsHidden
                           WHERE PhotoID = @PhotoID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM ProductPhotos
                           WHERE PhotoID = @photoID";

            int rows = await connection.ExecuteAsync(sql, new { photoID });
            return rows > 0;
        }
    }
}
