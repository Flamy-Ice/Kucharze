#if KUCHARZE_ONLINE
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Shows the selected level and the server's ready-player count on the lobby noticeboard.
    [DisallowMultipleComponent, RequireComponent(typeof(TextMeshPro))]
    public sealed class LobbyReadinessSign : MonoBehaviour
    {
        private TMP_Text label;
        private LobbyConnectionView view;

        private void Awake() => label = GetComponent<TextMeshPro>();

        private void LateUpdate()
        {
            if (label == null) return;
            if (view == null && NetworkManager.Singleton != null)
                view = NetworkManager.Singleton.GetComponent<LobbyConnectionView>();
            LobbySession session = view != null ? view.Session : null;
            int total = Mathf.Max(LobbySession.MinimumPlayers, session != null ? session.PlayerCount : 0);
            int ready = session != null ? session.ReadyCount : 0;
            LobbyLevelSelection selection = session != null ? session.LevelSelection : null;
            string level = selection != null && selection.HasSelection ? selection.GetTitle(selection.SelectedIndex) : "None";
            string text = "Selected: " + level + "\n" + ready + "/" + total + " ready";
            if (label.text != text) label.text = text;
        }
    }
}
#endif
