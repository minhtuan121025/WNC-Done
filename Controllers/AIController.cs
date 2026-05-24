using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Caching;
using System.Web.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PhoneShop.Data;
using PhoneShop.Models;

namespace PhoneShop.Controllers
{
    public class AIController : Controller
    {
        private const string ProductCacheKey = "AI_ProductList";
        private const int CacheMinutes = 5;

        // Groq free models (fallback theo thứ tự)
        private static readonly string[] GROQ_MODELS = new[]
        {
            "llama-3.1-8b-instant",
            "llama3-8b-8192",
            "gemma2-9b-it"
        };

        private const string GROQ_API_URL = "https://api.groq.com/openai/v1/chat/completions";

        public ActionResult Chatbot() => View();
        public ActionResult SmartSearch() => View();

        // POST: /AI/Chat
        [HttpPost]
        public JsonResult Chat(string message, string history)
        {
            if (string.IsNullOrWhiteSpace(message))
                return Json(new { success = false, reply = "Vui lòng nhập câu hỏi." });

            try
            {
                var productInfo = GetCachedProductInfo();

                var systemPrompt =
                    "Bạn là trợ lý tư vấn điện thoại của PhoneShop. " +
                    "Nhiệm vụ: giúp khách chọn điện thoại phù hợp nhu cầu và ngân sách. " +
                    "Trả lời tiếng Việt, thân thiện, ngắn gọn (tối đa 4 câu).\n\n" +
                    "Danh sách sản phẩm hiện có:\n" + productInfo;

                var messages = new List<object>();
                messages.Add(new { role = "system", content = systemPrompt });

                if (!string.IsNullOrEmpty(history))
                {
                    try
                    {
                        foreach (var h in JArray.Parse(history))
                            messages.Add(new
                            {
                                role = h["role"]?.ToString(),
                                content = h["content"]?.ToString()
                            });
                    }
                    catch { }
                }
                messages.Add(new { role = "user", content = message });

                var reply = CallGroqWithFallback(messages);
                return Json(new { success = true, reply });
            }
            catch (Exception ex)
            {
                LogError("Chat", ex);
                return Json(new { success = false, reply = "AI tạm thời không khả dụng. Vui lòng thử lại sau." });
            }
        }

        // POST: /AI/SmartSearchApi
        [HttpPost]
        public JsonResult SmartSearchApi(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return Json(new { success = false, products = new object[0] });

            try
            {
                var productInfo = GetCachedProductInfo();
                var products = GetCachedProducts();

                var prompt =
                    $"Người dùng tìm: \"{query}\"\n\n" +
                    $"Danh sách sản phẩm:\n{productInfo}\n\n" +
                    "Trả về tối đa 6 ProductID phù hợp nhất, cách nhau dấu phẩy. " +
                    "Chỉ trả số ID, không có gì khác. Ví dụ: 1,3,5";

                var messages = new List<object>
                {
                    new { role = "user", content = prompt }
                };

                var idsRaw = CallGroqWithFallback(messages).Trim();

                var ids = new HashSet<int>();
                foreach (var seg in idsRaw.Split(','))
                    if (int.TryParse(seg.Trim(), out int pid)) ids.Add(pid);

                var result = new List<object>();
                foreach (var p in products)
                    if (ids.Contains(p.ProductID))
                        result.Add(new
                        {
                            productID = p.ProductID,
                            productName = p.ProductName,
                            pathImage = p.PathImage,
                            price = p.Price.ToString("N0"),
                            typeName = p.TypeName,
                            quantity = p.Quantity,
                            unit = p.Unit
                        });

                return Json(new { success = true, products = result });
            }
            catch (Exception ex)
            {
                LogError("SmartSearch", ex);
                return Json(new { success = false, message = "AI đang bận. Vui lòng thử lại sau." });
            }
        }

        // ── Groq với fallback model ────────────────────────────────

        private string CallGroqWithFallback(List<object> messages)
        {
            Exception lastEx = null;

            foreach (var model in GROQ_MODELS)
            {
                try
                {
                    return CallGroq(messages, model);
                }
                catch (WebException wex)
                {
                    lastEx = wex;
                    var httpResp = wex.Response as HttpWebResponse;
                    int status = httpResp != null ? (int)httpResp.StatusCode : 0;

                    if (status == 429)
                    {
                        Thread.Sleep(1000);
                        continue; // thử model tiếp
                    }
                    if (status >= 500)
                    {
                        Thread.Sleep(500);
                        continue;
                    }
                    throw;
                }
            }

            throw lastEx ?? new Exception("Tất cả Groq models không khả dụng.");
        }

        private string CallGroq(List<object> messages, string model)
        {
            var apiKey = GetApiKey();
            if (string.IsNullOrEmpty(apiKey))
                throw new Exception("Chưa cấu hình GeminiApiKey (Groq key) trong Web.config.");

            var payload = JsonConvert.SerializeObject(new
            {
                model = model,
                messages = messages,
                max_tokens = 500,
                temperature = 0.7
            });

            var req = (HttpWebRequest)WebRequest.Create(GROQ_API_URL);
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Timeout = 30000;
            req.Headers["Authorization"] = "Bearer " + apiKey;

            using (var sw = new StreamWriter(req.GetRequestStream()))
                sw.Write(payload);

            try
            {
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream()))
                {
                    var obj = JObject.Parse(sr.ReadToEnd());
                    return obj["choices"][0]["message"]["content"].ToString();
                }
            }
            catch (WebException wex)
            {
                if (wex.Response != null)
                {
                    using (var sr = new StreamReader(wex.Response.GetResponseStream()))
                    {
                        var errBody = sr.ReadToEnd();
                        LogError($"CallGroq[{model}]", new Exception(errBody, wex));
                    }
                }
                throw;
            }
        }

        // ── Cache helpers ──────────────────────────────────────────

        private string GetCachedProductInfo()
        {
            var key = ProductCacheKey + "_info";
            var cached = HttpContext.Cache[key] as string;
            if (cached != null) return cached;

            var sb = new StringBuilder();
            foreach (var p in GetCachedProducts())
                sb.AppendLine($"ID:{p.ProductID}|{p.ProductName}|Giá:{p.Price:N0}đ" +
                              $"|Loại:{p.TypeName}|Còn:{p.Quantity}|Mô tả:{p.Description}");

            var info = sb.ToString();
            HttpContext.Cache.Insert(key, info, null,
                DateTime.Now.AddMinutes(CacheMinutes), Cache.NoSlidingExpiration);
            return info;
        }

        private List<Product> GetCachedProducts()
        {
            var cached = HttpContext.Cache[ProductCacheKey] as List<Product>;
            if (cached != null) return cached;

            var list = DatabaseHelper.GetProductsPaged(1, 200, null, null).Items;
            HttpContext.Cache.Insert(ProductCacheKey, list, null,
                DateTime.Now.AddMinutes(CacheMinutes), Cache.NoSlidingExpiration);
            return list;
        }

        // ── Helpers ────────────────────────────────────────────────

        private string GetApiKey() =>
            System.Web.Configuration.WebConfigurationManager.AppSettings["GeminiApiKey"] ?? "";

        private void LogError(string action, Exception ex) =>
            System.Diagnostics.Debug.WriteLine($"[AIController.{action}] {ex}");
    }
}