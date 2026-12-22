#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ModularMovement
{
    // Presents loading and the host's synchronized round-start countdown.
    [DisallowMultipleComponent, RequireComponent(typeof(LobbySession))]
    public sealed class LobbyLoadingScreen : MonoBehaviour
    {
        [SerializeField] private HudLoadingScreen view;
        [SerializeField] private AudioClip levelStartSound;
        private LobbySession session;
        private NetworkManager manager;
        private bool transition, localReady;
        private double presentedGo;
        private PlayerInputActions blockedInput;
        private bool previouslyBlocked;
        private EventSystem blockedEvents;
        private bool previouslyNavigating;

        private void Awake() => session = GetComponent<LobbySession>();

        private void Update()
        {
            if (manager == null && session.IsSpawned)
            {
                manager = session.NetworkManager;
                manager.SceneManager.OnSceneEvent += OnSceneEvent;
            }
            bool connected = session.IsSpawned && manager != null && manager.IsListening;
            bool visible = connected && (transition || session.IsLoading);
            if (view != null) view.Present(visible, localReady);
            int? countdown = connected && !visible && !session.IsLobby && session.PlayerCount >= 2
                ? GetCountdown() : null;
            if (view != null) view.PresentCountdown(countdown);
            if (visible || countdown.GetValueOrDefault() > 0) BlockLocalControls(); else RestoreLocalControls();
        }

        private int? GetCountdown()
        {
            double start = session.RoundStartTime;
            if (start <= 0) return null;
            double remaining = start - manager.ServerTime.Time;
            if (remaining > 0) return Mathf.Clamp(Mathf.CeilToInt((float)remaining), 1, 3);
            if (remaining <= -0.75) return null;
            if (presentedGo != start)
            {
                presentedGo = start;
                MenuAudioSettings.Instance?.PlayEffect(levelStartSound);
            }
            return 0;
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            switch (sceneEvent.SceneEventType)
            {
                case SceneEventType.Load:
                    transition = true;
                    localReady = false;
                    if (view != null)
                    {
                        view.PresentCountdown(null);
                        view.Present(true, false);
                    }
                    BlockLocalControls();
                    break;
                case SceneEventType.LoadComplete:
                    if (sceneEvent.ClientId == manager.LocalClientId) localReady = true;
                    break;
                case SceneEventType.LoadEventCompleted:
                    transition = false;
                    break;
            }
        }

        private void BlockLocalControls()
        {
            // Scene UI and its EventSystem can be replaced while the overlay survives.
            if (EventSystem.current != blockedEvents)
            {
                RestoreNavigation();
                blockedEvents = EventSystem.current;
                if (blockedEvents != null)
                {
                    previouslyNavigating = blockedEvents.sendNavigationEvents;
                    blockedEvents.SetSelectedGameObject(null);
                    blockedEvents.sendNavigationEvents = false;
                }
            }
            if (blockedInput != null || manager.LocalClient?.PlayerObject == null) return;
            // Release the result screen's local input lock before remembering the loading lock's prior state.
            foreach (var result in FindObjectsByType<HudServiceResultScreen>()) result.DismissForSceneChange();
            foreach (var menu in FindObjectsByType<HudGameMenu>())
                if (menu.IsOpen) menu.Dismiss();
            blockedInput = manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>();
            if (blockedInput == null) return;
            previouslyBlocked = blockedInput.ControlsBlocked;
            blockedInput.SetControlsBlocked(true);
        }

        private void RestoreNavigation()
        {
            if (blockedEvents != null) blockedEvents.sendNavigationEvents = previouslyNavigating;
            blockedEvents = null;
        }

        private void RestoreLocalControls()
        {
            if (blockedInput != null) blockedInput.SetControlsBlocked(previouslyBlocked);
            blockedInput = null;
            RestoreNavigation();
        }

        private void OnDisable()
        {
            if (manager != null && manager.SceneManager != null)
                manager.SceneManager.OnSceneEvent -= OnSceneEvent;
            manager = null;
            transition = localReady = false;
            presentedGo = 0;
            if (view != null)
            {
                view.PresentCountdown(null);
                view.Present(false, false);
            }
            RestoreLocalControls();
        }
    }
}
#endif
