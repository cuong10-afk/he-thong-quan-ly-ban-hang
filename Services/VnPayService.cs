using System.Security.Cryptography;
using System.Text;

namespace NorthwindMVC.Services;

public class VnPayService
{
    private readonly IConfiguration _config;

    public VnPayService(IConfiguration config)
    {
        _config = config;
    }

    public string CreatePaymentUrl(int orderId, decimal amount, string clientIp)
    {
        var vnpUrl = _config["VnPay:Url"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
        var tmnCode = _config["VnPay:TmnCode"] ?? "DEMO1234";
        var hashSecret = _config["VnPay:HashSecret"] ?? "SECRET1234567890";

        var vnp_Params = new SortedDictionary<string, string>
        {
            { "vnp_Version", "2.1.0" },
            { "vnp_Command", "pay" },
            { "vnp_TmnCode", tmnCode },
            { "vnp_Amount", ((long)(amount * 100)).ToString() },
            { "vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss") },
            { "vnp_CurrCode", "VND" },
            { "vnp_IpAddr", string.IsNullOrEmpty(clientIp) ? "127.0.0.1" : clientIp },
            { "vnp_Locale", "vn" },
            { "vnp_OrderInfo", $"Thanh toan don hang FFO #{orderId}" },
            { "vnp_OrderType", "other" },
            { "vnp_ReturnUrl", "/User/VnPayCallback" },
            { "vnp_TxnRef", $"{orderId}_{DateTime.Now.Ticks}" }
        };

        var query = new StringBuilder();
        var rawData = new StringBuilder();

        foreach (var kv in vnp_Params)
        {
            if (!string.IsNullOrEmpty(kv.Value))
            {
                rawData.Append(kv.Key + "=" + Uri.EscapeDataString(kv.Value) + "&");
                query.Append(Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value) + "&");
            }
        }

        var rawDataString = rawData.ToString().TrimEnd('&');
        var secureHash = HmacSha512(hashSecret, rawDataString);
        query.Append("vnp_SecureHash=" + secureHash);

        return vnpUrl + "?" + query.ToString();
    }

    private static string HmacSha512(string key, string inputData)
    {
        var hash = new StringBuilder();
        var keyBytes = Encoding.UTF8.GetBytes(key);
        var inputBytes = Encoding.UTF8.GetBytes(inputData);
        using (var hmac = new HMACSHA512(keyBytes))
        {
            var hashValue = hmac.ComputeHash(inputBytes);
            foreach (var b in hashValue)
            {
                hash.Append(b.ToString("x2"));
            }
        }
        return hash.ToString();
    }
}
