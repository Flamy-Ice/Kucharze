#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ModularMovement
{
    // Keeps a local overlay on the persistent session until NGO finishes loading every peer.
    [DisallowMultipleComponent, RequireComponent(typeof(LobbySession))]
    public sealed class LobbyLoadingScreen : MonoBehaviour
    {
        [SerializeField] private HudLoadingScreen view;
        private LobbySession session;
        private NetworkManager manager;
        private bool transition, localReady;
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
            bool visible = session.IsSpawned && manager != null && manager.IsListening
                && (transition || session.IsLoading);
            if (view != null) view.Present(visible, localReady);
            if (visible) BlockLocalControls(); else RestoreLocalControls();
        }

        private void OnSceneEvent(SceneEvent sceneEvent)
        {
            switch (sceneEvent.SceneEventType)
            {
                case SceneEventType.Load:
                    transition = true;
                    localReady = false;
                    if (view != null) view.Present(true, false);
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
                if (menu.IsOpen) menu.Close();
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
            if (view != null) view.Present(false, false);
            RestoreLocalControls();
        }
    }
}
#endif
