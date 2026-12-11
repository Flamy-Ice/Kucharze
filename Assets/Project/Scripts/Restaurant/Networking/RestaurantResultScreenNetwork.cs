#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Connects the local result UI to replicated service state and the persistent session's validated choices.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantServiceShift))]
    public sealed class RestaurantResultScreenNetwork : MonoBehaviour
    {
        [SerializeField] private HudServiceResultScreen gameOverPrefab, victoryPrefab;
        private RestaurantServiceShift shift;
        private LobbyResultActions actions;
        private HudServiceResultScreen screen;
        private PlayerInputActions blockedInput;
        private bool previouslyBlocked;
        private RestaurantServiceHud legacyHud;

        private void Awake() => shift = GetComponent<RestaurantServiceShift>();
        private void Update()
        {
            if (actions == null) actions = FindAnyObjectByType<LobbyResultActions>();
            if (actions == null || !actions.IsSpawned) return;
            if (legacyHud == null) legacyHud = FindAnyObjectByType<RestaurantServiceHud>();
            if (legacyHud != null) legacyHud.ExternalResults = true;
            var manager = actions.NetworkManager;
            var session = actions.GetComponent<LobbySession>();
            var loading = FindAnyObjectByType<HudLoadingScreen>();
            if (!shift.IsFinished || !actions.ResultsAvailable || session.IsLoading || session.IsLobby || loading != null && loading.IsVisible)
            { Hide(); return; }
            if (screen == null)
            {
                foreach (var menu in FindObjectsByType<HudGameMenu>()) if (menu.IsOpen) menu.Close();
                var prefab = shift.Status == RestaurantServiceStatus.Failed ? gameOverPrefab : victoryPrefab;
                if (prefab == null) return;
                screen = Instantiate(prefab);
                screen.LobbyRequested += Back;
                screen.RetryRequested += Retry;
                screen.LeaveRequested += Leave;
                screen.SceneChangeRequested += Hide;
                var player = manager.LocalClient?.PlayerObject;
                if (player != null) blockedInput = player.GetComponent<PlayerInputActions>();
                if (blockedInput != null)
                { previouslyBlocked = blockedInput.ControlsBlocked; blockedInput.SetControlsBlocked(true); }
            }
            float duration = shift.Variant != null ? shift.Variant.DurationSeconds : 180;
            int seconds = Mathf.FloorToInt(Mathf.Max(0, duration - shift.RemainingSeconds));
            string reason = shift.Status == RestaurantServiceStatus.Completed ? "ALL GUESTS SERVED"
                : shift.Failure == RestaurantServiceFailure.Queue ? "THE QUEUE LOST ITS PATIENCE"
                : shift.Failure == RestaurantServiceFailure.TakingOrder ? "A GUEST WAS WAITING TO ORDER" : "A GUEST WAITED TOO LONG FOR FOOD";
            screen.Present(actions.EarnedCoins, shift.Completed, (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00"),
                reason, actions.RetryCount, session.PlayerCount, actions.HasVoted(manager.LocalClientId));
        }

        private void Back() => actions.BackToLobbyRpc();
        private void Retry() => actions.RetryRpc();
        private void Leave()
        {
            var manager = actions.NetworkManager;
            Hide();
            if (manager.TryGetComponent(out RelayConnection connection)) connection.Disconnect();
            else manager.Shutdown();
        }
        private void Hide()
        {
            if (screen != null)
            {
                screen.LobbyRequested -= Back; screen.RetryRequested -= Retry; screen.LeaveRequested -= Leave;
                screen.SceneChangeRequested -= Hide;
                Destroy(screen.gameObject);
                screen = null;
            }
            if (blockedInput != null) blockedInput.SetControlsBlocked(previouslyBlocked);
            blockedInput = null;
        }
        private void OnDisable()
        {
            Hide();
            if (legacyHud != null) legacyHud.ExternalResults = false;
        }
    }
}
#endif
