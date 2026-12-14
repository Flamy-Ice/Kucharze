#if KUCHARZE_ONLINE
using UnityEngine;

namespace ModularMovement
{
    // Freezes finished-round world time on every peer while UI and networking keep using unscaled time.
    [DisallowMultipleComponent, RequireComponent(typeof(LobbyResultActions), typeof(LobbySession))]
    public sealed class LobbyResultPause : MonoBehaviour
    {
        private LobbyResultActions actions;
        private LobbySession session;
        private bool paused;
        private float previousScale;

        private void Awake()
        {
            actions = GetComponent<LobbyResultActions>();
            session = GetComponent<LobbySession>();
        }

        private void Update()
        {
            bool shouldPause = actions.IsSpawned && actions.ResultsAvailable && !session.IsLoading && !session.IsLobby;
            if (shouldPause == paused) return;
            if (shouldPause)
            {
                previousScale = Time.timeScale;
                paused = true;
                Time.timeScale = 0;
                session.SetResultPaused(true);
            }
            else Release();
        }

        private void Release()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = previousScale;
            session.SetResultPaused(false);
        }

        private void OnDisable() => Release();
    }
}
#endif
