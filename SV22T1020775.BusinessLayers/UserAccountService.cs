using SV22T1020775.DataLayers.Interfaces;
using SV22T1020775.DataLayers.SQLServer;
using SV22T1020775.Models.Security;

namespace SV22T1020775.BusinessLayers
{
    /// <summary>
    /// Cung cấp các chức năng liên quan đến tài khoản người dùng
    /// (xác thực, đổi mật khẩu, v.v.)
    /// </summary>
    public static class UserAccountService
    {
        private static readonly IUserAccountRepository customerDB;
        private static readonly IUserAccountRepository employeeDB;

        /// <summary>
        /// Constructor
        /// </summary>
        static UserAccountService()
        {
            customerDB = new CustomerAccountRepository(Configuration.ConnectionString);
            employeeDB = new EmployeeAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Xác thực tài khoản của khách hàng
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public static async Task<UserAccount?> AuthorizeCustomerAsync(string userName, string password)
        {
            return await customerDB.AuthenticationAsync(userName, password);
        }

        /// <summary>
        /// Xác thực tài khoản của nhân viên
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        public static async Task<UserAccount?> AuthorizeEmployeeAsync(string userName, string password)
        {
            return await employeeDB.AuthenticationAsync(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu cho khách hàng
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="newPassword"></param>
        /// <returns></returns>
        public static async Task<bool> ChangeCustomerPasswordAsync(string userName, string newPassword)
        {
            return await customerDB.ChangePasswordAsync(userName, newPassword);
        }

        /// <summary>
        /// Đổi mật khẩu cho nhân viên
        /// </summary>
        /// <param name="userName"></param>
        /// <param name="newPassword"></param>
        /// <returns></returns>
        public static async Task<bool> ChangeEmployeePasswordAsync(string userName, string newPassword)
        {
            return await employeeDB.ChangePasswordAsync(userName, newPassword);
        }
    }
}
