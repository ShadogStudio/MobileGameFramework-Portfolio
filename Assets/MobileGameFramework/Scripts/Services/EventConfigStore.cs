using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace MobileGameFramework.Services {
    // Only validated Remote Config JSON reaches this application cache. SDK activation is not trust.
    public sealed class EventConfigStore {
        readonly EventSettings settings; readonly string path;
        public EventDocument Document { get; private set; }
        public string Source { get; private set; }
        public bool IsRemote { get; private set; }
        public EventConfigStore(EventSettings settings, string path) { this.settings=settings; this.path=path; }
        public void Load() {
            foreach (var candidate in new [] { path, path+".bak" }) try {
                if (!File.Exists(candidate)) continue;
                Document=GameEvents.Parse(File.ReadAllText(candidate),settings); IsRemote=true; Source="마지막 정상 Firebase 설정"; return;
            } catch { }
            Document=GameEvents.Parse(settings.defaults.text,settings); Source="내장 기본 설정"; IsRemote=false;
        }
        public static void ValidateTransition(EventDocument previous, EventDocument next) {
            if(previous==null) return;
            if(next.revision<previous.revision) throw new InvalidDataException("이전 revision입니다. 복구할 내용은 새 revision으로 게시하세요.");
            foreach(var old in previous.events) foreach(var entry in next.events)
                if(old.eventId==entry.eventId && old.type!=entry.type) throw new InvalidDataException("기존 eventId의 타입을 변경할 수 없습니다.");
            if(next.revision==previous.revision && JsonUtility.ToJson(previous)!=JsonUtility.ToJson(next))
                throw new InvalidDataException("내용 변경에는 새 revision이 필요합니다.");
        }
        public void Apply(string json) {
            var next=GameEvents.Parse(json,settings);
            if(Document!=null && next.revision<=Document.revision) throw new InvalidDataException("더 최신 버전만 적용할 수 있습니다.");
            ValidateTransition(Document,next); Persist(json,next);
        }
        public void UseRemote(string json) {
            var next=GameEvents.Parse(json,settings);
            if(IsRemote) ValidateTransition(Document,next);
            if(IsRemote && JsonUtility.ToJson(Document)==JsonUtility.ToJson(next)) return;
            Persist(json,next);
        }
        void Persist(string json, EventDocument next) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path+".tmp",json);
            if(File.Exists(path)) File.Replace(path+".tmp",path,path+".bak"); else File.Move(path+".tmp",path);
            Document=next; IsRemote=true; Source="Firebase Remote Config";
        }
    }
}
