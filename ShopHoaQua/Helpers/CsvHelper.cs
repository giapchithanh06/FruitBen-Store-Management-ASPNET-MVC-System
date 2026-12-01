using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ShopHoaQua.Helpers
{
    /// <summary>
    /// Tạo file CSV mở thẳng bằng Excel, đúng tiếng Việt trên mọi máy:
    /// dùng ký tự TAB phân cách cột + mã hoá UTF-16 có BOM (định dạng "Unicode Text" của Excel),
    /// nên không phụ thuộc máy cài Excel tiếng Việt (dấu ;) hay tiếng Anh (dấu ,).
    /// </summary>
    public class CsvHelper
    {
        private const char PHAN_CACH = '\t';
        private readonly StringBuilder _sb = new StringBuilder();

        public CsvHelper(params string[] tieuDe)
        {
            Dong(tieuDe.Cast<object>().ToArray());
        }

        public void Dong(params object[] o)
        {
            _sb.Append(string.Join(PHAN_CACH.ToString(), o.Select(Ghi))).Append("\r\n");
        }

        private static string Ghi(object v)
        {
            if (v == null) return "";
            bool laSo = v is decimal || v is int || v is double || v is long;
            string s;
            if (v is decimal d) s = d.ToString("0", CultureInfo.InvariantCulture);
            else if (v is double db) s = db.ToString("0.##", CultureInfo.InvariantCulture);
            else s = Convert.ToString(v, CultureInfo.InvariantCulture);

            // Chống "CSV injection": ô chữ bắt đầu bằng = + - @ có thể bị Excel hiểu là công thức
            if (!laSo && s.Length > 0 && "=+-@".IndexOf(s[0]) >= 0) s = "'" + s;

            if (s.IndexOfAny(new[] { PHAN_CACH, '"', '\r', '\n' }) >= 0)
                s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        public byte[] ToBytes()
        {
            var enc = new UnicodeEncoding(false, true); // UTF-16 little-endian + BOM
            return enc.GetPreamble().Concat(enc.GetBytes(_sb.ToString())).ToArray();
        }
    }
}
