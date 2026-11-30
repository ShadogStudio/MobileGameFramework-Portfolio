using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.UI;
namespace MobileGameFramework.UI
{
    public sealed partial class LobbyController
    {
        readonly Dictionary<ProductCard, ShopProduct> productViews = new Dictionary<ProductCard, ShopProduct>();
        readonly Dictionary<Button, ShopProduct> productActions = new Dictionary<Button, ShopProduct>();
        readonly Dictionary<string, string> purchaseUnavailable = new Dictionary<string, string>();
        public void SetPurchaseAvailability(string productId, string reason)
        {
            if (string.IsNullOrEmpty(reason)) purchaseUnavailable.Remove(productId); else purchaseUnavailable[productId] = reason;
            RefreshCommerce();
        }
        public string PurchaseUnavailable(ShopProduct product)
        {
            if (product == null) return "상품을 찾을 수 없습니다.";
            string validation = product.ValidateTransaction();
            if (validation != null) return validation;
            if (product.preview) return "미리보기 · 실제 구매 및 지급 없음";
            if (!product.available) return "상품 이용 불가";
            if (purchaseUnavailable.TryGetValue(product.id, out var reason)) return reason;
            if (product.method == PurchaseMethod.InAppPurchase || product.method == PurchaseMethod.RewardedAd)
            {
                if (!purchaseActions.ContainsKey(product.id)) return product.method == PurchaseMethod.RewardedAd ? "광고 준비 안 됨" : "상품 이용 불가 · 스토어 미연결";
                if (product.method == PurchaseMethod.InAppPurchase && (!storePrices.TryGetValue(product.id, out var price) || string.IsNullOrWhiteSpace(price))) return "상품 가격 확인 중";
            }
            var record = Progress.Data.purchases.Find(p => p.id == product.id);
            if (product.purchaseLimit > 0 && record != null && record.count >= product.purchaseLimit) return product.method == PurchaseMethod.Free ? "수령 완료" : "구매 횟수 소진";
            long remaining = record == null ? 0 : product.cooldownSeconds - (LocalProgress.UtcNow - record.lastUtc);
            if (remaining > 0) return "대기 " + TimeSpan.FromSeconds(remaining).ToString(@"hh\:mm\:ss");
            if (product.method == PurchaseMethod.Coins && Progress.Data.coins < product.coinCost) return "코인 부족";
            return Progress.CheckReward(product.rewardHearts, Math.Max(0, product.rewardCoins - (product.method == PurchaseMethod.Coins ? product.coinCost : 0)));
        }
        void RefreshCommerce()
        {
            if (Progress == null) return;
            foreach (var pair in productViews.ToArray())
            {
                if (pair.Key == null) { productViews.Remove(pair.Key); continue; }
                string reason = PurchaseUnavailable(pair.Value);
                pair.Key.price.text = pair.Value.preview ? "미리보기" : Price(pair.Value);
                if (pair.Key.status != null) pair.Key.status.text = reason ?? (pair.Value.method == PurchaseMethod.Free ? "수령 가능" : "구매 가능");
                // A disabled purchase can still be inspected for its reason and acquisition route.
                pair.Key.buy.interactable = !popups.IsBusy;
            }
            foreach (var pair in productActions.ToArray())
            {
                if (pair.Key == null) { productActions.Remove(pair.Key); continue; }
                string reason = PurchaseUnavailable(pair.Value);
                pair.Key.GetComponentInChildren<TMP_Text>().text = pair.Value.title + " · " + Price(pair.Value) + (reason == null ? "" : "\n" + reason);
            }
        }
        void ProductActionRow(PopupWindow window, ShopProduct product)
        {
            var button = ActionButton(window, product.title, () => OpenPurchase(product));
            productActions[button] = product;
            RefreshCommerce();
        }
        public void OpenCoins()
        {
            if (!CanOpen()) return;
            var w = popups.Open("코인", "보유 코인: " + Progress.Data.coins + "\n게임에서 획득하고 사용하는 재화입니다.");
            foreach (var product in catalog.products.Where(p => p.available && p.rewardCoins > 0)) ProductActionRow(w, product);
            if (!catalog.products.Any(p => p.available && p.rewardCoins > 0)) w.SetMessage(w.message.text + "\n등록된 코인 획득 상품이 없습니다.");
        }
    }
}
