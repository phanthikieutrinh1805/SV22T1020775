using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020775.DataLayers.Interfaces;
using SV22T1020775.Models.Common;
using SV22T1020775.Models.Sales;

namespace SV22T1020775.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu cho bảng Orders
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL</param>
        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tìm kiếm và lấy danh sách đơn hàng có phân trang
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string whereCondition = @"(@CustomerID = 0 OR o.CustomerID = @CustomerID)
                                AND (@Status = 0 OR o.Status = @Status)
                                AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                                AND (@DateTo IS NULL OR o.OrderTime < DATEADD(DAY, 1, @DateTo))
                                AND (@SearchValue = N'' OR c.CustomerName LIKE @SearchPattern
                                                     OR c.ContactName LIKE @SearchPattern
                                                     OR c.Phone LIKE @SearchPattern
                                                     OR CAST(o.OrderID AS NVARCHAR(50)) LIKE @SearchPattern)";

            string countSql = $@"SELECT COUNT(*)
                                 FROM Orders o
                                 LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                                 WHERE {whereCondition}";

            result.RowCount = await connection.ExecuteScalarAsync<int>(
                countSql,
                new
                {
                    CustomerID = input.CustomerID,
                    Status = (int)input.Status,
                    DateFrom = input.DateFrom,
                    DateTo = input.DateTo,
                    SearchValue = input.SearchValue ?? string.Empty,
                    SearchPattern = $"%{input.SearchValue?.Trim() ?? string.Empty}%"
                });

            if (result.RowCount == 0)
                return result;

            string dataSql = $@"SELECT o.*,
                                       c.CustomerName,
                                       c.ContactName AS CustomerContactName,
                                       c.Email AS CustomerEmail,
                                       c.Phone AS CustomerPhone,
                                       c.Address AS CustomerAddress,
                                       e.FullName AS EmployeeName,
                                       s.ShipperName,
                                       s.Phone AS ShipperPhone,
                                       (SELECT SUM(Quantity * SalePrice) FROM OrderDetails WHERE OrderID = o.OrderID) AS TotalValue
                                FROM Orders o
                                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                                WHERE {whereCondition}
                                ORDER BY o.OrderTime DESC
                                OFFSET @Offset ROWS
                                FETCH NEXT @PageSize ROWS ONLY";

            var data = await connection.QueryAsync<OrderViewInfo>(
                dataSql,
                new
                {
                    CustomerID = input.CustomerID,
                    Status = (int)input.Status,
                    DateFrom = input.DateFrom,
                    DateTo = input.DateTo,
                    SearchValue = input.SearchValue ?? string.Empty,
                    SearchPattern = $"%{input.SearchValue?.Trim() ?? string.Empty}%",
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

            result.DataItems = data.ToList();
            return result;
        }

        /// <summary>
        /// Lấy thông tin một đơn hàng theo ID
        /// </summary>
        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT o.*,
                                  c.CustomerName,
                                  c.ContactName AS CustomerContactName,
                                  c.Email AS CustomerEmail,
                                  c.Phone AS CustomerPhone,
                                  c.Address AS CustomerAddress,
                                  e.FullName AS EmployeeName,
                                  s.ShipperName,
                                  s.Phone AS ShipperPhone,
                                  (SELECT SUM(Quantity * SalePrice) FROM OrderDetails WHERE OrderID = o.OrderID) AS TotalValue
                           FROM Orders o
                           LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                           LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                           LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                           WHERE o.OrderID = @orderID";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(sql, new { orderID });
        }

        /// <summary>
        /// Thêm đơn hàng mới
        /// </summary>
        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Orders
                           (CustomerID, EmployeeID, OrderTime, DeliveryProvince, Status, DeliveryAddress)
                           VALUES
                           (@CustomerID, @EmployeeID, @OrderTime, @DeliveryProvince, @Status, @DeliveryAddress);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật thông tin đơn hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Orders
                           SET CustomerID = @CustomerID,
                               EmployeeID = @EmployeeID,
                               OrderTime = @OrderTime,
                               DeliveryProvince = @DeliveryProvince,
                               Status = @Status,
                               AcceptTime = @AcceptTime,
                               ShipperID = @ShipperID,
                               ShippedTime = @ShippedTime,
                               FinishedTime = @FinishedTime,
                               DeliveryAddress = @DeliveryAddress
                           WHERE OrderID = @OrderID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                string deleteDetailsSql = @"DELETE FROM OrderDetails
                                            WHERE OrderID = @orderID";
                await connection.ExecuteAsync(deleteDetailsSql, new { orderID }, transaction);

                string deleteOrderSql = @"DELETE FROM Orders
                                          WHERE OrderID = @orderID";
                int rows = await connection.ExecuteAsync(deleteOrderSql, new { orderID }, transaction);

                transaction.Commit();
                return rows > 0;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Lấy danh sách mặt hàng trong đơn hàng
        /// </summary>
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT d.*,
                                  p.ProductName,
                                  p.Unit,
                                  p.Photo
                           FROM OrderDetails d
                           INNER JOIN Products p ON d.ProductID = p.ProductID
                           WHERE OrderID = @orderID";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(sql, new { orderID });
            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin chi tiết một mặt hàng trong đơn hàng
        /// </summary>
        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT d.*,
                                  p.ProductName,
                                  p.Unit,
                                  p.Photo
                           FROM OrderDetails d
                           INNER JOIN Products p ON d.ProductID = p.ProductID
                           WHERE d.OrderID = @orderID AND d.ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                sql,
                new { orderID, productID });
        }

        /// <summary>
        /// Thêm mặt hàng vào đơn hàng
        /// </summary>
        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO OrderDetails
                           (OrderID, ProductID, Quantity, SalePrice)
                           VALUES
                           (@OrderID, @ProductID, @Quantity, @SalePrice)";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Cập nhật số lượng và giá bán của mặt hàng trong đơn hàng
        /// </summary>
        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE OrderDetails
                           SET Quantity = @Quantity,
                               SalePrice = @SalePrice
                           WHERE OrderID = @OrderID AND ProductID = @ProductID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa một mặt hàng khỏi đơn hàng
        /// </summary>
        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM OrderDetails
                           WHERE OrderID = @orderID AND ProductID = @productID";

            int rows = await connection.ExecuteAsync(sql, new { orderID, productID });
            return rows > 0;
        }
    }
}
