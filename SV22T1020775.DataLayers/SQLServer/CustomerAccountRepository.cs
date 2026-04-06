using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020775.DataLayers.Interfaces;
using SV22T1020775.Models.Security;

namespace SV22T1020775.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu liên quan đến tài khoản khách hàng
    /// </summary>
    public class CustomerAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL</param>
        public CustomerAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Xác thực tài khoản khách hàng dựa trên email và mật khẩu
        /// </summary>
        public async Task<UserAccount?> AuthenticationAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CAST(CustomerID AS NVARCHAR) AS UserId, 
                                  Email AS UserName, 
                                  CustomerName AS DisplayName, 
                                  Email, 
                                  '' AS Photo, 
                                  'customer' AS RoleNames
                           FROM Customers
                           WHERE Email = @userName AND Password = @password AND IsLocked = 0";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        /// <summary>
        /// Thay đổi mật khẩu của khách hàng
        /// </summary>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Customers
                           SET Password = @password
                           WHERE Email = @userName";

            int rows = await connection.ExecuteAsync(sql, new { userName, password });
            return rows > 0;
        }
    }
}
