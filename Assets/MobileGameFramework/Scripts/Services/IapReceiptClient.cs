using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace MobileGameFramework.Services
{
    public sealed class IapServerUnavailableException : Exception {
        public IapServerUnavailableException() : base("결제 검증 서버 일시 연결 실패") { }
    }
    [Serializable] public sealed class IapVerificationRequest {
        public string store, productId, storeProductId, transactionId, receipt, appleJws;
    }
    [Serializable] public sealed class IapVerificationResult {
        public bool verified;
        public string uid, productId, transactionId;
        public int coins;
    }
    public static class IapReceiptClient
    {
        public static async Task<IapVerificationResult> Verify(IapSettings settings, FirebaseAccountService account, IapVerificationRequest payload)
        {
            if (!settings.HasValidationEndpoint) throw new InvalidOperationException("영수증 검증 서버 미설정");
            string token = await account.GetIdTokenAsync();
            using (var request = new UnityWebRequest(settings.validationEndpoint, "POST")) {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + token);
                request.redirectLimit = 0;
                request.timeout = 25;
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();
                if (request.result == UnityWebRequest.Result.ConnectionError || request.responseCode == 408 || request.responseCode == 429 || request.responseCode == 502 || request.responseCode == 503 || request.responseCode == 504)
                    throw new IapServerUnavailableException();
                if (request.result != UnityWebRequest.Result.Success || request.downloadHandler.data.Length > 16384)
                    throw new InvalidOperationException("영수증 검증 실패");
                return JsonUtility.FromJson<IapVerificationResult>(request.downloadHandler.text);
            }
        }
    }
}
