using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace MobileGameFramework.UI
{
    // Add to the game's scene. Game rules decide when to invoke these methods.
    public sealed class GameStageBridge : MonoBehaviour
    {
        public UnityEvent ready = new UnityEvent();
        public UnityEvent cleared = new UnityEvent();
        public UnityEvent<string> failed = new UnityEvent<string>();
        StageSession session;
        bool completed;
        public bool IsReady => session != null && session.Progress != null;
        public PlayerProgress Progress => IsReady ? session.Data : null;
        IEnumerator Start()
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (StageSession.Instance == null && Time.realtimeSinceStartup < deadline) yield return null;
            if (!IsReady) Bind(StageSession.Instance);
        }
        public void Bind(StageSession value)
        {
            if (IsReady) return;
            if (value == null || value.Progress == null) { failed.Invoke("로비에서 시작해 주세요. 연결된 진행도가 없습니다."); return; }
            session = value; ready.Invoke();
        }
        public void CompleteStage()
        {
            if (!IsReady) { failed.Invoke("진행도 연결 전에는 클리어할 수 없습니다."); return; }
            if (completed) return;
            try { session.Complete(); completed = true; }
            catch (Exception) { failed.Invoke("클리어 저장에 실패했습니다. 다시 시도해 주세요."); return; }
            cleared.Invoke();
        }
        public void CompleteAndReturn()
        {
            CompleteStage();
            if (completed) ReturnToLobby();
        }
        public void ReturnToLobby()
        {
            if (!IsReady) { failed.Invoke("로비 연결을 확인해 주세요."); return; }
            try { session.ReturnToLobby(); }
            catch (Exception) { failed.Invoke("로비를 열지 못했습니다. 빌드의 Lobby 씬 등록을 확인해 주세요."); }
        }
    }
}
