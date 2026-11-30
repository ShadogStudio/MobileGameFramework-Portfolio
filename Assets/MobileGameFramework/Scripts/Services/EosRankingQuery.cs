using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Epic.OnlineServices;
using Epic.OnlineServices.Leaderboards;
using PlayEveryWare.EpicOnlineServices;
using MobileGameFramework.UI;

namespace MobileGameFramework.Services
{
    public static class EosRankingQuery
    {
        // EOS has one rank cache. Hold the gate through the native callback, even after caller cancellation.
        static readonly SemaphoreSlim cache = new SemaphoreSlim(1, 1);
        public static async Task<RankingPresentation> ReadAsync(string board, ProductUserId player, int limit, CancellationToken token)
        {
            await cache.WaitAsync(token);
            var completion = new TaskCompletionSource<RankingPresentation>(TaskCreationOptions.RunContinuationsAsynchronously);
            try {
                token.ThrowIfCancellationRequested();
                var api = EOSManager.Instance.GetEOSLeaderboardsInterface();
                var options = new QueryLeaderboardRanksOptions { LeaderboardId = board, LocalUserId = player };
                api.QueryLeaderboardRanks(ref options, null, (ref OnQueryLeaderboardRanksCompleteCallbackInfo result) => {
                    try {
                        if (result.ResultCode != Result.Success) throw new InvalidOperationException("EOS ranking: " + result.ResultCode);
                        var countOptions = new GetLeaderboardRecordCountOptions();
                        uint count = api.GetLeaderboardRecordCount(ref countOptions);
                        var rows = new List<RankingEntry>();
                        for (uint i = 0; i < Math.Min(count, (uint)Math.Max(1, Math.Min(10, limit))); i++) {
                            var copy = new CopyLeaderboardRecordByIndexOptions { LeaderboardRecordIndex = i };
                            var status = api.CopyLeaderboardRecordByIndex(ref copy, out var record);
                            if (status != Result.Success || !record.HasValue) throw new InvalidOperationException("EOS rank copy failed");
                            rows.Add(Convert(record.Value));
                        }
                        var ownOptions = new CopyLeaderboardRecordByUserIdOptions { UserId = player };
                        var ownResult = api.CopyLeaderboardRecordByUserId(ref ownOptions, out var own);
                        if (ownResult != Result.Success && ownResult != Result.NotFound) throw new InvalidOperationException("EOS own rank failed");
                        completion.TrySetResult(new RankingPresentation {
                            status = RankingStatus.Ready, localPlayerId = player.ToString(), entries = rows.ToArray(),
                            ownRecord = ownResult == Result.Success && own.HasValue ? Convert(own.Value) : null,
                            message = ownResult == Result.NotFound ? "조회 가능한 집계 범위에 내 기록이 없습니다. 집계 반영에는 시간이 걸릴 수 있습니다." : ""
                        });
                    }
                    catch (Exception error) { completion.TrySetException(error); }
                    finally { cache.Release(); }
                });
            }
            catch { cache.Release(); throw; }
            using (token.Register(() => completion.TrySetCanceled())) return await completion.Task;
        }
        static RankingEntry Convert(LeaderboardRecord record) => new RankingEntry {
            rank = checked((int)record.Rank), playerId = record.UserId.ToString(), score = record.Score,
            // The OpenID display claim can contain a Firebase UID. Never display it as a nickname.
            nickname = "플레이어"
        };
    }
}
