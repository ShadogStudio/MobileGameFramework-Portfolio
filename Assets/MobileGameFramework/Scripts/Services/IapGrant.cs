using System;
using MobileGameFramework.UI;

namespace MobileGameFramework.Services
{
    public static class IapGrant
    {
        // Call only after the configured verification policy passes. Marker and reward share one atomic save.
        public static bool Coins(LocalProgress progress, string uid, string transactionKey, string productId, int coins)
        {
            if (progress == null || string.IsNullOrWhiteSpace(uid) || progress.Data.cloudOwner != uid ||
                string.IsNullOrWhiteSpace(transactionKey) || string.IsNullOrWhiteSpace(productId) || coins <= 0)
                throw new InvalidOperationException("결제 소유자 또는 보상 확인 실패");
            if (progress.Data.fulfilledIapTransactions.Contains(transactionKey)) return false;
            progress.Commit(data => {
                data.coins = checked(data.coins + coins);
                data.fulfilledIapTransactions.Add(transactionKey);
                var record = data.purchases.Find(p => p.id == productId);
                if (record == null) { record = new PurchaseRecord { id = productId }; data.purchases.Add(record); }
                record.count = checked(record.count + 1);
                record.lastUtc = LocalProgress.UtcNow;
            });
            return true;
        }
    }
}
