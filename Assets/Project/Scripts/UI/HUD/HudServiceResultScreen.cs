using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModularMovement
{
    // Displays supplied result values and emits button choices without owning match or network rules.
    public sealed class HudServiceResultScreen : MonoBehaviour
    {
        [SerializeField] private Button lobbyButton, retryButton, leaveButton;
        [SerializeField] private TMP_Text retryCaption, voteStatus, money, guests, timeWorked, detail;
        public event Action LobbyRequested, RetryRequested, LeaveRequested;
        public event Action SceneChangeRequested;
        public void DismissForSceneChange() => SceneChangeRequested?.Invoke();

        private void OnEnable()
        {
            if (lobbyButton != null) lobbyButton.onClick.AddListener(Lobby);
            if (retryButton != null) retryButton.onClick.AddListener(Retry);
            if (leaveButton != null) leaveButton.onClick.AddListener(Leave);
        }
        private void OnDisable()
        {
            if (lobbyButton != null) lobbyButton.onClick.RemoveListener(Lobby);
            if (retryButton != null) retryButton.onClick.RemoveListener(Retry);
            if (leaveButton != null) leaveButton.onClick.RemoveListener(Leave);
        }
        private void Lobby() => LobbyRequested?.Invoke();
        private void Retry() => RetryRequested?.Invoke();
        private void Leave() => LeaveRequested?.Invoke();

        public void Present(int earnedCoins, int served, string elapsed, string reason, int votes, int players, bool voted)
        {
            if (money != null) money.text = "+" + Mathf.Clamp(earnedCoins, 0, 99).ToString();
            if (guests != null) guests.text = served.ToString();
            if (timeWorked != null) timeWorked.text = elapsed;
            if (detail != null) detail.text = reason;
            if (retryCaption != null) retryCaption.text = voted ? "READY!" : "TRY AGAIN";
            if (voteStatus != null)
            {
                voteStatus.gameObject.SetActive(players > 0);
                voteStatus.text = "RETRY: " + votes + " / " + players + " READY";
            }
            if (retryButton != null) retryButton.interactable = !voted;
        }

        private void LateUpdate()
        {
            if (!MenuInputMode.ReadNavigationInput() || EventSystem.current == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            var control = selected != null ? selected.GetComponent<Selectable>() : null;
            if (control != null && control.IsActive() && control.IsInteractable() && control.transform.IsChildOf(transform)) return;
            var first = retryButton != null && retryButton.IsInteractable() ? retryButton : lobbyButton;
            if (first != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }
}
