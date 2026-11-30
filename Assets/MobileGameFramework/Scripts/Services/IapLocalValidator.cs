using System;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using MobileGameFramework.UI;
namespace MobileGameFramework.Services {
    public static class IapLocalValidator {
        // Only called for a live PendingOrder from the connected Unity IAP store, never imported JSON.
        public static IapVerificationResult Verify(IapSettings settings, PendingOrder order, ShopProduct product, string uid, string accountHash) {
            if (Application.isEditor) throw new InvalidOperationException("에디터 모의 영수증은 지급하지 않습니다.");
            string sid = IapSettings.StoreId(product, Application.platform);
            if (Application.platform == RuntimePlatform.Android) {
#if UNITY_ANDROID && !UNITY_EDITOR
                var validator = new UnityEngine.Purchasing.Security.CrossPlatformValidator(Convert.FromBase64String(settings.googlePlayPublicKey), Application.identifier);
                var receipts = validator.Validate(order.Info.Receipt);
                var r = receipts.Single() as UnityEngine.Purchasing.Security.GooglePlayReceipt;
                if (r == null || r.productID != sid || r.packageName != Application.identifier || r.purchaseToken != order.Info.TransactionID || r.purchaseState != UnityEngine.Purchasing.Security.GooglePurchaseState.Purchased)
                    throw new InvalidOperationException("Google 구매 정보 불일치");
                // These fields are read only after the signature of this exact JSON has passed.
                var payload = JObject.Parse((string)JObject.Parse(order.Info.Receipt)["Payload"]);
                var signed = JObject.Parse((string)payload["json"]);
                if ((string)signed["obfuscatedAccountId"] != accountHash || ((int?)signed["quantity"] ?? 1) != 1)
                    throw new InvalidOperationException("Google 구매 계정/수량 불일치");
#else
                throw new InvalidOperationException("Android 기기 검증 필요");
#endif
            } else if (Application.platform == RuntimePlatform.IPhonePlayer) {
                // Unity IAP 5.6 StoreKit 2 only forwards .verified transactions to PendingOrder.
                // Parsing JWS below checks binding; it is NOT a replacement for StoreKit signature validation.
                if (Purchasing.Utilities.StoreKitSelector.UseStoreKit1()) throw new InvalidOperationException("로컬 검증은 StoreKit 2가 필요합니다.");
                string jws = order.Info.Apple?.jwsRepresentation;
                var parts = jws?.Split('.');
                if (parts == null || parts.Length != 3) throw new InvalidOperationException("Apple 검증된 거래 정보 없음");
                string encoded = parts[1].Replace('-', '+').Replace('_', '/');
                encoded = encoded.PadRight((encoded.Length + 3) / 4 * 4, '=');
                var signed = JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(encoded)));
                if ((string)signed["bundleId"] != Application.identifier || (string)signed["productId"] != sid || (string)signed["transactionId"] != order.Info.TransactionID || (int?)signed["quantity"] != 1 ||
                    !Guid.TryParse((string)signed["appAccountToken"], out var token) || token != new Guid(accountHash.Substring(0,32)) || signed["revocationDate"]?.Type != null && signed["revocationDate"].Type != JTokenType.Null)
                    throw new InvalidOperationException("Apple 구매 정보 불일치");
            } else throw new InvalidOperationException("지원하지 않는 스토어");
            return new IapVerificationResult { verified=true, uid=uid, productId=product.id, transactionId=order.Info.TransactionID, coins=product.rewardCoins };
        }
    }
}
