using System;
using System.IO;
using MobileGameFramework.UI;
using UnityEngine;

namespace MobileGameFramework.Services
{
    [Serializable]
    public sealed class CloudSaveEnvelope
    {
        public int version = 1;
        public string uid, progress;
        public long savedUtc;
        public static CloudSaveEnvelope Read(string json, string expectedUid)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 1024 * 1024) throw new InvalidDataException("저장 파일 형식이 올바르지 않습니다.");
            var fields = Newtonsoft.Json.Linq.JObject.Parse(json, new Newtonsoft.Json.Linq.JsonLoadSettings {
                DuplicatePropertyNameHandling = Newtonsoft.Json.Linq.DuplicatePropertyNameHandling.Error
            });
            foreach (string required in new[] { "version", "uid", "progress", "savedUtc" })
                if (fields[required] == null) throw new InvalidDataException("저장 파일 필수 항목이 누락되었습니다.");
            var save = JsonUtility.FromJson<CloudSaveEnvelope>(json);
            if (save == null || save.version != 1 || string.IsNullOrEmpty(expectedUid) || save.uid != expectedUid || save.savedUtc < 0 || string.IsNullOrWhiteSpace(save.progress))
                throw new InvalidDataException("저장 파일의 계정 또는 형식을 확인할 수 없습니다.");
            var progress = LocalProgress.ValidateSnapshot(save.progress);
            if (progress.cloudOwner != expectedUid) throw new InvalidDataException("저장 파일 소유자가 다릅니다.");
            return save;
        }
    }
}
