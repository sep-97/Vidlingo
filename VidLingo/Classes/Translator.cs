using Newtonsoft.Json;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;


namespace VidLingo.Classes
{
    static class Translator
    {
        private static readonly HttpClient httpClient = new HttpClient();

        public static string TranslateText(string text, string targetLang = "fa")
        {
            try
            {
                // ساخت URL و پارامترها
                string url = "http://localhost:5000/translate";
                string postData = $"q={Uri.EscapeDataString(text)}" +
                                  $"&source=auto" +
                                  $"&target={targetLang}" +
                                  $"&format=text" +
                                  $"&alternatives=3";

                // ساخت درخواست
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                request.ContentType = "application/x-www-form-urlencoded";
                request.ContentLength = Encoding.UTF8.GetByteCount(postData);

                // ارسال داده‌ها
                using (Stream stream = request.GetRequestStream())
                {
                    byte[] postBytes = Encoding.UTF8.GetBytes(postData);
                    stream.Write(postBytes, 0, postBytes.Length);
                }

                // دریافت پاسخ
                using HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                using StreamReader reader = new StreamReader(response.GetResponseStream());

                var jsonResponse = reader.ReadToEnd(); 

                var result = JsonConvert.DeserializeObject<TranslationResponse>(jsonResponse);
                if (result != null)
                {
                    return String.Join("-", new[] { result.TranslatedText }.Concat(result.Alternatives));
                }
                return "خطا در دریافت ترجمه";
            }
            catch (WebException ex)
            {
                using StreamReader reader = new StreamReader(ex.Response?.GetResponseStream() ?? Stream.Null);
                return $"خطا: {reader.ReadToEnd()}";
            }
            catch (Exception ex)
            {
                return $"خطا: {ex.Message}";
            }
        }
    }
}
