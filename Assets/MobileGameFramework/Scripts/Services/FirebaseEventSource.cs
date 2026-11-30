using System;
using System.IO;
using System.Threading.Tasks;
using Firebase;
using Firebase.RemoteConfig;
namespace MobileGameFramework.Services {
    public sealed class FirebaseEventSource {
        public const int IntervalSeconds=1800;
        readonly string schedulePath;
        FirebaseRemoteConfig config;
        public long NextFetchUtc {get; private set;}
        public bool Due(long now)=>now>=NextFetchUtc;
        public FirebaseEventSource(string directory) {
            schedulePath=Path.Combine(directory,"events-firebase-fetch.txt");
            try { if(File.Exists(schedulePath)) NextFetchUtc=long.Parse(File.ReadAllText(schedulePath)); } catch { }
            // Reject impossible clock values, but do not bypass ordinary restart cooldowns.
            if(NextFetchUtc<0) NextFetchUtc=0;
        }
        public async Task<string> Fetch(long now) {
            if(!Due(now)) return null;
            NextFetchUtc=now+IntervalSeconds;
            Directory.CreateDirectory(Path.GetDirectoryName(schedulePath));
            File.WriteAllText(schedulePath,NextFetchUtc.ToString());
            if(config==null) {
                if(await FirebaseApp.CheckAndFixDependenciesAsync()!=DependencyStatus.Available) throw new InvalidOperationException("Firebase 초기화 실패");
                var candidate=FirebaseRemoteConfig.DefaultInstance;
                await candidate.SetConfigSettingsAsync(new ConfigSettings { MinimumFetchIntervalInMilliseconds=1800000, FetchTimeoutInMilliseconds=15000 });
                config=candidate;
            }
            try { await config.FetchAsync(TimeSpan.FromSeconds(IntervalSeconds)); }
            finally {
                if(config.Info.LastFetchFailureReason==FetchFailureReason.Throttled) {
                    long until=new DateTimeOffset(config.Info.ThrottledEndTime.ToUniversalTime()).ToUnixTimeSeconds();
                    NextFetchUtc=Math.Max(NextFetchUtc,until);
                    File.WriteAllText(schedulePath,NextFetchUtc.ToString());
                }
            }
            if(config.Info.LastFetchStatus!=LastFetchStatus.Success) throw new InvalidOperationException("Firebase 조회 실패 또는 제한");
            await config.ActivateAsync();
            var value=config.GetValue(EventSettings.RemoteConfigParameter);
            if(value.Source!=ValueSource.RemoteValue) throw new InvalidDataException("게시된 이벤트 파라미터 없음");
            return value.StringValue;
        }
    }
}


