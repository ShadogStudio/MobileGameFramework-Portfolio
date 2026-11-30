using System;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace MobileGameFramework.UI
{
    // The game calls Complete after its own clear condition; no battle rules are assumed.
    public sealed class StageSession : MonoBehaviour
    {
        public static StageSession Instance { get; private set; }
        static LocalProgress returningProgress;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; returningProgress = null; }
        public static LocalProgress TakeReturnedProgress()
        {
            var value = returningProgress; returningProgress = null; return value;
        }
        LocalProgress progress;
        public LocalProgress Progress => progress;
        public PlayerProgress Data => progress?.Data;
        bool finished, returning;
        public void Initialize(LocalProgress value) { progress = value; Instance = this; DontDestroyOnLoad(gameObject); }
        public void Complete()
        {
            if (finished) return;
            finished = true;
            try { progress.Commit(d => d.stage = checked(d.stage + 1)); }
            catch { finished = false; throw; }
        }
        public void ReturnToLobby()
        {
            if (returning) return;
            returning = true;
            returningProgress = progress;
            try { SceneManager.LoadScene("Lobby"); Destroy(gameObject); }
            catch { returningProgress = null; returning = false; throw; }
        }
        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
