using System;
using System.Collections.Generic;
using UnityEngine;
namespace MobileGameFramework.UI
{
    public enum PurchaseMethod { Free, Coins, RewardedAd, InAppPurchase }
    [Serializable] public sealed class ShopProduct
    {
        public string id, title, description, section, storeProductId;
        [Tooltip("비어 있으면 공통 Store Product Id 사용")] public string androidStoreProductId, iosStoreProductId;
        public bool available = true;
        public Sprite icon;
        public Color background = Color.white;
        public Sprite backgroundSprite;
        public string badge;
        [Tooltip("미리보기 상품은 어떤 구매 처리도 실행하지 않습니다.")] public bool preview;
        [Min(1)] public int columnSpan = 1;
        public bool newRow;
        public ProductCard prefab;
        public PurchaseMethod method;
        [Min(0)] public int coinCost, rewardCoins, rewardHearts, purchaseLimit, cooldownSeconds;
        public ItemAmount[] items = Array.Empty<ItemAmount>();
        public string ValidateTransaction()
        {
            if (string.IsNullOrWhiteSpace(id) || !Enum.IsDefined(typeof(PurchaseMethod), method) || coinCost < 0 || rewardCoins < 0 || rewardHearts < 0 || purchaseLimit < 0 || cooldownSeconds < 0 || items == null)
                return "상품 ID·구매 방식·수량·비용·제한을 확인하세요.";
            var itemIds = new HashSet<string>();
            foreach (var item in items)
                if (item == null || string.IsNullOrWhiteSpace(item.id) || item.quantity < 1 || !itemIds.Add(item.id)) return "상품 아이템 ID와 지급 수량을 확인하세요.";
            return null;
        }
    }
    [Serializable] public sealed class ShopSection
    {
        public string id, title;
        [Min(1)] public int portraitColumns = 1, landscapeColumns = 2;
        [Min(0)] public float spacing = 16;
    }
    [Serializable] public sealed class RankingEntry { public int rank; public string playerId, nickname; public long score; }
    [Serializable] public sealed class RankStyle { [Min(1)] public int rank = 1; public RankRow prefab; }
    [Serializable] public sealed class RankingList
    {
        public string id, title;
        public bool preview;
        public RankRow otherPrefab, playerPrefab;
        public string previewPlayerId = "preview-player";
        public RankStyle[] styles = Array.Empty<RankStyle>();
        public RankingEntry[] entries = Array.Empty<RankingEntry>();
        public RankingEntry ownRecord;
    }
    public enum EventStatus { Upcoming, Active, Claimable, Claimed, Ended }
    [Serializable] public sealed class LobbyEvent
    {
        public string id, title, description, period, rewards;
        [NonSerialized] public string[] dayRewards;
        [NonSerialized] public Sprite eventImage;
        [NonSerialized] public Sprite[] dayImages;
        [NonSerialized] public int claimedDays;
        public bool showPeriod = true, showStatus = true, showRewards = true;
        public Sprite icon;
        public EventIconView buttonPrefab;
        public PopupWindow popupPrefab;
        public EventStatus status;
        public bool preview = true;
    }
    [CreateAssetMenu(menuName = "Mobile Game Framework/로비 구성")]
    public sealed class LobbyCatalog : ScriptableObject
    {
        [Tooltip("실제 플레이 씬 이름을 진행 순서로 입력합니다. 빈 목록은 플레이 미연결 상태입니다.")]
        public string[] stageScenes = Array.Empty<string>();
        public ShopProduct[] products = Array.Empty<ShopProduct>();
        public ShopSection[] sections = Array.Empty<ShopSection>();
        public RankingList[] rankings = Array.Empty<RankingList>();
        public LobbyEvent[] events = Array.Empty<LobbyEvent>();
        public ProductCard[] cardPrefabs = Array.Empty<ProductCard>();
        public string helpUrl, contactUrl, termsUrl, privacyUrl;
        public string Validate()
        {
            var ids = new HashSet<string>();
            foreach (var section in sections)
                if (section == null || string.IsNullOrWhiteSpace(section.id) || !ids.Add(section.id) || section.portraitColumns < 1 || section.landscapeColumns < 1 || section.spacing < 0) return "상점 섹션 ID·열 수·간격을 확인하세요.";
            ids.Clear();
            foreach (var p in products)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.id) || !ids.Add(p.id)) return "상품 ID가 비어 있거나 중복됩니다.";
                string transactionError = p.ValidateTransaction();
                if (transactionError != null) return transactionError;
                if (p.prefab == null || Array.IndexOf(cardPrefabs, p.prefab) < 0) return "상품 카드 프리팹을 카드 목록에 등록하세요.";
                if (p.coinCost < 0 || p.rewardCoins < 0 || p.rewardHearts < 0 || p.purchaseLimit < 0 || p.cooldownSeconds < 0) return "상품 수량과 비용은 음수일 수 없습니다.";
                if (p.columnSpan < 1) return "상품 카드의 열 수는 1 이상이어야 합니다.";
                if (p.method == PurchaseMethod.InAppPurchase && string.IsNullOrWhiteSpace(p.storeProductId)) return "스토어 상품 ID를 입력하세요.";
                var itemIds = new HashSet<string>();
                foreach (var item in p.items) if (item == null || string.IsNullOrWhiteSpace(item.id) || item.quantity < 1 || !itemIds.Add(item.id)) return "상품 아이템 ID와 지급 수량을 확인하세요.";
            }
            ids.Clear();
            foreach (var r in rankings) if (r == null || string.IsNullOrWhiteSpace(r.id) || !ids.Add(r.id) || r.playerPrefab == null || r.otherPrefab == null) return "랭킹 ID와 행 프리팹을 확인하세요.";
            ids.Clear();
            foreach (var e in events) if (e == null || string.IsNullOrWhiteSpace(e.id) || !ids.Add(e.id) || e.buttonPrefab == null || e.popupPrefab == null) return "이벤트 ID와 프리팹을 확인하세요.";
            return null;
        }
    }
}
