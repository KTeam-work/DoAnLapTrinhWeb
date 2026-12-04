using System;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DoAnLapTrinhWeb.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DoAnLapTrinhWeb.Services
{
    internal static class VnPayQueryService
    {
        private static readonly HttpClient Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(8),
            MaxResponseContentBufferSize = 65536
        };

        private static readonly string[] ResponseFields =
        {
            "vnp_ResponseId", "vnp_Command", "vnp_ResponseCode", "vnp_Message", "vnp_TmnCode", "vnp_TxnRef",
            "vnp_Amount", "vnp_BankCode", "vnp_PayDate", "vnp_TransactionNo", "vnp_TransactionType",
            "vnp_TransactionStatus", "vnp_OrderInfo", "vnp_PromotionCode", "vnp_PromotionAmount"
        };

        internal static async Task<string> FindPaidTransactionAsync(string reference, string transactionDate, decimal expectedAmount,
            string serverAddress, string expectedTransactionId = null)
        {
            var merchant = ConfigurationManager.AppSettings["vnp_TmnCode"];
            var secret = ConfigurationManager.AppSettings["vnp_HashSecret"];
            var url = ConfigurationManager.AppSettings["vnp_QueryUrl"];
            if (string.IsNullOrWhiteSpace(url) && Uri.TryCreate(ConfigurationManager.AppSettings["vnp_Url"], UriKind.Absolute, out var gateway) &&
                string.Equals(gateway.Host, "sandbox.vnpayment.vn", StringComparison.OrdinalIgnoreCase))
                url = "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction";
            if (string.IsNullOrWhiteSpace(merchant) || string.IsNullOrWhiteSpace(secret) ||
                !Uri.TryCreate(url, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps)
                return null;

            var request = new JObject
            {
                ["vnp_RequestId"] = Guid.NewGuid().ToString("N"), ["vnp_Version"] = "2.1.0", ["vnp_Command"] = "querydr",
                ["vnp_TmnCode"] = merchant, ["vnp_TxnRef"] = reference, ["vnp_TransactionDate"] = transactionDate,
                ["vnp_CreateDate"] = VietnamTimestamp(DateTime.UtcNow),
                ["vnp_IpAddr"] = IPAddress.TryParse(serverAddress, out var ip) && !IPAddress.IsLoopback(ip) ? ip.ToString() : "127.0.0.1",
                ["vnp_OrderInfo"] = "Tra cuu thanh toan LumiTea " + reference
            };
            request["vnp_SecureHash"] = VnPayLibrary.HmacSHA512(secret, string.Join("|", request.Properties().Select(p => (string)p.Value)));
            // VNPay accepts the optional transaction number outside the QueryDr checksum fields.
            if (Regex.IsMatch(expectedTransactionId ?? "", @"\A[0-9]{1,15}\z"))
                request["vnp_TransactionNo"] = expectedTransactionId;
            try
            {
                using (var content = new StringContent(request.ToString(Formatting.None), Encoding.UTF8, "application/json"))
                using (var response = await Client.PostAsync(endpoint, content))
                {
                    if (!response.IsSuccessStatusCode) return null;
                    var result = JObject.Parse(await response.Content.ReadAsStringAsync(), new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    });
                    var transactionId = ReadPaidTransaction(result, merchant, secret, reference, expectedAmount);
                    return expectedTransactionId == null || transactionId == expectedTransactionId ? transactionId : null;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException)
            {
                System.Diagnostics.Trace.TraceWarning("VNPay query did not complete ({0}).", ex.GetType().Name);
                return null;
            }
        }

        internal static string VietnamTimestamp(DateTime utcTime) => utcTime.AddHours(7).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);

        internal static string ReadPaidTransaction(JObject response, string merchant, string secret, string reference, decimal expectedAmount)
        {
            if (ResponseFields.Any(field => response[field] != null && response[field].Type != JTokenType.Null &&
                response[field].Type != JTokenType.String && response[field].Type != JTokenType.Integer)) return null;
            var command = (string)response["vnp_Command"];
            if ((!string.IsNullOrEmpty(command) && command != "querydr") || (string)response["vnp_TmnCode"] != merchant ||
                (string)response["vnp_TxnRef"] != reference ||
                (string)response["vnp_ResponseCode"] != "00" || (string)response["vnp_TransactionStatus"] != "00" ||
                (string)response["vnp_TransactionType"] != "01" ||
                !long.TryParse((string)response["vnp_Amount"], NumberStyles.None, CultureInfo.InvariantCulture, out var amount) ||
                amount <= 0 || amount / 100m != expectedAmount) return null;

            var transaction = (string)response["vnp_TransactionNo"];
            var hash = response["vnp_SecureHash"]?.Type == JTokenType.String ? (string)response["vnp_SecureHash"] : null;
            if (!Regex.IsMatch(transaction ?? "", @"\A[0-9]{1,15}\z") ||
                !Regex.IsMatch(hash ?? "", @"\A[0-9a-fA-F]{128}\z")) return null;

            var signedData = string.Join("|", ResponseFields.Select(field => (string)response[field] ?? ""));
            return string.Equals(VnPayLibrary.HmacSHA512(secret, signedData), hash, StringComparison.OrdinalIgnoreCase)
                ? transaction : null;
        }
    }
}
