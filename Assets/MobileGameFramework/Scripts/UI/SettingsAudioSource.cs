using UnityEngine;
using System.Collections;
namespace MobileGameFramework.UI
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SettingsAudioSource : MonoBehaviour
    {
        public enum Channel { Music, Effects }
        public Channel channel;
        [Range(0, 1)] public float baseVolume = 1;
        LocalProgress progress;
        Coroutine binding;
        void OnEnable() { binding = StartCoroutine(BindProgress()); }
        IEnumerator BindProgress()
        {
            while (progress == null)
            {
                var lobby = FindFirstObjectByType<LobbyController>();
                progress = lobby?.Progress ?? StageSession.Instance?.Progress;
                if (progress == null) yield return null;
            }
            progress.Changed += RefreshVolume;
            RefreshVolume();
        }
        void OnDisable()
        {
            if (binding != null) StopCoroutine(binding);
            binding = null;
            if (progress != null) progress.Changed -= RefreshVolume;
            progress = null;
        }
        void RefreshVolume() { Apply(progress.Data); }
        public void Apply(PlayerProgress data)
        {
            GetComponent<AudioSource>().volume = baseVolume * (channel == Channel.Music ? data.music : data.effects);
        }
    }
}
