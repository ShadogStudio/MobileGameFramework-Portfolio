using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MobileGameFramework.UI;
using UnityEngine;
using UnityEngine.Purchasing;

namespace MobileGameFramework.Services
{
    public sealed class UnityIapService : MonoBehaviour
    {
        static UnityIapService instance;
        IapSettings settings;
        IapValidationJournal journal;
        bool journalFailed;
        StoreController store;
        LobbyController lobby;
        readonly Dictionary<string, Product> products = new Dictionary<string, Product>();
        readonly Dictionary<string, PendingOrder> pending = new Dictionary<string, PendingOrder>();
        readonly HashSet<string> processing = new HashSet<string>();
        readonly Dictionary<string, string> bindings = new Dictionary<string, string>();
        TaskCompletionSource<string> checkout;
        string checkoutProduct, status = "결제 준비 안 됨";
        bool connecting, connected, purchasesReady, disposed;
        int storeGeneration;
        float nextUpdate, nextRetry;
        FirebaseAccountService Account => FirebaseAccountService.Instance;
        string Owner => Account?.User?.UserId;
        bool Mobile => !Application.isEditor && (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer);
        string StoreName => Application.platform == RuntimePlatform.Android ? "GooglePlay" : "AppleAppStore";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => instance = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() {
            if (MobileGameFramework.UI.EditorPlayIsolation.Enabled) return;
            if (instance == null && Resources.Load<IapSettings>("IapSettings") != null)
                new GameObject("UnityIapService").AddComponent<UnityIapService>();
        }
        void Awake() {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            settings = Resources.Load<IapSettings>("IapSettings");
            if (settings == null || settings.catalog == null || !settings.enablePurchases || !Mobile) return;
            try { journal = new IapValidationJournal(System.IO.Path.Combine(Application.persistentDataPath, "iap-validation-v1.json")); }
            catch (Exception) { journalFailed=true; status="구매 기록 복구 필요"; return; }
            store = UnityIAPServices.StoreController();
            store.OnStoreConnected += Connected;
            store.OnStoreDisconnected += Disconnected;
            store.OnProductsFetched += ProductsFetched;
            store.OnProductsFetchFailed += ProductsFailed;
            store.OnPurchasesFetched += PurchasesFetched;
            store.OnPurchasesFetchFailed += PurchasesFailed;
            store.OnPurchasePending += Pending;
            store.OnPurchaseDeferred += Deferred;
            store.OnPurchaseFailed += Failed;
            store.OnPurchaseConfirmed += Confirmed;
            store.OnAuthAccountChanged += StoreAccountChanged;
            store.ProcessPendingOrdersOnPurchasesFetched(true);
            _ = Connect();
        }
        async Task Connect() {
            if (connecting || disposed || store == null) return;
            connecting = true; status = "스토어 연결 중"; nextRetry = Time.unscaledTime + 30;
            try { await store.Connect(); }
            catch (Exception) { connected = false; status = "스토어 연결 실패 · 재시도 대기"; }
            finally { connecting = false; }
        }
        void Connected() { if (disposed) return; connected = true; FetchCatalog(); }
        void FetchCatalog() {
            purchasesReady = false;
            products.Clear();
            var definitions = new List<ProductDefinition>();
            var ids = new HashSet<string>();
            var storeIds = new HashSet<string>();
            foreach (var p in settings.catalog.products.Where(p => p.method == PurchaseMethod.InAppPurchase && !p.preview)) {
                string sid = IapSettings.StoreId(p, Application.platform);
                if (!Supported(p) || string.IsNullOrWhiteSpace(sid) || !ids.Add(p.id) || !storeIds.Add(sid)) {
                    status = "결제 상품 설정 오류"; return;
                }
                definitions.Add(new ProductDefinition(p.id, sid, ProductType.Consumable));
            }
            if (definitions.Count == 0) { status = "등록된 결제 상품 없음"; return; }
            status = "스토어 가격 확인 중";
            store.FetchProducts(definitions);
        }
        static bool Supported(ShopProduct p) => p != null && p.ValidateTransaction() == null && p.rewardCoins > 0 && p.rewardHearts == 0 && p.items.Length == 0 && p.purchaseLimit == 0 && p.cooldownSeconds == 0;
        void ProductsFetched(List<Product> list) {
            if (disposed) return;
            foreach (var p in list) products[p.definition.id] = p;
            status = "구매 가능";
            store.FetchPurchases();
        }
        void ProductsFailed(ProductFetchFailed _) { status = "상품 조회 실패 · 재시도 대기"; nextRetry = Time.unscaledTime + 30; }
        void PurchasesFetched(Orders orders) { purchasesReady = true; foreach (var order in orders.PendingOrders) Pending(order); }
        void PurchasesFailed(PurchasesFetchFailureDescription _) { purchasesReady = false; status = "미완료 구매 조회 실패 · 재시도 대기"; nextRetry = Time.unscaledTime + 30; }
        void Disconnected(StoreConnectionFailureDescription _) { connected = false; purchasesReady = false; products.Clear(); status = "스토어 연결 끊김 · 재시도 대기"; Finish("스토어 연결이 끊겼습니다. 미완료 결제는 재접속 후 확인합니다."); }
        void StoreAccountChanged() { storeGeneration++; pending.Clear(); purchasesReady = false; products.Clear(); Finish("스토어 계정이 변경되었습니다."); FetchCatalog(); }
        void Pending(PendingOrder order) {
            if (disposed || string.IsNullOrEmpty(order.Info.TransactionID)) return;
            pending[order.Info.TransactionID] = order;
            _ = Fulfill(order);
        }
        void Deferred(DeferredOrder _) { status = "결제 승인 대기 · 지급 전"; Finish("결제 승인을 기다리고 있습니다. 승인 후 자동으로 처리합니다."); }
        void Failed(FailedOrder _) { status = "결제 실패 또는 취소"; Finish("결제가 완료되지 않았습니다. 상품은 지급되지 않았습니다."); }
        void Confirmed(Order order) {
            if (order is FailedOrder) { status = "결제 확정 재시도 대기"; nextRetry = Time.unscaledTime + 30; return; }
            pending.Remove(order.Info.TransactionID);
            status = "구매 완료";
            if (order.CartOrdered.Items().Any(item => item.Product.definition.id == checkoutProduct)) Finish(null);
        }
        void Finish(string result) { checkout?.TrySetResult(result); checkout = null; checkoutProduct = null; }
        string Unavailable(ShopProduct p) {
            if (!Supported(p)) return "지원하지 않는 결제 상품 설정";
            if (!settings.enablePurchases) return "결제 준비 중";
            if (!Mobile) return "결제는 모바일 스토어에서 확인할 수 있습니다.";
            if (journalFailed) return "구매 기록 복구 필요";
            if (settings.ValidationError(Application.platform) != null) return "결제 검증 설정 확인 필요";
            if (!connected || !products.TryGetValue(p.id, out var product) || !product.availableToPurchase) return status;
            if (string.IsNullOrWhiteSpace(product.metadata.localizedPriceString)) return "가격 확인 중";
            if (!purchasesReady) return "이전 구매 확인 중";
            if (Owner == null) return "로그인 후 구매할 수 있습니다.";
            if (lobby == null || !lobby.Progress.ServerSaveConnected || lobby.Progress.Data.cloudOwner != Owner) return "저장할 진행도를 먼저 선택해 주세요.";
            if (checkout != null || pending.Count > 0) return "이전 결제 처리 중 · 자동 재시도";
            return null;
        }
        void Update() {
            if (settings?.catalog == null || Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .5f;
            var current = FindFirstObjectByType<LobbyController>();
            if (current != lobby) { lobby = current; bindings.Clear(); }
            if (lobby != null && lobby.Progress != null && lobby.catalog == settings.catalog) {
                foreach (var p in settings.catalog.products.Where(p => p.method == PurchaseMethod.InAppPurchase && !p.preview)) {
                    string price = products.TryGetValue(p.id, out var product) ? product.metadata.localizedPriceString : "";
                    if (!bindings.TryGetValue(p.id, out var old) || old != price) {
                        lobby.BindPurchaseAction(p.id, price, token => Buy(p, token)); bindings[p.id] = price;
                    }
                    lobby.SetPurchaseAvailability(p.id, Unavailable(p));
                }
            }
            if (store == null || Time.unscaledTime < nextRetry) return;
            nextRetry = Time.unscaledTime + 30;
            if (!connected) _ = Connect();
            else if (products.Count == 0) FetchCatalog();
            else {
                store.FetchPurchases();
                foreach (var order in pending.Values.ToArray()) _ = Fulfill(order);
            }
        }
        public async Task<string> Buy(ShopProduct p, CancellationToken token) {
            token.ThrowIfCancellationRequested();
            string error = Unavailable(p); if (error != null) return error;
            string uid = Owner;
            string hash = Hash(uid);
            store.GooglePlayStoreExtendedService?.SetObfuscatedAccountId(hash);
            store.AppleStoreExtendedService?.SetAppAccountToken(new Guid(hash.Substring(0, 32)));
            var completion = checkout = new TaskCompletionSource<string>(); checkoutProduct = p.id;
            try { store.PurchaseProduct(products[p.id]); }
            catch (Exception) { Finish("결제를 시작하지 못했습니다."); }
            // Closing/timing out the popup cannot cancel a store transaction.
            using (token.Register(() => completion.TrySetResult("결제 결과는 스토어 확인 후 자동으로 반영됩니다.")))
                return await completion.Task;
        }
        static string Hash(string value) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        async Task Fulfill(PendingOrder order) {
            string transaction = order.Info.TransactionID;
            int generation = storeGeneration;
            if (!processing.Add(transaction)) return;
            try {
                var progress = lobby?.Progress; string uid = Owner;
                if (disposed || journal == null || uid == null || progress == null || !progress.ServerSaveConnected || progress.Data.cloudOwner != uid || settings.ValidationError(Application.platform) != null) return;
                var cart = order.CartOrdered.Items();
                if (cart.Count != 1 || cart[0].Quantity != 1) throw new InvalidOperationException();
                var product = settings.catalog.products.Single(p => p.id == cart[0].Product.definition.id && !p.preview);
                if (!Supported(product)) throw new InvalidOperationException();
                string hash = Hash(uid);
                if (Application.platform == RuntimePlatform.Android && order.Info.Google?.ObfuscatedAccountId != hash) return;
                if (Application.platform == RuntimePlatform.IPhonePlayer && order.Info.Apple?.AppAccountToken != new Guid(hash.Substring(0, 32))) return;
                string key = StoreName + ":" + Hash(transaction);
                var saved = journal.Find(key);
                IapValidationJournal.CheckBinding(saved, uid, product.id, product.rewardCoins);
                IapValidationJournal.CheckProgress(saved, progress.Data.fulfilledIapTransactions.Contains(key));
                if (saved?.awaitingServer == true && saved.endpoint != settings.validationEndpoint) throw new InvalidOperationException("기존 검증 서버 주소 복구 필요");
                var payload = new IapVerificationRequest {
                    store = StoreName, productId = product.id, storeProductId = IapSettings.StoreId(product, Application.platform),
                    transactionId = transaction, receipt = order.Info.Receipt, appleJws = order.Info.Apple?.jwsRepresentation
                };
                // A pending server obligation is not erased by changing validation mode in the editor.
                var mode = saved?.awaitingServer == true ? IapValidationMode.ServerOnly : settings.validationMode;
                var decision = await IapValidationPolicy.Verify(mode,
                    () => IapReceiptClient.Verify(settings, Account, payload),
                    () => IapLocalValidator.Verify(settings, order, product, uid, hash));
                var verified = decision.result;
                if (disposed || generation != storeGeneration || Owner != uid || progress.Data.cloudOwner != uid || !progress.ServerSaveConnected) return;
                if (verified == null || !verified.verified || verified.uid != uid || verified.transactionId != transaction || verified.productId != product.id || verified.coins != product.rewardCoins) throw new InvalidOperationException();
                var record = saved == null ? new IapValidationRecord { key=key, uid=uid, productId=product.id, coins=product.rewardCoins } :
                    JsonUtility.FromJson<IapValidationRecord>(JsonUtility.ToJson(saved));
                record.awaitingServer = decision.awaitingServer;
                record.endpoint = settings.validationEndpoint;
                journal.Save(record);
                if (decision.awaitingServer && !settings.grantDuringServerOutage) {
                    status="서버 확인 대기 · 지급 전"; Finish("구매 확인 서버가 복구되면 자동으로 처리합니다."); return;
                }
                record.grantStarted=true; journal.Save(record);
                IapGrant.Coins(progress, uid, key, product.id, verified.coins);
                record.granted=true; journal.Save(record);
                string saveError = await progress.RetryServerSave();
                if (saveError != null || disposed || !connected || generation != storeGeneration || Owner != uid || progress.Data.cloudOwner != uid || !progress.ServerSaveConnected || progress.Data.pendingServerSave) throw new InvalidOperationException();
                if (decision.awaitingServer) {
                    status="보상 지급됨 · 서버 재확인 대기"; Finish("보상은 지급됐으며 서버 확인을 기다리고 있습니다."); return;
                }
                store.ConfirmPurchase(order);
            }
            catch (IapRecoveryRequiredException) { status = "구매 기록 복구 필요"; Finish("선택한 저장에 구매 기록이 없습니다. 구매가 반영된 저장을 불러와 주세요."); }
            catch (Exception) { status = "결제 확인·저장 재시도 대기"; Finish("구매 확인 또는 저장을 완료하지 못했습니다. 자동으로 다시 확인합니다."); }
            finally { processing.Remove(transaction); }
        }
        void OnDestroy() {
            if (instance != this) return;
            disposed = true; instance = null; Finish("결제 서비스가 종료되었습니다.");
            if (store == null) return;
            store.OnStoreConnected -= Connected; store.OnStoreDisconnected -= Disconnected;
            store.OnProductsFetched -= ProductsFetched; store.OnProductsFetchFailed -= ProductsFailed;
            store.OnPurchasesFetched -= PurchasesFetched; store.OnPurchasesFetchFailed -= PurchasesFailed;
            store.OnPurchasePending -= Pending; store.OnPurchaseDeferred -= Deferred;
            store.OnPurchaseFailed -= Failed; store.OnPurchaseConfirmed -= Confirmed;
            store.OnAuthAccountChanged -= StoreAccountChanged;
        }
    }
}
