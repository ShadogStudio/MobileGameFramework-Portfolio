using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MobileGameFramework.UI
{
    [Serializable] public sealed class EventClaimRecord { public string eventId, occurrenceId, type; public int claimedDays; public long lastClaimDay; }
    [Serializable] public sealed class PurchaseRecord { public string id; public int count; public long lastUtc; }
    [Serializable] public sealed class ItemAmount { public string id; [Min(1)] public int quantity = 1; }
    [Serializable] public sealed class PlayerProgress
    {
        public string playerId = Guid.NewGuid().ToString("N");
        public string nickname = "플레이어";
        public string cloudOwner;
        public int stage = 1, hearts = 5, coins;
        public long nextRecoveryUtc;
        public bool pendingServerSave;
        public long lastServerSaveUtc;
        public float music = 1, effects = 1;
        public bool vibration = true;
        public List<PurchaseRecord> purchases = new List<PurchaseRecord>();
        public List<ItemAmount> inventory = new List<ItemAmount>();
        public List<string> fulfilledIapTransactions = new List<string>();
        public List<EventClaimRecord> eventClaims = new List<EventClaimRecord>();
    }

    public sealed class LocalProgress
    {
        readonly string path;
        readonly HeartRules rules;
        public PlayerProgress Data { get; private set; }
        public event Action Changed;
        public event Action<SaveStatus, string> ServerSaveChanged;
        // Observer failures must not turn an already committed transaction into a retryable failure.
        public Exception LastObserverError { get; private set; }
        public bool ServerSaveConnected => saveToServer != null;
        public bool AccountTransitionLocked { get; private set; }
        public long? LocalFileSavedUtc {
            get { try { return File.Exists(path) ? new DateTimeOffset(File.GetLastWriteTimeUtc(path)).ToUnixTimeSeconds() : (long?)null; } catch { return null; } }
        }
        Func<string, CancellationToken, Task<string>> saveToServer;
        CancellationTokenSource activeSave;
        Task<string> saveTask;
        bool saving;
        int saveRevision, connectionRevision;
        int saveTimeoutSeconds = 20;
        public static long UtcNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public LocalProgress(HeartRules rules, string path)
        {
            this.rules = rules; this.path = path;
            if (rules.Validate() != null) throw new InvalidOperationException(rules.Validate());
            Data = File.Exists(path) ? JsonUtility.FromJson<PlayerProgress>(File.ReadAllText(path)) : new PlayerProgress { hearts = rules.maximum };
            if (Data == null || Data.stage < 1 || Data.hearts < 0 || Data.coins < 0 || string.IsNullOrEmpty(Data.playerId))
                throw new InvalidDataException("기기 저장 데이터를 읽을 수 없습니다. 원본을 보존했습니다.");
            if (Data.purchases == null) Data.purchases = new List<PurchaseRecord>();
            if (Data.inventory == null) Data.inventory = new List<ItemAmount>();
            if (Data.fulfilledIapTransactions == null) Data.fulfilledIapTransactions = new List<string>();
            if (Data.eventClaims == null) Data.eventClaims = new List<EventClaimRecord>();
            ValidateData(Data);
            if (Services.FirebaseAccountService.Instance != null && Services.FirebaseAccountService.Instance.DeletionBlocks(Data.cloudOwner))
                AccountTransitionLocked = true;
            if (!File.Exists(path)) Commit(d => { });
            Recover(UtcNow);
        }
        public void Commit(Action<PlayerProgress> change)
        {
            if (AccountTransitionLocked) throw new InvalidOperationException("계정 전환 중에는 진행도를 변경할 수 없습니다.");
            Persist(change, saveToServer != null || !string.IsNullOrEmpty(Data.cloudOwner));
            if (saveToServer != null) QueueServerSave();
        }
        public static PlayerProgress ValidateSnapshot(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 1024 * 1024) throw new InvalidDataException("저장 데이터 크기 또는 형식이 올바르지 않습니다.");
            var fields = Newtonsoft.Json.Linq.JObject.Parse(json, new Newtonsoft.Json.Linq.JsonLoadSettings {
                DuplicatePropertyNameHandling = Newtonsoft.Json.Linq.DuplicatePropertyNameHandling.Error
            });
            foreach (string required in new[] { "playerId", "nickname", "stage", "hearts", "coins", "nextRecoveryUtc", "purchases", "inventory" })
                if (fields[required] == null || fields[required].Type == Newtonsoft.Json.Linq.JTokenType.Null)
                    throw new InvalidDataException("필수 진행도 항목이 누락되었습니다.");
            var data = JsonUtility.FromJson<PlayerProgress>(json);
            if (data.fulfilledIapTransactions == null) data.fulfilledIapTransactions = new List<string>();
            if (data.eventClaims == null) data.eventClaims = new List<EventClaimRecord>();
            ValidateData(data);
            return data;
        }
        public void ApplySnapshot(string json, string owner)
        {
            var snapshot = ValidateSnapshot(json);
            snapshot.cloudOwner = owner;
            snapshot.pendingServerSave = false;
            // Keep this device's audio/accessibility preferences.
            snapshot.music = Data.music; snapshot.effects = Data.effects; snapshot.vibration = Data.vibration;
            string normalized = JsonUtility.ToJson(snapshot);
            DisableServerSave();
            Commit(data => JsonUtility.FromJsonOverwrite(normalized, data));
        }
        // Freeze mutations before draining the existing save queue. Never discard an unsaved account.
        public async Task<string> PrepareAccountSwitch(string owner, CancellationToken token)
        {
            if (AccountTransitionLocked) return "계정 전환이 이미 진행 중입니다.";
            if (string.IsNullOrEmpty(owner) || Data.cloudOwner != owner || !ServerSaveConnected)
                return "현재 계정의 진행도를 선택하고 서버 저장을 연결한 뒤 전환해 주세요.";
            AccountTransitionLocked = true;
            try {
                token.ThrowIfCancellationRequested();
                string error = await RetryServerSave();
                token.ThrowIfCancellationRequested();
                if (error != null || Data.pendingServerSave || Data.cloudOwner != owner)
                    throw new InvalidOperationException(error ?? "서버 저장 완료를 확인하지 못했습니다.");
                return null;
            }
            catch (Exception) {
                AccountTransitionLocked = false;
                return "서버 저장을 완료하지 못해 계정 전환을 보류했습니다. 기존 데이터와 로그인을 유지합니다.";
            }
        }
        public void CancelAccountSwitch() => AccountTransitionLocked = false;
        // Called only after the deletion workflow verifies completion and the user confirms.
        // The atomic primary-file replacement is the commit point: a restart reads either
        // the locked old owner or the new guest, never a partially combined progress.
        public void StartGuestAfterDeletion(string owner, string reviewedSnapshot)
        {
            if (string.IsNullOrEmpty(owner) || Data.cloudOwner != owner || !AccountTransitionLocked || ServerSaveConnected || saving ||
                JsonUtility.ToJson(Data) != reviewedSnapshot || JsonUtility.ToJson(ValidateSnapshot(File.ReadAllText(path))) != reviewedSnapshot)
                throw new InvalidOperationException("진행도 또는 저장 상태가 변경되었습니다. 삭제 완료 상태와 진행도를 다시 확인해 주세요.");
            var fresh = new PlayerProgress { hearts = rules.maximum, music = Data.music, effects = Data.effects, vibration = Data.vibration };
            string json = JsonUtility.ToJson(fresh);
            ValidateSnapshot(json);
            // Preserve evidence outside the active/rotating save paths, never upload it.
            string archive = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "DeletionArchives", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(archive);
            File.Copy(path, Path.Combine(archive, "progress.json"));
            if (File.Exists(path + ".bak")) File.Copy(path + ".bak", Path.Combine(archive, "previous-backup.json"));
            File.WriteAllText(Path.Combine(archive, "replacement.json"), json);
            File.WriteAllText(path + ".guest.tmp", json);
            // A failure before Replace leaves the old primary save locked and recoverable.
            File.WriteAllText(path + ".bak", json);
            File.Replace(path + ".guest.tmp", path, null);
            Data = fresh;
            AccountTransitionLocked = false;
            if (Changed != null) foreach (Action observer in Changed.GetInvocationList())
                try { observer(); } catch (Exception error) { LastObserverError = error; }
        }
        public void LockAccountTransition() => AccountTransitionLocked = true;
        public bool IsDifferentAccount(string owner) => !string.IsNullOrEmpty(Data.cloudOwner) && Data.cloudOwner != owner;
        public void CompleteAccountSwitch(string json, string owner)
        {
            if (string.IsNullOrEmpty(owner) || !IsDifferentAccount(owner) || Data.pendingServerSave || Data.lastServerSaveUtc <= 0)
                throw new InvalidOperationException("이전 계정의 서버 저장을 먼저 완료해야 합니다.");
            var snapshot = ValidateSnapshot(json);
            if (snapshot.cloudOwner != owner) throw new InvalidDataException("대상 계정이 일치하지 않습니다.");
            snapshot.music = Data.music; snapshot.effects = Data.effects; snapshot.vibration = Data.vibration;
            snapshot.pendingServerSave = false;
            string normalized = JsonUtility.ToJson(snapshot);
            DisableServerSave();
            // Replace only this progress and its rotating backup; the independent IAP journal is untouched.
            File.WriteAllText(path + ".tmp", normalized);
            File.WriteAllText(path + ".bak", normalized);
            File.Replace(path + ".tmp", path, null);
            Data = snapshot;
            AccountTransitionLocked = false;
            if (Changed != null)
                foreach (Action observer in Changed.GetInvocationList())
                    try { observer(); } catch (Exception error) { LastObserverError = error; }
        }
        static void ValidateData(PlayerProgress data)
        {
            bool valid = data != null && data.stage >= 1 && data.hearts >= 0 && data.coins >= 0 &&
                !string.IsNullOrWhiteSpace(data.playerId) && data.nextRecoveryUtc >= 0 && data.lastServerSaveUtc >= 0 &&
                !float.IsNaN(data.music) && data.music >= 0 && data.music <= 1 &&
                !float.IsNaN(data.effects) && data.effects >= 0 && data.effects <= 1 &&
                data.purchases != null && data.inventory != null;
            if (!valid) throw new InvalidDataException("진행도 데이터가 올바르지 않습니다. 기존 저장을 보존했습니다.");
            var ids = new HashSet<string>();
            foreach (var record in data.purchases)
                if (record == null || string.IsNullOrWhiteSpace(record.id) || !ids.Add(record.id) || record.count < 0 || record.lastUtc < 0)
                    throw new InvalidDataException("구매 기록이 올바르지 않습니다. 기존 저장을 보존했습니다.");
            ids.Clear();
            foreach (var item in data.inventory)
                if (item == null || string.IsNullOrWhiteSpace(item.id) || !ids.Add(item.id) || item.quantity < 0)
                    throw new InvalidDataException("보유 항목이 올바르지 않습니다. 기존 저장을 보존했습니다.");
            ids.Clear();
            if (data.fulfilledIapTransactions == null) throw new InvalidDataException("결제 기록이 누락되었습니다.");
            foreach (string transaction in data.fulfilledIapTransactions)
                if (string.IsNullOrWhiteSpace(transaction) || !ids.Add(transaction)) throw new InvalidDataException("결제 기록이 올바르지 않습니다.");
            ids.Clear();
            if (data.eventClaims == null) throw new InvalidDataException("이벤트 기록이 누락되었습니다.");
            foreach (var record in data.eventClaims)
                if (record == null || !Services.GameEvents.Id(record.eventId) || !Services.GameEvents.Id(record.occurrenceId) ||
                    !ids.Add(record.eventId + ":" + record.occurrenceId) || record.claimedDays < 1 || record.lastClaimDay < 0 ||
                    (record.type == "attendance_7day" ? record.claimedDays > 7 :
                     (record.type != "one_time_gift" && record.type != "stage_milestone") || record.claimedDays != 1))
                    throw new InvalidDataException("이벤트 수령 기록이 올바르지 않습니다.");
        }
        void Persist(Action<PlayerProgress> change, bool pending)
        {
            var previous = JsonUtility.ToJson(Data);
            try
            {
                change(Data);
                if (pending) Data.pendingServerSave = true;
                ValidateData(Data);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path + ".tmp", JsonUtility.ToJson(Data));
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
            }
            catch { Data = JsonUtility.FromJson<PlayerProgress>(previous); throw; }
            if (Changed != null)
                foreach (Action observer in Changed.GetInvocationList())
                    try { observer(); } catch (Exception error) { LastObserverError = error; }
        }
        void NotifyServerSave(SaveStatus status, string message)
        {
            if (ServerSaveChanged == null) return;
            foreach (Action<SaveStatus, string> observer in ServerSaveChanged.GetInvocationList())
                try { observer(status, message); } catch (Exception error) { LastObserverError = error; }
        }
        // Call only after account lookup and any device/server conflict have been resolved.
        // No provider is selected here; the callback receives an immutable JSON snapshot.
        public Task<string> EnableServerSave(Func<string, CancellationToken, Task<string>> save, int timeoutSeconds = 20)
        {
            DisableServerSave();
            saveToServer = save ?? throw new ArgumentNullException(nameof(save));
            saveTimeoutSeconds = Math.Max(1, timeoutSeconds);
            Persist(d => { }, true);
            return QueueServerSave();
        }
        public void DisableServerSave()
        {
            connectionRevision++;
            activeSave?.Cancel();
            saveToServer = null;
            saving = false;
        }
        public Task<string> RetryServerSave() => saveToServer == null ? Task.FromResult("서버 저장이 연결되지 않았습니다.") : QueueServerSave();
        Task<string> QueueServerSave()
        {
            saveRevision++;
            if (!saving)
            {
                saving = true;
                saveTask = DrainServerSave(connectionRevision, saveToServer);
            }
            return saveTask;
        }
        async Task<string> DrainServerSave(int connection, Func<string, CancellationToken, Task<string>> save)
        {
            // Publish saveTask before calling a synchronous integration callback.
            await Task.Delay(150);
            try
            {
                while (connection == connectionRevision)
                {
                    int revision = saveRevision;
                    NotifyServerSave(SaveStatus.Saving, null);
                    if (connection != connectionRevision) return "저장 연결이 변경되었습니다.";
                    string error = null;
                    using (var source = new CancellationTokenSource())
                    {
                        activeSave = source;
                        try
                        {
                            var task = save(JsonUtility.ToJson(Data), source.Token);
                            if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(saveTimeoutSeconds), source.Token)) != task)
                            {
                                source.Cancel();
                                _ = task.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                                error = "서버 저장 시간이 초과되었습니다. 기기 데이터는 보관되어 있습니다.";
                            }
                            else error = await task;
                        }
                        catch (OperationCanceledException) { error = "서버 저장이 취소되었습니다. 기기 데이터는 보관되어 있습니다."; }
                        catch (Exception) { error = "서버 저장에 실패했습니다. 다시 시도해 주세요."; }
                        finally { if (activeSave == source) activeSave = null; }
                    }
                    if (connection != connectionRevision) return "저장 연결이 변경되었습니다.";
                    if (!string.IsNullOrEmpty(error)) { NotifyServerSave(SaveStatus.Failed, error); return error; }
                    if (revision != saveRevision) { await Task.Delay(150); continue; }
                    try { Persist(d => { d.pendingServerSave = false; d.lastServerSaveUtc = UtcNow; }, false); }
                    catch (Exception) { error = "서버 저장 결과를 기기에 기록하지 못했습니다. 다시 시도해 주세요."; NotifyServerSave(SaveStatus.Failed, error); return error; }
                    if (connection != connectionRevision) return "저장 연결이 변경되었습니다.";
                    if (revision != saveRevision) { await Task.Delay(150); continue; }
                    NotifyServerSave(SaveStatus.Saved, null);
                    if (connection != connectionRevision) return "저장 연결이 변경되었습니다.";
                    if (revision != saveRevision) { await Task.Delay(150); continue; }
                    return null;
                }
                return "저장 연결이 변경되었습니다.";
            }
            finally { if (connection == connectionRevision) saving = false; }
        }
        public void Recover(long now)
        {
            if (AccountTransitionLocked) return;
            if (!rules.enabledHearts || !rules.recover || Data.hearts >= rules.maximum)
            { if (Data.nextRecoveryUtc != 0) Commit(d => d.nextRecoveryUtc = 0); return; }
            if (Data.nextRecoveryUtc == 0) { Commit(d => d.nextRecoveryUtc = now + rules.intervalMinutes * 60L); return; }
            if (now < Data.nextRecoveryUtc) return;
            Commit(d => {
                long count = (now - d.nextRecoveryUtc) / (rules.intervalMinutes * 60L) + 1;
                long needed = ((long)rules.maximum - d.hearts + rules.recoveryAmount - 1) / rules.recoveryAmount;
                count = Math.Min(count, needed);
                d.hearts = (int)Math.Min(rules.maximum, d.hearts + count * rules.recoveryAmount);
                d.nextRecoveryUtc = d.hearts >= rules.maximum ? 0 : d.nextRecoveryUtc + count * rules.intervalMinutes * 60L;
            });
        }
        public string HeartLabel(long now)
        {
            string label = Data.hearts + "/" + rules.maximum;
            if (!rules.recover) return label;
            if (Data.hearts >= rules.maximum) return label + "  가득";
            var remaining = TimeSpan.FromSeconds(Math.Max(0, Data.nextRecoveryUtc - now));
            return label + "  " + (int)remaining.TotalMinutes + ":" + remaining.Seconds.ToString("00");
        }
        public string CheckStart() => AccountTransitionLocked ? "계정 전환을 완료해 주세요." : rules.enabledHearts && Data.hearts < rules.startCost ? "하트가 부족합니다." : null;
        public void ConsumeStart()
        {
            if (CheckStart() != null) throw new InvalidOperationException(CheckStart());
            Commit(d => {
                if (rules.enabledHearts) d.hearts -= rules.startCost;
                if (rules.enabledHearts && rules.recover && d.hearts < rules.maximum && d.nextRecoveryUtc == 0)
                    d.nextRecoveryUtc = UtcNow + rules.intervalMinutes * 60L;
            });
        }
        public string CheckReward(int hearts, int coins)
        {
            if (AccountTransitionLocked) return "계정 전환을 완료해 주세요.";
            if (hearts < 0 || coins < 0 || (long)Data.hearts + hearts > int.MaxValue || (long)Data.coins + coins > int.MaxValue) return "지급 수량이 올바르지 않습니다.";
            if (hearts > 0 && !rules.allowOverflow && (long)Data.hearts + hearts > rules.maximum) return "하트 보유 한도를 초과합니다. 보상은 소비되지 않았습니다.";
            return null;
        }
    }
}
