using System;
using System.Linq;
using UnityEngine;
namespace MobileGameFramework.UI
{
    // A read-only review snapshot; creating or displaying it never writes progress.
    public sealed class AccountDataChoice
    {
        readonly string deviceJson;
        public readonly string TargetUid, TargetLabel, DeviceSummary, ServerSummary, DeviceTime, ServerTime;
        public readonly bool HasServer, CanUseDevice, DevicePending;
        public AccountDataChoice(string uid, string label, LocalProgress device, string serverJson, long serverUtc)
        {
            TargetUid = uid; TargetLabel = Safe(label);
            deviceJson = JsonUtility.ToJson(device.Data);
            var data = LocalProgress.ValidateSnapshot(deviceJson);
            HasServer = serverJson != null;
            var server = HasServer ? LocalProgress.ValidateSnapshot(serverJson) : null;
            if (server != null && server.cloudOwner != uid) throw new InvalidOperationException("서버 저장의 계정이 다릅니다.");
            CanUseDevice = !string.IsNullOrEmpty(uid) && (string.IsNullOrEmpty(data.cloudOwner) || data.cloudOwner == uid);
            DevicePending = data.pendingServerSave;
            DeviceSummary = "소유: " + (string.IsNullOrEmpty(data.cloudOwner) ? "게스트" : data.cloudOwner == uid ? "대상 계정" : "다른 계정 (이전 불가)") + "\n" + Describe(data);
            ServerSummary = server == null ? "저장 없음 · 새 진행도로 시작할 수 있습니다." : Describe(server);
            DeviceTime = Time(device.LocalFileSavedUtc);
            ServerTime = server == null ? "저장 없음" : Time(serverUtc);
        }
        public bool Matches(LocalProgress device) => device != null && deviceJson == JsonUtility.ToJson(device.Data);
        public string Overview => "대상 계정: " + TargetLabel + "\n계정 ID: " + Safe(TargetUid) +
            "\n\n[기기 진행도]\n" + DeviceSummary + "\n기기 파일 저장 시각: " + DeviceTime +
            "\n서버 반영 상태: " + (DevicePending ? "미저장 변경 있음" : "이 정보만으로 서버와 동일함을 보장하지 않습니다.") +
            "\n\n[대상 계정의 서버 진행도]\n" + ServerSummary + "\n저장본 기록 시각: " + ServerTime +
            "\n\n두 진행도는 합산하지 않습니다. 저장 시각만으로 더 좋은 진행도를 자동 선택하지 않습니다.";
        public string DeviceButton => HasServer ? "기기 진행도로 서버 교체" : "기기 진행도를 계정에 저장";
        public string ServerButton => HasServer ? "서버 진행도로 기기 교체" : "새 진행도로 시작";
        public string ConfirmLabel(bool server) => server ? (HasServer ? "기기 진행도 교체" : "기기 진행도 지우고 시작") : (HasServer ? "서버 저장 덮어쓰기" : "계정에 저장");
        public string Confirmation(bool server)
        {
            string outcome = server
                ? (HasServer ? "선택: 서버 진행도\n이 기기의 현재 닉네임·스테이지·재화·아이템·이벤트 수령 기록·구매 반영 기록을 위 서버 진행도로 교체합니다. 기기에만 있던 내용은 새 진행도에 남지 않습니다."
                    : "선택: 새 진행도\n서버에 저장이 없습니다. 이 기기의 현재 닉네임·스테이지·재화·아이템·이벤트 수령 기록·구매 반영 기록을 새 진행도로 교체합니다.")
                : (HasServer ? "선택: 기기 진행도\n대상 계정의 기존 서버 닉네임·스테이지·재화·아이템·이벤트 수령 기록·구매 반영 기록을 위 기기 진행도로 덮어씁니다. 서버에만 있던 내용은 새 저장본에 남지 않습니다."
                    : "선택: 기기 진행도\n대상 계정에 서버 저장이 없어 현재 기기 진행도를 처음 저장합니다. 기존 서버 진행도를 덮어쓰지 않습니다.");
            return Overview + "\n\n[적용 결과]\n" + outcome +
                "\n\n기기 음량·효과음·진동과 별도 결제 중복 방지 원장은 유지합니다. 구매 반영 기록이 원장과 다르면 자동 재지급 대신 복구가 필요할 수 있습니다.\n취소하면 변경하지 않습니다.";
        }
        public static string Safe(string text) => (text ?? "확인 불가").Replace("<", "＜").Replace(">", "＞").Replace('\r', ' ').Replace('\n', ' ');
        public static string Time(long? seconds)
        {
            if (!seconds.HasValue || seconds.Value <= 0) return "확인 불가 (기록 없음)";
            try { return DateTimeOffset.FromUnixTimeSeconds(seconds.Value).ToOffset(TimeSpan.FromHours(9)).ToString("yyyy-MM-dd HH:mm:ss") + " (한국 시간)"; }
            catch (ArgumentOutOfRangeException) { return "확인 불가 (잘못된 시각)"; }
        }
        static string Describe(PlayerProgress data)
        {
            var items = data.inventory.Select(i => Safe(i.id) + " × " + i.quantity).ToArray();
            string inventory = items.Length == 0 ? "없음" : string.Join(", ", items.Take(6)) + (items.Length > 6 ? " 외 " + (items.Length - 6) + "종" : "");
            return "닉네임: " + Safe(data.nickname) + "\n스테이지 " + data.stage + " · 코인 " + data.coins + " · 하트 " + data.hearts +
                "\n아이템: " + inventory + "\n이벤트 수령 기록: " + data.eventClaims.Count + "회차 / 수령 단계 " + data.eventClaims.Sum(e => e.claimedDays) +
                "\n구매 반영 기록: " + data.fulfilledIapTransactions.Count + "건 · 상품 구매 기록 " + data.purchases.Count + "종";
        }
    }
}
