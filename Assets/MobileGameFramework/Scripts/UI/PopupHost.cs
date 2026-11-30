using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    // History retains window instances, preserving scroll positions and input values.
    public sealed class PopupHost : MonoBehaviour
    {
        public GameObject layer;
        public Transform slot;
        public Button backdrop;
        public CanvasGroup lobbyInput;
        public PopupWindow defaultWindow;
        [Min(0)] public float closeDuration = .12f;
        readonly List<PopupWindow> history = new List<PopupWindow>();
        bool busy, closing;
        bool canCancel;
        bool previousInteractable, previousBlocksRaycasts;
        int lastNavigationFrame = -1;
        CancellationTokenSource operation;
        public PopupWindow Current => history.Count == 0 ? null : history[history.Count - 1];
        public int Depth => history.Count;
        public IReadOnlyList<PopupWindow> Windows => history;
        public bool IsBusy => busy || closing;
        public bool NavigationLocked { get; set; }

        void Awake() { backdrop.onClick.AddListener(Back); layer.SetActive(false); }
        void Update() { if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back(); }
        void OnDestroy() { operation?.Cancel(); operation?.Dispose(); }

        public PopupWindow Open(string title, string message = "", PopupWindow prefab = null)
        {
            if (IsBusy) return null;
            if (history.Count == 0) { previousInteractable = lobbyInput.interactable; previousBlocksRaycasts = lobbyInput.blocksRaycasts; }
            if (Current != null) Current.gameObject.SetActive(false);
            layer.SetActive(true);
            lobbyInput.interactable = false;
            lobbyInput.blocksRaycasts = false;
            var window = Instantiate(prefab != null ? prefab : defaultWindow, slot);
            window.gameObject.SetActive(true);
            window.title.text = title;
            window.SetMessage(message);
            history.Add(window);
            window.close.onClick.AddListener(Back);
            window.cancel.onClick.AddListener(Back);
            window.confirm.gameObject.SetActive(false);
            lastNavigationFrame = Time.frameCount;
            return window;
        }

        public void Back()
        {
            if (busy && canCancel) { operation?.Cancel(); return; }
            if (IsBusy || NavigationLocked || Current == null || lastNavigationFrame == Time.frameCount) return;
            lastNavigationFrame = Time.frameCount;
            if (history.Count == 1) { StartCoroutine(CloseLast()); return; }
            var old = Current;
            history.RemoveAt(history.Count - 1);
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
            Current.gameObject.SetActive(true);
            Current.onResume?.Invoke();
        }

        IEnumerator CloseLast()
        {
            closing = true;
            var group = Current.GetComponent<CanvasGroup>();
            if (group == null) group = Current.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            float elapsed = 0;
            while (elapsed < closeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = 1 - Mathf.Clamp01(elapsed / closeDuration);
                yield return null;
            }
            Destroy(Current.gameObject);
            history.Clear();
            layer.SetActive(false);
            lobbyInput.interactable = previousInteractable;
            lobbyInput.blocksRaycasts = previousBlocksRaycasts;
            closing = false;
        }

        public void BindConfirm(PopupWindow window, Func<CancellationToken, Task<string>> action, string label = "확인", int timeoutSeconds = 20, Action onSuccess = null, bool allowCancel = false)
        {
            window.confirm.gameObject.SetActive(true);
            window.SetConfirmLabel(label);
            window.confirm.onClick.AddListener(async () =>
            {
                if (IsBusy || Current != window || !window.confirm.isActiveAndEnabled || !window.confirm.IsInteractable()) return;
                busy = true;
                canCancel = allowCancel;
                window.confirm.interactable = false;
                window.SetConfirmLabel("처리 중…");
                var source = new CancellationTokenSource();
                operation = source;
                try
                {
                    var task = action(source.Token);
                    if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds)), source.Token)) != task)
                    {
                        bool cancelled = source.IsCancellationRequested;
                        source.Cancel();
                        // Observe any late exception. Providers must honor cancellation before committing a change.
                        _ = task.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                        if (window != null) window.SetMessage(cancelled ? "작업이 취소되었습니다." : "응답 시간이 초과되었습니다. 상태를 확인한 뒤 다시 시도해 주세요.");
                    }
                    else
                    {
                        string error = await task;
                        if (source.IsCancellationRequested) { if (window != null) window.SetMessage("작업이 취소되었습니다."); }
                        else if (string.IsNullOrEmpty(error) && window != null)
                        {
                            busy = false; lastNavigationFrame = -1;
                            if (onSuccess != null) onSuccess(); else Back();
                        }
                        else if (window != null) window.SetMessage(error);
                    }
                }
                catch (OperationCanceledException) { if (window != null) window.SetMessage("작업이 취소되었습니다."); }
                catch (Exception) { if (window != null) window.SetMessage("처리하지 못했습니다. 다시 시도해 주세요."); }
                finally
                {
                    source.Dispose(); if (operation == source) operation = null; busy = false; canCancel = false;
                    if (window != null) { window.confirm.interactable = true; window.SetConfirmLabel(label); }
                }
            });
        }
    }
}
