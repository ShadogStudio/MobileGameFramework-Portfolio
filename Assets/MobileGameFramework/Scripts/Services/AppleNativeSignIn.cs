using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MobileGameFramework.Services
{
    public sealed class AppleNativeSignIn : MonoBehaviour
    {
        public sealed class Result { public string idToken, rawNonce; }
        static AppleNativeSignIn instance;
        TaskCompletionSource<Result> pending;
        string nonce;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void MGFAppleSignIn(string hashedNonce);
#endif
        public static Task<Result> SignIn()
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (instance == null)
            {
                instance = new GameObject("MGFAppleSignIn").AddComponent<AppleNativeSignIn>();
                DontDestroyOnLoad(instance.gameObject);
            }
            if (instance.pending != null) throw new InvalidOperationException("Apple login already running");
            var bytes = new byte[32];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            instance.nonce = Convert.ToBase64String(bytes);
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(instance.nonce))).Replace("-", "").ToLowerInvariant();
            instance.pending = new TaskCompletionSource<Result>();
            var task = instance.pending.Task;
            MGFAppleSignIn(hash);
            return task;
#else
            return Task.FromException<Result>(new PlatformNotSupportedException("iOS device required"));
#endif
        }
        // Native callbacks must survive IL2CPP stripping.
        [UnityEngine.Scripting.Preserve]
        public void Complete(string idToken)
        {
            var completion = pending; pending = null;
            if (string.IsNullOrEmpty(idToken)) completion?.TrySetException(new InvalidOperationException("Apple token missing"));
            else completion?.TrySetResult(new Result { idToken = idToken, rawNonce = nonce });
            nonce = null;
        }
        [UnityEngine.Scripting.Preserve]
        public void Fail(string code)
        {
            var completion = pending; pending = null; nonce = null;
            if (code == "cancelled") completion?.TrySetCanceled();
            else completion?.TrySetException(new InvalidOperationException("Apple login failed"));
        }
        void OnDestroy() { pending?.TrySetCanceled(); if (instance == this) instance = null; }
    }
}
