namespace SV22T1020775.Admin.AppCodes
{
    public class ApiResult
    {
        public ApiResult (int code, string mesage ="")
        {
            Code = code;
            Message = mesage;
        }
        /// <summary>
        /// ma thong bao ket qua (neu la 0 tu la loi hoac khong thanh cong)
        /// </summary>
        public int Code { get; set; }
        /// <summary>
        /// thong bao loi neu co
        /// </summary>
        public string Message { get; set; } = "";
    }
}
