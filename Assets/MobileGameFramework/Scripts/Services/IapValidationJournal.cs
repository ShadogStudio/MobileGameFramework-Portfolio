using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace MobileGameFramework.Services {
    public sealed class IapRecoveryRequiredException : InvalidOperationException {
        public IapRecoveryRequiredException() : base("선택한 저장에 구매 반영 기록이 없습니다. 구매 기록 복구가 필요합니다.") { }
    }
    [Serializable] public sealed class IapValidationRecord {
        public string key, uid, productId, endpoint;
        public int coins;
        public bool awaitingServer, grantStarted, granted;
    }
    [Serializable] public sealed class IapValidationRecords { public List<IapValidationRecord> records = new List<IapValidationRecord>(); }
    // Separate from selectable progress. No raw receipt, login token or server key is stored here.
    // Corruption fails closed; using an older journal could replay a previously delivered purchase.
    public sealed class IapValidationJournal {
        readonly string path;
        readonly IapValidationRecords data;
        public IapValidationJournal(string path) {
            this.path=path;
            data=File.Exists(path) ? JsonUtility.FromJson<IapValidationRecords>(File.ReadAllText(path)) : new IapValidationRecords();
            if(data?.records==null) throw new InvalidDataException("구매 기록 복구 필요");
            var keys=new HashSet<string>();
            foreach(var r in data.records) if(r==null || string.IsNullOrEmpty(r.key) || string.IsNullOrEmpty(r.uid) || !keys.Add(r.key) || r.coins<=0) throw new InvalidDataException("구매 기록 복구 필요");
        }
        public IapValidationRecord Find(string key) => data.records.Find(r=>r.key==key);
        public void Save(IapValidationRecord record) {
            var old=Find(record.key);
            if(old!=null) data.records.Remove(old);
            // Keep a separate copy so callers cannot mutate the committed in-memory state.
            var copy=JsonUtility.FromJson<IapValidationRecord>(JsonUtility.ToJson(record));
            data.records.Add(copy);
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(data));
                if(File.Exists(path)) File.Replace(path+".tmp",path,null); else File.Move(path+".tmp",path);
            } catch { data.records.Remove(copy); if(old!=null)data.records.Add(old); throw; }
        }
        public static void CheckBinding(IapValidationRecord r,string uid,string productId,int coins) {
            if(r!=null && (r.uid!=uid || r.productId!=productId || r.coins!=coins)) throw new InvalidOperationException("구매 소유자 또는 보상 설정 변경");
        }
        public static void CheckProgress(IapValidationRecord r,bool hasMarker) {
            if(r!=null && r.grantStarted && !hasMarker) throw new IapRecoveryRequiredException();
        }
    }
}
