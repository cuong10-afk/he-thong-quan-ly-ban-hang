using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace ClineLab2.Services
{
    public class ApiService
    {
        private static readonly HttpClient _http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5000/")
        };

        public static string? Token { get; private set; }
        public static string? CurrentUser { get; private set; }
        public static string? CurrentRole { get; private set; }

        public static void SetToken(string token, string username, string role)
        {
            Token = token;
            CurrentUser = username;
            CurrentRole = role;
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        public static void Logout()
        {
            Token = null; CurrentUser = null; CurrentRole = null;
            _http.DefaultRequestHeaders.Authorization = null;
        }

        public static bool IsLoggedIn => Token != null;
        public static bool IsAdmin => CurrentRole == "Admin";

        // ── Auth ──────────────────────────────────────────────
        public static async Task<(bool ok, string message, string? token, string? role)>
            Login(string username, string password)
        {
            try
            {
                var resp = await _http.PostAsJsonAsync("api/auth/login",
                    new { username, password });
                var json = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode)
                {
                    var err = JsonDocument.Parse(json).RootElement;
                    return (false, err.TryGetProperty("message", out var m) ? m.GetString()! : "Lỗi đăng nhập", null, null);
                }
                var data = JsonDocument.Parse(json).RootElement;
                return (true, "OK",
                    data.GetProperty("token").GetString(),
                    data.GetProperty("role").GetString());
            }
            catch (Exception ex)
            {
                return (false, "Không kết nối được server: " + ex.Message, null, null);
            }
        }

        // ── Generic GET ───────────────────────────────────────
        public static async Task<T?> Get<T>(string url)
        {
            var resp = await _http.GetAsync(url);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<T>();
        }

        public static async Task<T?> Post<T>(string url, object body)
        {
            var resp = await _http.PostAsJsonAsync(url, body);
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<T>();
        }

        public static async Task<bool> Put(string url, object body)
        {
            var resp = await _http.PutAsJsonAsync(url, body);
            return resp.IsSuccessStatusCode;
        }

        public static async Task<bool> Delete(string url)
        {
            var resp = await _http.DeleteAsync(url);
            return resp.IsSuccessStatusCode;
        }

        public static async Task<string> PutRaw(string url, object? body = null)
        {
            HttpResponseMessage resp;
            if (body != null)
                resp = await _http.PutAsJsonAsync(url, body);
            else
            {
                var req = new HttpRequestMessage(HttpMethod.Put, url);
                resp = await _http.SendAsync(req);
            }
            return await resp.Content.ReadAsStringAsync();
        }
    }
}
