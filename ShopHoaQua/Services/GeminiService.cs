using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ShopHoaQua.Helpers;

namespace ShopHoaQua.Services
{
    public class TinNhanChat
    {
        /// <summary>"user" hoặc "model"</summary>
        public string Vai { get; set; }
        public string NoiDung { get; set; }
    }

    /// <summary>
    /// Gọi Google Gemini API (generateContent). Lấy API key miễn phí tại https://aistudio.google.com/apikey
    /// rồi dán vào Web.config: Gemini_ApiKey. Tên model chính đặt ở Gemini_Model.
    /// Model chính quá tải (503), hết lượt (429), không còn (404) hoặc trả lời quá lâu
    /// thì tự chuyển sang model dự phòng để khách không phải chờ / thấy lỗi.
    /// </summary>
    public static class GeminiService
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };

        /// <summary>Thời gian chờ tối đa cho mỗi model.</summary>
        private static readonly TimeSpan CHO_MOI_MODEL = TimeSpan.FromSeconds(15);

        /// <summary>Model dự phòng: bản Lite nhẹ, ít bị quá tải.</summary>
        private static readonly string[] MODEL_DU_PHONG = { "gemini-flash-lite-latest", "gemini-flash-latest" };

        /// <summary>Model vừa lỗi/quá tải -> tạm bỏ qua tới thời điểm này để câu hỏi sau không phải chờ lại.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> TamBoQua
            = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>();
        private static readonly TimeSpan THOI_GIAN_BO_QUA = TimeSpan.FromMinutes(5);

        public static async Task<string> HoiAsync(string chiDanHeThong, IList<TinNhanChat> hoiThoai)
        {
            var tatCa = new[] { CauHinh.GeminiModel }.Concat(MODEL_DU_PHONG).Distinct().ToList();
            DateTime den;
            var dsModel = tatCa.Where(m => !TamBoQua.TryGetValue(m, out den) || den < DateTime.Now).ToList();
            if (dsModel.Count == 0) dsModel = tatCa; // tất cả đều đang bị đánh dấu -> thử lại từ đầu
            Exception loiCuoi = null;

            foreach (var model in dsModel)
            {
                try
                {
                    var kq = await GoiAsync(model, chiDanHeThong, hoiThoai).ConfigureAwait(false);
                    DateTime bo;
                    TamBoQua.TryRemove(model, out bo);
                    return kq;
                }
                catch (HttpRequestException ex) when (NenThuModelKhac(ex))
                {
                    loiCuoi = ex;
                    TamBoQua[model] = DateTime.Now.Add(THOI_GIAN_BO_QUA);
                    System.Diagnostics.Trace.TraceWarning($"Gemini {model}: {ex.Message} -> thử model khác");
                }
                catch (TaskCanceledException ex)
                {
                    loiCuoi = new TimeoutException($"Gemini {model} trả lời quá {CHO_MOI_MODEL.TotalSeconds:0} giây.", ex);
                    TamBoQua[model] = DateTime.Now.Add(THOI_GIAN_BO_QUA);
                    System.Diagnostics.Trace.TraceWarning(loiCuoi.Message + " -> thử model khác");
                }
            }
            throw loiCuoi ?? new Exception("Không gọi được Gemini.");
        }

        private static bool NenThuModelKhac(HttpRequestException ex)
        {
            if (!ex.Data.Contains("status")) return true; // lỗi mạng
            var ma = (int)ex.Data["status"];
            return ma == 404 || ma == 429 || ma >= 500;
        }

        private static async Task<string> GoiAsync(string model, string chiDanHeThong, IList<TinNhanChat> hoiThoai)
        {
            var url = "https://generativelanguage.googleapis.com/v1beta/models/" + Uri.EscapeDataString(model) + ":generateContent";

            var body = new
            {
                system_instruction = new { parts = new[] { new { text = chiDanHeThong } } },
                contents = hoiThoai.Select(t => new
                {
                    role = t.Vai == "model" ? "model" : "user",
                    parts = new[] { new { text = t.NoiDung } }
                }).ToArray(),
                generationConfig = new { temperature = 0.6, maxOutputTokens = 1024 }
            };

            using (var huy = new CancellationTokenSource(CHO_MOI_MODEL))
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                req.Headers.Add("x-goog-api-key", CauHinh.GeminiApiKey);
                req.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");

                using (var res = await Http.SendAsync(req, huy.Token).ConfigureAwait(false))
                {
                    var json = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!res.IsSuccessStatusCode)
                    {
                        string thongBao = json;
                        try { thongBao = JObject.Parse(json)["error"]?["message"]?.ToString() ?? json; } catch { }
                        var ex = new HttpRequestException($"Gemini HTTP {(int)res.StatusCode}: {thongBao}");
                        ex.Data["status"] = (int)res.StatusCode;
                        throw ex;
                    }

                    var goc = JObject.Parse(json);
                    var parts = goc["candidates"]?[0]?["content"]?["parts"] as JArray;
                    if (parts == null) return null;
                    // Bỏ phần "suy nghĩ" (thought) nếu model có trả về, chỉ lấy câu trả lời
                    return string.Concat(parts.Where(p => p["thought"]?.Value<bool>() != true)
                                              .Select(p => p["text"]?.ToString() ?? "")).Trim();
                }
            }
        }
    }
}
