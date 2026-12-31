#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Lights the floor circles that the server reports as occupied.
    [DisallowMultipleComponent]
    public sealed class LobbyReadySpotView : MonoBehaviour
    {
        [SerializeField, Tooltip("One highlight renderer per ready spot, in the same order as Lobby Layout.")]
        private Renderer[] highlights = Array.Empty<Renderer>();
        private LobbyConnectionView view;

        private void LateUpdate()
        {
            if (view == null && NetworkManager.Singleton != null)
                view = NetworkManager.Singleton.GetComponent<LobbyConnectionView>();
            LobbySession session = view != null ? view.Session : null;
            ShowHighlights(session != null && session.IsLobby && !session.IsLoading ? session : null);
        }

        private void OnDisable() => ShowHighlights(null);

        private void ShowHighlights(LobbySession session)
        {
            for (int index = 0; index < highlights.Length; index++)
            {
                Renderer highlight = highlights[index];
                if (highlight == null) continue;
                bool occupied = session != null && session.IsReadySpotOccupied(index);
                if (highlight.enabled != occupied) highlight.enabled = occupied;
            }
        }
    }
}
#endif
