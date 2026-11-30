using System;
using UnityEngine;
namespace MobileGameFramework.UI
{
    public enum SaveStatus { DeviceOnly, Saving, Saved, Pending, Failed, Conflict }
    public enum AuthenticationStatus { Idle, SigningIn, Connected, Cancelled, Failed }
    [Serializable] public sealed class LoginMethodPresentation { public string id, label; public Sprite logo; }
    // UI state supplied by the game's chosen integration. Authentication never implies saved progress.
    [Serializable] public sealed class AccountPresentation
    {
        public bool connected;
        public string accountLabel;
        public string[] loginMethods = Array.Empty<string>();
        public LoginMethodPresentation[] providers = Array.Empty<LoginMethodPresentation>();
        public AuthenticationStatus authentication;
        public string authenticationMessage, deviceSavedAt, serverSavedAt;
        public bool canSafelyUnlink;
        public SaveStatus saveStatus;
        public string deviceProgress, serverProgress, lastSync;
        public string deletionMessage;
        public bool deletionOperation, deletionCanQuery, deletionCanRetry;
        public bool deletionCanStartGuest;
        [NonSerialized] public Func<AccountDataChoice> captureDataChoice;
    }
}
