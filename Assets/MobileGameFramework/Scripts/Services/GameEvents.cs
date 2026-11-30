using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MobileGameFramework.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;
using UnityEngine;

namespace MobileGameFramework.Services
{
    [Serializable] public sealed class EventReward { public string kind, itemId; public int amount; }
    [Serializable] public sealed class EventDay { public int day; public string imageId = ""; public EventReward[] rewards; }
    [Serializable] public sealed class GameEvent {
        [NonSerialized, JsonIgnore] public bool unmapped;
        public string eventId, occurrenceId, type, title, description, startAtUtc, endAtUtc, iconKey;
        public string imageId = "";
        public bool enabled; public int sortOrder, targetStage;
        public EventReward[] rewards; public EventDay[] days;
    }
    [Serializable] public sealed class EventDocument {
        public int schemaVersion; public long revision; public string updatedAtUtc, timeZone;
        public GameEvent[] events;
    }
    [Serializable] public sealed class EventItem { public string id, title; }
    public static class GameEvents
    {
        public static long Utc(string value) {
            if (value == null || !value.EndsWith("Z", StringComparison.Ordinal) || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var date)) throw new InvalidDataException("UTC 날짜 형식 오류");
            return date.ToUnixTimeSeconds();
        }
        public static long KoreanDay(long utc) => (utc + 9 * 3600) / 86400;
        public static EventDocument Parse(string json, EventSettings settings) {
            if (string.IsNullOrWhiteSpace(json) || Encoding.UTF8.GetByteCount(json) > 262144) throw new InvalidDataException("이벤트 문서 크기 오류");
            using var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None };
            var root = Newtonsoft.Json.Linq.JObject.Load(reader, new Newtonsoft.Json.Linq.JsonLoadSettings {
                DuplicatePropertyNameHandling = Newtonsoft.Json.Linq.DuplicatePropertyNameHandling.Error });
            if (reader.Read()) throw new InvalidDataException("문서 뒤에 추가 데이터가 있습니다.");
            Require(root, "schemaVersion", JTokenType.Integer); Require(root, "revision", JTokenType.Integer);
            Require(root, "events", JTokenType.Array); Require(root, "updatedAtUtc", JTokenType.String); Require(root, "timeZone", JTokenType.String);
            foreach (var entry in (JArray)root["events"]) {
                OptionalImage(entry);
                foreach (string field in new[] { "eventId", "occurrenceId", "type", "title", "description", "startAtUtc", "endAtUtc", "iconKey" }) Require(entry, field, JTokenType.String);
                Require(entry, "enabled", JTokenType.Boolean); Require(entry, "sortOrder", JTokenType.Integer);
                if ((string)entry["type"] == "stage_milestone") Require(entry, "targetStage", JTokenType.Integer);
                if ((string)entry["type"] == "attendance_7day") {
                    Require(entry, "days", JTokenType.Array);
                    foreach (var day in (JArray)entry["days"]) { Require(day, "day", JTokenType.Integer); OptionalImage(day); RewardShape(day); }
                } else RewardShape(entry);
            }
            var doc = root.ToObject<EventDocument>(JsonSerializer.Create(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Error }));
            if (doc == null || doc.schemaVersion != 1 || doc.revision < 0 || doc.revision > 9007199254740991 || doc.timeZone != "Asia/Seoul" || doc.events == null || doc.events.Length > 100)
                throw new InvalidDataException("지원하지 않는 이벤트 문서");
            Utc(doc.updatedAtUtc);
            var ids = new HashSet<string>();
            var enabledIds = new HashSet<string>(); var types = new Dictionary<string, string>();
            foreach (var e in doc.events) {
                if (e == null || !Id(e.eventId) || !Id(e.occurrenceId) || !ids.Add(e.eventId + ":" + e.occurrenceId)) throw new InvalidDataException("이벤트 ID 오류");
                if ((e.enabled && !enabledIds.Add(e.eventId)) || (types.TryGetValue(e.eventId, out var type) && type != e.type)) throw new InvalidDataException("회차/타입 오류");
                types[e.eventId] = e.type;
                if (string.IsNullOrWhiteSpace(e.title) || e.title.Length > 120 || e.description == null || e.description.Length > 2000 || e.sortOrder < -10000 || e.sortOrder > 10000 ||
                    Utc(e.startAtUtc) < 1577836800 || Utc(e.endAtUtc) >= 4133980800 || Utc(e.startAtUtc) >= Utc(e.endAtUtc)) throw new InvalidDataException("이벤트 내용/기간 오류");
                if (!Id(e.iconKey)) throw new InvalidDataException("아이콘 ID 오류");
                e.unmapped = !settings.iconKeys.Contains(e.iconKey);
                if (e.type == "attendance_7day") {
                    if (e.days == null || e.days.Length != 7 || e.days.Select(d => d?.day ?? 0).Distinct().Count() != 7 ||
                        e.days.Any(d => d == null || d.day < 1 || d.day > 7) || (e.rewards?.Length ?? 0) != 0 || e.targetStage != 0)
                        throw new InvalidDataException("7일 출석 구성 오류");
                    foreach (var d in e.days) ValidateRewards(d.rewards, settings);
                }
                else if (e.type == "one_time_gift" || e.type == "stage_milestone") {
                    if ((e.days?.Length ?? 0) != 0 || (e.type == "stage_milestone" ? e.targetStage < 1 || e.targetStage > 1000000 : e.targetStage != 0))
                        throw new InvalidDataException("이벤트 조건 오류");
                    ValidateRewards(e.rewards, settings);
                }
                else throw new InvalidDataException("지원하지 않는 이벤트 타입");
                var allRewards = e.type == "attendance_7day" ? e.days.SelectMany(d => d.rewards) : e.rewards;
                e.unmapped |= allRewards.Any(r => r.kind == "item" && !settings.items.Any(i => i.id == r.itemId));
            }
            return doc;
        }
        public static bool Id(string id) => id != null && Regex.IsMatch(id, "^[a-zA-Z0-9_-]{1,64}$");
        static void OptionalImage(JToken token) {
            var value = token["imageId"];
            if (value == null) return;
            if (value.Type != JTokenType.String || ((string)value != "" && !Id((string)value)))
                throw new InvalidDataException("이미지 ID 오류: imageId는 빈 문자열 또는 영문/숫자/_/- 1~64자여야 합니다.");
        }
        public static void ValidatePublishingImages(EventDocument doc, EventSettings settings) {
            var ids = new HashSet<string>();
            foreach (var binding in settings.images ?? Array.Empty<EventIconBinding>())
                if (binding == null || !Id(binding.id) || !ids.Add(binding.id) || binding.sprite == null)
                    throw new InvalidDataException("이미지 등록 ID·중복·Sprite 연결을 확인하세요.");
            foreach (var e in doc.events) {
                var used = new[] { e.imageId }.Concat((e.days ?? Array.Empty<EventDay>()).Select(d => d.imageId));
                foreach (var id in used)
                    if (!string.IsNullOrEmpty(id) && settings.FindImage(id) == null)
                        throw new InvalidDataException("등록되지 않은 이벤트 이미지 ID: " + id);
            }
        }
        static void Require(JToken token, string field, JTokenType type) { if (!(token is JObject obj) || obj[field]?.Type != type) throw new InvalidDataException("필수 필드 형식 오류: " + field); }
        static void RewardShape(JToken token) {
            Require(token, "rewards", JTokenType.Array);
            foreach (var r in (JArray)token["rewards"]) { Require(r, "kind", JTokenType.String); Require(r, "amount", JTokenType.Integer); if ((string)r["kind"] == "item") Require(r, "itemId", JTokenType.String); }
        }
        static void ValidateRewards(EventReward[] rewards, EventSettings settings) {
            if (rewards == null || rewards.Length < 1 || rewards.Length > 20) throw new InvalidDataException("보상 개수 오류");
            foreach (var r in rewards) {
                if (r == null || r.amount < 1 || r.amount > 100000000) throw new InvalidDataException("보상 수량 오류");
                if (r.kind == "item") { if (!Id(r.itemId)) throw new InvalidDataException("아이템 ID 오류"); }
                else if ((r.kind != "coins" && r.kind != "hearts") || !string.IsNullOrEmpty(r.itemId)) throw new InvalidDataException("보상 종류 오류");
            }
        }
        public static EventClaimRecord Record(GameEvent e, PlayerProgress data) => data.eventClaims.FirstOrDefault(r => r.eventId == e.eventId && r.occurrenceId == e.occurrenceId);
        public static EventStatus State(GameEvent e, PlayerProgress data, long now) {
            if (!e.enabled || now >= Utc(e.endAtUtc)) return EventStatus.Ended;
            if (now < Utc(e.startAtUtc)) return EventStatus.Upcoming;
            if (e.unmapped) return EventStatus.Active;
            var record = Record(e, data);
            if (record != null && record.type != e.type) return EventStatus.Ended;
            if (record != null && (e.type != "attendance_7day" || record.claimedDays >= 7)) return EventStatus.Claimed;
            if (e.type == "attendance_7day" && record != null && KoreanDay(now) <= record.lastClaimDay) return EventStatus.Active;
            if (e.type == "stage_milestone" && data.stage < e.targetStage) return EventStatus.Active;
            return EventStatus.Claimable;
        }
        public static string Claim(GameEvent e, LocalProgress progress, HeartRules hearts, long now) {
            if (State(e, progress.Data, now) != EventStatus.Claimable) return "현재 수령할 수 없습니다. 날짜·조건·수령 상태를 확인해 주세요.";
            int next = (Record(e, progress.Data)?.claimedDays ?? 0) + 1;
            var rewards = e.type == "attendance_7day" ? e.days.Single(d => d.day == next).rewards : e.rewards;
            long heartTotal = rewards.Where(r => r.kind == "hearts").Sum(r => (long)r.amount);
            if (heartTotal > 0 && !hearts.allowOverflow && progress.Data.hearts + heartTotal > hearts.maximum)
                return "하트 보유 한도를 초과합니다. 보상은 수령 처리되지 않았습니다.";
            progress.Commit(data => {
                // Rewards and claim receipt are committed in the same atomic local save.
                if (State(e, data, now) != EventStatus.Claimable) throw new InvalidOperationException("이미 처리된 보상");
                foreach (var r in rewards) {
                    if (r.kind == "coins") data.coins = checked(data.coins + r.amount);
                    else if (r.kind == "hearts") data.hearts = checked(data.hearts + r.amount);
                    else {
                        var item = data.inventory.FirstOrDefault(i => i.id == r.itemId);
                        if (item == null) { item = new ItemAmount { id = r.itemId, quantity = 0 }; data.inventory.Add(item); }
                        item.quantity = checked(item.quantity + r.amount);
                    }
                }
                var record = Record(e, data);
                if (record == null) { record = new EventClaimRecord { eventId = e.eventId, occurrenceId = e.occurrenceId, type = e.type }; data.eventClaims.Add(record); }
                record.claimedDays = next; record.lastClaimDay = KoreanDay(now);
            });
            return null;
        }
        public static string RewardText(EventReward[] rewards, EventSettings settings) => string.Join(" + ", rewards.Select(r =>
            (r.kind == "coins" ? "코인" : r.kind == "hearts" ? "하트" : settings.items.FirstOrDefault(i => i.id == r.itemId)?.title ?? "확인할 수 없는 아이템") + " " + r.amount));
        public static string Safe(string text) => (text ?? "").Replace("<", "＜").Replace(">", "＞");
    }
}
