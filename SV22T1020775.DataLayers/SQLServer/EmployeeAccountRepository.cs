using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020775.DataLayers.Interfaces;
using SV22T1020775.Models.Security;

namespace SV22T1020775.DataLayers.SQLServer
{
    /// <summary>
    /// Cài đặt các chức năng xử lý dữ liệu liên quan đến tài khoản nhân viên
    /// </summary>
    public class EmployeeAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối CSDL</param>
        public EmployeeAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Xác thực tài khoản của nhân viên dựa trên email và mật khẩu
        /// </summary>
        public async Task<UserAccount?> AuthenticationAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT CAST(EmployeeID AS NVARCHAR) AS UserId, 
                                  Email AS UserName, 
                                  FullName AS DisplayName, 
                                  Email, 
                                  Photo, 
                                  RoleNames
                           FROM Employees
                           WHERE Email = @userName AND Password = @password AND IsWorking = 1";

            return await connection.QueryFirstOrDefaultAsync<UserAccount>(sql, new { userName, password });
        }

        /// <summary>
        /// Thay đổi mật khẩu của nhân viên
        /// </summary>
        public async Task<bool> ChangePasswordAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Employees
                           SET Password = @password
                           WHERE Email = @userName";

            int rows = await connection.ExecuteAsync(sql, new { userName, password });
            return rows > 0;
        }
    }
}
