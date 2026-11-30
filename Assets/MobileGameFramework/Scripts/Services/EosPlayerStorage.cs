using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using Epic.OnlineServices.PlayerDataStorage;
using PlayEveryWare.EpicOnlineServices;
using UnityEngine;

namespace MobileGameFramework.Services
{
    public sealed class EosPlayerStorage
    {
        const string Filename = "progress-v1.json";
        const int MaxBytes = 1024 * 1024;
        ProductUserId player;
        string firebaseUid;
        readonly SemaphoreSlim operations = new SemaphoreSlim(1, 1);
        ConnectInterface Connect => EOSManager.Instance.GetEOSConnectInterface();
        PlayerDataStorageInterface Storage => EOSManager.Instance.GetPlayerDataStorageInterface();

        static TaskCompletionSource<T> Completion<T>() => new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        static void Check(Result result) { if (result != Result.Success) throw new IOException("EOS: " + result); }

        public async Task ConnectAsync(FirebaseAccountService account, string uid, CancellationToken token)
        { await GetPlayerAsync(account, uid, token); }

        public async Task<ProductUserId> GetPlayerAsync(FirebaseAccountService account, string uid, CancellationToken token)
        {
            await operations.WaitAsync(token);
            try { await Authenticate(account, uid, token); return player; }
            finally { operations.Release(); }
        }

        async Task Authenticate(FirebaseAccountService account, string uid, CancellationToken token)
        {
            if (account.DeletionBlocks(uid)) throw new OperationCanceledException();
            token.ThrowIfCancellationRequested();
            if (account.User?.UserId != uid) throw new OperationCanceledException();
            if (UnityEngine.Object.FindFirstObjectByType<EOSManager>() == null)
                new GameObject("EOSManager").AddComponent<EOSManager>();
            if (Connect == null) throw new InvalidOperationException("EOS 초기화 실패");
            if (player != null && firebaseUid != uid) {
                // Only local SDK cache, never DeleteFile or server account data.
                // All storage operations share the semaphore, so our transfers have drained.
                var cleared = Completion<Result>();
                var clear = new DeleteCacheOptions { LocalUserId = player };
                Check(Storage.DeleteCache(ref clear, null,
                    (ref DeleteCacheCallbackInfo result) => cleared.TrySetResult(result.ResultCode)));
                using (token.Register(() => cleared.TrySetCanceled())) Check(await cleared.Task);
                token.ThrowIfCancellationRequested();
            }
            string idToken = await account.GetIdTokenAsync();
            token.ThrowIfCancellationRequested();
            if (account.User?.UserId != uid) throw new OperationCanceledException();
            var completion = Completion<LoginCallbackInfo>();
            var options = new LoginOptions { Credentials = new Credentials { Type = ExternalCredentialType.OpenidAccessToken, Token = idToken } };
            Connect.Login(ref options, null, (ref LoginCallbackInfo result) => completion.TrySetResult(result));
            LoginCallbackInfo login;
            using (token.Register(() => completion.TrySetCanceled())) login = await completion.Task;
            token.ThrowIfCancellationRequested();
            if (account.User?.UserId != uid) throw new OperationCanceledException();
            if (login.ResultCode == Result.InvalidUser)
            {
                var created = Completion<CreateUserCallbackInfo>();
                var create = new CreateUserOptions { ContinuanceToken = login.ContinuanceToken };
                Connect.CreateUser(ref create, null, (ref CreateUserCallbackInfo result) => created.TrySetResult(result));
                CreateUserCallbackInfo result;
                using (token.Register(() => created.TrySetCanceled())) result = await created.Task;
                token.ThrowIfCancellationRequested();
                Check(result.ResultCode);
                player = result.LocalUserId;
            }
            else { Check(login.ResultCode); player = login.LocalUserId; }
            if (account.User?.UserId != uid) throw new OperationCanceledException();
            firebaseUid = uid;
        }

        public async Task<string> ReadAsync(string uid, CancellationToken token)
        {
            await operations.WaitAsync(token);
            try
            {
                if (player == null || firebaseUid != uid) throw new InvalidOperationException("EOS 계정 확인 필요");
                var queried = Completion<Result>();
                var query = new QueryFileOptions { LocalUserId = player, Filename = Filename };
                Storage.QueryFile(ref query, null, (ref QueryFileCallbackInfo result) => queried.TrySetResult(result.ResultCode));
                Result exists;
                using (token.Register(() => queried.TrySetCanceled())) exists = await queried.Task;
                token.ThrowIfCancellationRequested();
                if (exists == Result.NotFound) return null;
                Check(exists); // Network/auth failures never mean "no save".
                var done = Completion<Result>();
                var bytes = new MemoryStream();
                var read = new ReadFileOptions {
                    LocalUserId = player, Filename = Filename, ReadChunkLengthBytes = 64 * 1024,
                    ReadFileDataCallback = (ref ReadFileDataCallbackInfo data) => {
                        if (token.IsCancellationRequested) return ReadResult.CancelRequest;
                        if (data.TotalFileSizeBytes > MaxBytes || bytes.Length + data.DataChunk.Count > MaxBytes) return ReadResult.FailRequest;
                        bytes.Write(data.DataChunk.Array, data.DataChunk.Offset, data.DataChunk.Count);
                        return ReadResult.ContinueReading;
                    }
                };
                var transfer = Storage.ReadFile(ref read, null, (ref ReadFileCallbackInfo result) => done.TrySetResult(result.ResultCode));
                if (transfer == null) throw new IOException("EOS 다운로드 시작 실패");
                try {
                    using (token.Register(() => done.TrySetCanceled())) Check(await done.Task);
                    token.ThrowIfCancellationRequested();
                    return new UTF8Encoding(false, true).GetString(bytes.ToArray());
                }
                finally { if (token.IsCancellationRequested) transfer.CancelRequest(); transfer.Release(); }
            }
            finally { operations.Release(); }
        }

        public async Task WriteAsync(FirebaseAccountService account, string uid, string json, CancellationToken token)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            if (bytes.Length > MaxBytes) throw new IOException("저장 데이터 크기 초과");
            await operations.WaitAsync(token);
            try
            {
                // Renew EOS credentials before each upload; Firebase caches/refreshes its ID token.
                await Authenticate(account, uid, token);
                int offset = 0;
                var done = Completion<Result>();
                var write = new WriteFileOptions {
                    LocalUserId = player, Filename = Filename, ChunkLengthBytes = 64 * 1024,
                    WriteFileDataCallback = (ref WriteFileDataCallbackInfo data, out ArraySegment<byte> chunk) => {
                        chunk = default;
                        if (token.IsCancellationRequested || account.User?.UserId != uid || account.DeletionBlocks(uid)) return WriteResult.CancelRequest;
                        int length = Math.Min(bytes.Length - offset, (int)data.DataBufferLengthBytes);
                        chunk = new ArraySegment<byte>(bytes, offset, length);
                        offset += length;
                        return offset == bytes.Length ? WriteResult.CompleteRequest : WriteResult.ContinueWriting;
                    }
                };
                var transfer = Storage.WriteFile(ref write, null, (ref WriteFileCallbackInfo result) => done.TrySetResult(result.ResultCode));
                if (transfer == null) throw new IOException("EOS 업로드 시작 실패");
                try {
                    using (token.Register(() => done.TrySetCanceled())) Check(await done.Task);
                    token.ThrowIfCancellationRequested();
                }
                finally { if (token.IsCancellationRequested) transfer.CancelRequest(); transfer.Release(); }
            }
            finally { operations.Release(); }
        }
    }
}
