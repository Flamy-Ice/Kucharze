#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Plays local sounds for Relay failures and other players joining or leaving the party.
    [DisallowMultipleComponent, RequireComponent(typeof(NetworkManager), typeof(RelayConnection))]
    public sealed class LobbyConnectionAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip connectionError;
        [SerializeField] private AudioClip playerJoin;
        [SerializeField] private AudioClip playerLeave;
        private NetworkManager manager;
        private RelayConnection connection;

        private void OnEnable()
        {
            manager = GetComponent<NetworkManager>();
            connection = GetComponent<RelayConnection>();
            manager.OnConnectionEvent += OnConnectionEvent;
            connection.ConnectionFailed += OnConnectionFailed;
        }

        private void OnDisable()
        {
            manager.OnConnectionEvent -= OnConnectionEvent;
            connection.ConnectionFailed -= OnConnectionFailed;
        }

        private void OnConnectionFailed() => MenuAudioSettings.Instance?.PlayEffect(connectionError);

        // The player object supplies the roster's Loading... row before the nickname arrives.
        internal void OnPlayerLoading(LobbyPlayerNickname player)
        {
            if (!isActiveAndEnabled || player.IsOwner || player.Nickname != LobbyPlayerNickname.LoadingName) return;
            MenuAudioSettings.Instance?.PlayEffect(playerJoin);
        }

        private void OnConnectionEvent(NetworkManager network, ConnectionEventData change)
        {
            if (network.ShutdownInProgress || change.ClientId == network.LocalClientId) return;
            switch (change.EventType)
            {
                case ConnectionEvent.ClientDisconnected when network.IsServer:
                case ConnectionEvent.PeerDisconnected:
                    MenuAudioSettings.Instance?.PlayEffect(playerLeave);
                    break;
            }
        }
    }
}
#endif
