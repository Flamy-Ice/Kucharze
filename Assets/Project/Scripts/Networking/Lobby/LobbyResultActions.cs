#if KUCHARZE_ONLINE
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Validates result-screen choices on the server and requires the whole connected crew to retry.
    [DisallowMultipleComponent, RequireComponent(typeof(LobbySession))]
    public sealed class LobbyResultActions : NetworkBehaviour
    {
        private NetworkList<ulong> retryVotes;
        private readonly NetworkVariable<bool> available = new NetworkVariable<bool>();
        private readonly NetworkVariable<int> earned = new NetworkVariable<int>();
        private LobbySession session;
        private RestaurantServiceShift shift;
        private bool retryQueued, lobbyQueued;
        public bool ResultsAvailable => IsSpawned && available.Value;
        public int EarnedCoins => earned.Value;
        public int RetryCount => retryVotes.Count;
        public bool HasVoted(ulong clientId) => retryVotes.Contains(clientId);

        private void Awake()
        {
            session = GetComponent<LobbySession>();
            retryVotes = new NetworkList<ulong>();
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;
            if (session.IsLoading || session.IsLobby)
            {
                available.Value = false;
                if (retryVotes.Count != 0) retryVotes.Clear();
                earned.Value = 0;
                shift = null;
                retryQueued = lobbyQueued = false;
                return;
            }
            if (shift == null)
            {
                shift = FindAnyObjectByType<RestaurantServiceShift>();
            }
            if (shift == null || !shift.IsFinished) return;
            if (!available.Value)
            {
                earned.Value = shift.Status == RestaurantServiceStatus.Completed && shift.Variant != null
                    ? shift.Variant.VictoryCoins : 0;
                if (earned.Value > 0)
                    CreditVictoryRpc(new FixedString64Bytes(System.Guid.NewGuid().ToString("N")), earned.Value);
                available.Value = true;
            }
            // Votes belong to current peers only; disconnecting never leaves a stale required vote.
            for (int i = retryVotes.Count - 1; i >= 0; i--)
                if (!NetworkManager.ConnectedClients.ContainsKey(retryVotes[i])) retryVotes.RemoveAt(i);
            if (!retryQueued && !lobbyQueued && shift.Status == RestaurantServiceStatus.Failed
                && NetworkManager.ConnectedClients.Count >= 2 && retryVotes.Count == NetworkManager.ConnectedClients.Count)
                retryQueued = session.RestartCurrentLevel();
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void CreditVictoryRpc(FixedString64Bytes round, int amount)
        {
            PersonalCoinSave.Credit(round.ToString(), amount);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RetryRpc(RpcParams rpc = default)
        {
            ulong sender = rpc.Receive.SenderClientId;
            if (!CanChoose(sender) || retryQueued || lobbyQueued || shift.Status != RestaurantServiceStatus.Failed) return;
            if (!retryVotes.Contains(sender)) retryVotes.Add(sender);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void BackToLobbyRpc(RpcParams rpc = default)
        {
            if (!CanChoose(rpc.Receive.SenderClientId) || lobbyQueued) return;
            // A lobby choice overrides a retry that has been queued but has not started loading.
            lobbyQueued = true;
            session.ReturnToLobby();
        }

        private bool CanChoose(ulong sender) => ResultsAvailable && !session.IsLoading && !session.IsLobby
            && shift != null && shift.IsFinished && NetworkManager.ConnectedClients.ContainsKey(sender);
    }
}
#endif
