#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        private const string MainMenu = "Assets/Project/Scenes/Debug/Kuba/Main Menu.unity";

        private void Awake() => shift = GetComponent<RestaurantServiceShift>();
        private void Update()
        {
            if (actions == null) actions = FindAnyObjectByType<LobbyResultActions>();
            if (!shift.IsFinished) { Hide(); return; }

            bool online = actions != null && actions.IsSpawned;
            var manager = online ? actions.NetworkManager : NetworkManager.Singleton;
            var session = online ? actions.GetComponent<LobbySession>() : null;
            var loading = FindAnyObjectByType<HudLoadingScreen>();
            if (online && (!actions.ResultsAvailable || session.IsLoading || session.IsLobby || loading != null && loading.IsVisible)
                || !online && (manager != null && manager.IsListening || !shift.HasAuthority))
            { Hide(); return; }

            if (screen == null)
            {
                foreach (var menu in FindObjectsByType<HudGameMenu>()) if (menu.IsOpen) menu.Dismiss();
                var prefab = shift.Status == RestaurantServiceStatus.Failed ? gameOverPrefab : victoryPrefab;
                if (prefab == null) return;
                screen = Instantiate(prefab);
                screen.LobbyRequested += Back;
                screen.RetryRequested += Retry;
                screen.LeaveRequested += Leave;
                screen.SceneChangeRequested += Hide;
                var player = online ? manager.LocalClient?.PlayerObject : null;
                blockedInput = online ? (player != null ? player.GetComponent<PlayerInputActions>() : null)
                    : FindAnyObjectByType<PlayerInputActions>();
                if (blockedInput != null)
                { previouslyBlocked = blockedInput.ControlsBlocked; blockedInput.SetControlsBlocked(true); }
            }
            float duration = shift.Variant != null ? shift.Variant.DurationSeconds : 180;
            int seconds = Mathf.FloorToInt(Mathf.Max(0, duration - shift.RemainingSeconds));
            string reason = shift.Status == RestaurantServiceStatus.Completed ? "ALL GUESTS SERVED"
                : shift.Failure == RestaurantServiceFailure.Queue ? "THE QUEUE LOST ITS PATIENCE"
                : shift.Failure == RestaurantServiceFailure.TakingOrder ? "A GUEST WAS WAITING TO ORDER" : "A GUEST WAITED TOO LONG FOR FOOD";
            screen.Present(online ? actions.EarnedCoins : 0, shift.Completed, (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00"),
                reason, online ? actions.RetryCount : 0, online ? session.PlayerCount : 0, online && actions.HasVoted(manager.LocalClientId));
        }

        private void Back()
        {
            if (actions != null && actions.IsSpawned) actions.BackToLobbyRpc();
            else LoadLocal(MainMenu);
        }

        private void Retry()
        {
            if (actions != null && actions.IsSpawned) actions.RetryRpc();
            else LoadLocal(gameObject.scene.path);
        }

        private void LoadLocal(string path)
        {
            Hide();
            SceneManager.LoadScene(path);
        }
        private void Leave()
        {
            if (actions == null || !actions.IsSpawned) { LoadLocal(MainMenu); return; }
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
        private void OnDisable() => Hide();
    }
}
#endif
