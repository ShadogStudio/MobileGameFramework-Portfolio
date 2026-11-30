using System;
using MobileGameFramework.UI;

namespace MobileGameFramework.Services
{
    // A single SDK reward callback can commit at most once, including after a failed save retry.
    // This is local callback validation, NOT server-side verification of an ad impression.
    public sealed class AdRewardTransaction
    {
        readonly LocalProgress progress;
        readonly HeartRules rules;
        readonly ShopProduct product;
        bool committed, committing;

        public AdRewardTransaction(LocalProgress progress, HeartRules rules, ShopProduct product)
        {
            this.progress = progress;
            this.rules = rules;
            this.product = UnityEngine.JsonUtility.FromJson<ShopProduct>(UnityEngine.JsonUtility.ToJson(product));
        }

        public string Commit()
        {
            if (committed) return null;
            if (committing) return "광고 보상을 저장 중입니다.";
            if (product == null || product.preview || !product.available || product.method != PurchaseMethod.RewardedAd)
                return "광고 보상 상품이 올바르지 않습니다.";
            string error = product.ValidateTransaction();
            if (error != null) return error;
            var record = progress.Data.purchases.Find(p => p.id == product.id);
            if (product.purchaseLimit > 0 && record != null && record.count >= product.purchaseLimit) return "이용 횟수를 모두 사용했습니다.";
            if (record != null && LocalProgress.UtcNow - record.lastUtc < product.cooldownSeconds) return "다음 이용까지 기다려 주세요.";
            error = progress.CheckReward(product.rewardHearts, product.rewardCoins);
            if (error != null) return error;
            try
            {
                committing = true;
                progress.Commit(d => {
                    d.hearts = checked(d.hearts + product.rewardHearts);
                    d.coins = checked(d.coins + product.rewardCoins);
                    foreach (var item in product.items)
                    {
                        var owned = d.inventory.Find(i => i.id == item.id);
                        if (owned == null) d.inventory.Add(new ItemAmount { id = item.id, quantity = item.quantity });
                        else owned.quantity = checked(owned.quantity + item.quantity);
                    }
                    if (d.hearts >= rules.maximum) d.nextRecoveryUtc = 0;
                    var purchase = d.purchases.Find(p => p.id == product.id);
                    if (purchase == null) { purchase = new PurchaseRecord { id = product.id }; d.purchases.Add(purchase); }
                    purchase.count = checked(purchase.count + 1);
                    purchase.lastUtc = LocalProgress.UtcNow;
                });
                committed = true;
                return null;
            }
            catch (Exception) { return "광고 보상을 저장하지 못했습니다. 저장 공간을 확인해 주세요."; }
            finally { committing = false; }
        }
    }
}
