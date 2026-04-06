using System.Security.Cryptography;
using System.Text;

namespace SV22T1020775.BusinessLayers
{
    /// <summary>
    /// Các tiện ích liên quan đến bảo mật (mã hóa, băm mật khẩu, v.v.)
    /// </summary>
    public static class SecurityUtility
    {
        /// <summary>
        /// Mã hóa chuỗi văn bản bằng thuật toán MD5
        /// </summary>
        /// <param name="str"></param>
        /// <returns></returns>
        public static string ComputeMD5(string str)
        {
            if (string.IsNullOrEmpty(str))
                return string.Empty;

            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(str);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                // Chuyển mảng byte băm sang chuỗi hệ thập lục phân (hex)
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }
    }
}
