#if KUCHARZE_ONLINE
using System;
using System.IO;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace ModularMovement
{
    // Checks real host/client item transfers only when explicit test arguments are present.
    public sealed class RestaurantInteractionSmokeProbe : MonoBehaviour
    {
        private sealed class ForwardInput : IPlayerInputSource
        {
            public PlayerInputSnapshot ReadInput() => new PlayerInputSnapshot { Move = Vector2.up };
        }
        private sealed class PushInput : IPlayerInputSource
        {
            public PlayerInputSnapshot ReadInput() => new PlayerInputSnapshot { Move = Vector2.right, DashAvailable = true, DashPressCount = 1 };
        }
        private sealed class IdleInput : IPlayerInputSource
        {
            public PlayerInputSnapshot ReadInput() => default;
        }
        private float pushStarted = -1;
        private NetworkManager manager;
        private RestaurantStation supply, firstCounter, secondCounter;
        private string role;
        private float started, phaseTime, nextRequest, finishedAt = -1;
        private int phase;
        private bool hostTook, hostPlaced, raced;
        private ulong firstItem, secondItem;
        private ulong initialClientItem;
        private int supplyStep;
        private ulong returnedItem;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            string mode = args.Contains("-kucharze-restaurant-host") ? "host" : args.Contains("-kucharze-restaurant-client") ? "client" : null;
            if (mode == null) return;
            var probe = new GameObject("Explicit Restaurant Network Probe").AddComponent<RestaurantInteractionSmokeProbe>();
            probe.role = mode; probe.started = Time.realtimeSinceStartup;
            Application.runInBackground = true;
        }

        private void Update()
        {
            try { Check(); }
            catch (Exception exception) { Finish("FAILED: " + exception, 1); }
        }

        private void Check()
        {
            if (Time.realtimeSinceStartup - started > 45) throw new InvalidOperationException("Interaction network test timed out; phase=" + phase);
            if (finishedAt >= 0)
            {
                if (pushStarted >= 0) { CheckPush(); return; }
                if (Time.realtimeSinceStartup - finishedAt > (role == "host" ? 2 : 0.8f))
                {
                    foreach (var actor in FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(item => item.IsSpawned))
                    {
                        PlayerStates state = actor.GetComponent<PlayerStates>();
                        PlayerAnimation animation = actor.GetComponent<PlayerAnimation>();
                        Require(state.RequestedHorizontalVelocity.magnitude > 1 && !state.IsMoving
                            && animation.CurrentState == PlayerAnimation.RunState, "Blocked locomotion intent was not presented on " + role);
                        Require(Mathf.Abs(animation.ResolvedAnimator.GetFloat(PlayerAnimation.RunSpeedParameterName) - 1) < 0.001f,
                            "Collision slowed network animation on " + role);
                    }
                    pushStarted = Time.realtimeSinceStartup;
                    if (role == "host")
                    {
                        manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
                        var players = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(item => item.IsSpawned).OrderBy(item => item.OwnerClientId).ToArray();
                        Place(players[0], new Vector3(-3, 1.08f, -4));
                        Place(players[1], new Vector3(-0.5f, 1.08f, -4));
                    }
                }
                return;
            }
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>();
                if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7799);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            if (manager.LocalClient == null || manager.LocalClient.PlayerObject == null) return;
            RestaurantPlayerInteractionNetwork[] actors = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(actor => actor.IsSpawned).OrderBy(actor => actor.OwnerClientId).ToArray();
            if (actors.Length != 2) return;
            if (supply == null)
            {
                RestaurantStation[] stations = FindObjectsByType<RestaurantStation>();
                supply = stations.Single(station => station.Kind == RestaurantStationKind.IngredientSupply && station.SuppliedIngredient != null && station.SuppliedIngredient.Identifier == 1);
                RestaurantStation[] counters = stations.Where(station => station.Kind == RestaurantStationKind.Counter && Mathf.Abs(station.transform.position.z) < 0.1f)
                    .OrderBy(station => station.transform.position.x).ToArray();
                Require(counters.Length >= 2, "Two island counters are needed.");
                firstCounter = counters[0]; secondCounter = counters[1];
            }
            var owner = manager.LocalClient.PlayerObject.GetComponent<RestaurantPlayerInteractionNetwork>();
            if (role == "host") HostCheck(actors, owner); else ClientCheck(actors, owner);
        }

        private void CheckPush()
        {
            var players = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(item => item.IsSpawned).OrderBy(item => item.OwnerClientId).ToArray();
            if (players.Length != 2) return;
            float elapsed = Time.realtimeSinceStartup - pushStarted;
            if (role == "client" && Mathf.Abs(players[1].transform.position.z + 4) < 0.3f)
                players[1].GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (role == "host" && elapsed > 0.8f)
                players[0].GetComponent<PlayerInputActions>().SetExternalSource(elapsed < 1.25f ? (IPlayerInputSource)new PushInput() : new IdleInput());
            if (elapsed < (role == "host" ? 3 : 5.5f)) return;
            float pushed = players[1].transform.position.x + 0.5f;
            Require(pushed > 1.4f && pushed < 1.9f, "Authoritative dash push did not reconcile correctly on " + role + ": " + pushed);
            Require(players[0].transform.position.x < players[1].transform.position.x, "Network dash passed through another player.");
            Require(players.All(actor => actor.GetComponent<PlayerMotor>().CanApplyExternalImpulses == manager.IsServer), "Impact authority was granted to a client.");
            Finish("PASS: " + role + " item ownership/returns, contested pickup, normal blocked animation and authoritative dash push/reconciliation (distance " + pushed + ").", 0);
        }

        private void HostCheck(RestaurantPlayerInteractionNetwork[] actors, RestaurantPlayerInteractionNetwork owner)
        {
            float elapsed = Time.realtimeSinceStartup - phaseTime;
            if (phase == 0)
            {
                Place(actors[0], supply.transform.position + new Vector3(-0.35f, 1.08f, -1.7f));
                Place(actors[1], supply.transform.position + new Vector3(0.35f, 1.08f, -1.7f));
                phase = 1; phaseTime = Time.realtimeSinceStartup; return;
            }
            if (phase == 1)
            {
                if (!hostTook && elapsed > 0.8f) { owner.RequestInteraction(supply); hostTook = true; }
                ulong clientItem = actors[1].GetComponent<RestaurantCarrier>().Item.Identifier;
                if (initialClientItem == 0 && clientItem != 0) initialClientItem = clientItem;
                if (elapsed > 8 && actors.Any(actor => actor.GetComponent<RestaurantCarrier>().Item.IsEmpty))
                    throw new InvalidOperationException("Supply request failed; reachable=" + RestaurantInteractionRules.CanReach(owner.GetComponent<RestaurantCarrier>(), supply)
                        + "; player scene=" + owner.gameObject.scene.name + "; station scene=" + supply.gameObject.scene.name);
                if (actors.Any(actor => actor.GetComponent<RestaurantCarrier>().Item.IsEmpty)) return;
                if (initialClientItem == 0 || clientItem == initialClientItem) return;
                firstItem = actors[0].GetComponent<RestaurantCarrier>().Item.Identifier;
                secondItem = actors[1].GetComponent<RestaurantCarrier>().Item.Identifier;
                Require(firstItem != secondItem, "The supply duplicated item identity.");
                Place(actors[0], firstCounter.transform.position + new Vector3(-0.3f, 1.08f, -1.7f));
                Place(actors[1], secondCounter.transform.position + new Vector3(0.3f, 1.08f, -1.7f));
                phase = 2; phaseTime = Time.realtimeSinceStartup; return;
            }
            if (phase == 2)
            {
                if (!hostPlaced && elapsed > 0.8f) { owner.RequestInteraction(firstCounter); hostPlaced = true; }
                if (firstCounter.Item.Identifier != firstItem || secondCounter.Item.Identifier != secondItem) return;
                Require(actors.All(actor => actor.GetComponent<RestaurantCarrier>().Item.IsEmpty), "Placing left a carried duplicate.");
                phase = 3; phaseTime = Time.realtimeSinceStartup; return;
            }
            if (phase == 3)
            {
                if (!raced && elapsed > 0.2f) { owner.RequestInteraction(firstCounter); raced = true; }
                if (!raced || !firstCounter.Item.IsEmpty) return;
                RestaurantItem[] carried = actors.Select(actor => actor.GetComponent<RestaurantCarrier>().Item).Where(item => !item.IsEmpty).ToArray();
                Require(carried.Length == 1 && carried[0].Identifier == firstItem && secondCounter.Item.Identifier == secondItem,
                    "Contested network pickup duplicated or lost an ingredient.");
                finishedAt = Time.realtimeSinceStartup;
                owner.GetComponent<PlayerInputActions>().SetExternalSource(new ForwardInput());
            }
        }

        private void ClientCheck(RestaurantPlayerInteractionNetwork[] actors, RestaurantPlayerInteractionNetwork owner)
        {
            RestaurantCarrier carrier = owner.GetComponent<RestaurantCarrier>();
            if (phase == 0)
            {
                if (supplyStep == 0 && !carrier.Item.IsEmpty) { returnedItem = carrier.Item.Identifier; supplyStep = 1; }
                if (supplyStep == 1 && Time.unscaledTime >= nextRequest)
                {
                    // The second request has the same stale held-item identity and must not take new stock.
                    owner.RequestInteraction(supply); owner.RequestInteraction(supply);
                    supplyStep = 2; nextRequest = Time.unscaledTime + 0.4f;
                }
                if (supplyStep == 2 && carrier.Item.IsEmpty && Time.unscaledTime >= nextRequest) supplyStep = 3;
                if (supplyStep == 3 && !carrier.Item.IsEmpty)
                {
                    Require(carrier.Item.Identifier != returnedItem, "Return followed by pickup reused the returned identity.");
                    secondItem = carrier.Item.Identifier; phase = 1;
                }
                else if ((supplyStep == 0 || supplyStep == 3) && carrier.Item.IsEmpty
                    && (owner.transform.position - supply.transform.position).sqrMagnitude < 7 && Time.unscaledTime >= nextRequest)
                { owner.RequestInteraction(supply); nextRequest = Time.unscaledTime + 0.4f; }
                return;
            }
            if (phase == 1)
            {
                if (secondCounter.Item.Identifier == secondItem && carrier.Item.IsEmpty) { phase = 2; return; }
                if (!carrier.Item.IsEmpty && (owner.transform.position - secondCounter.transform.position).sqrMagnitude < 7 && Time.unscaledTime >= nextRequest)
                { owner.RequestInteraction(secondCounter); nextRequest = Time.unscaledTime + 0.4f; }
                return;
            }
            if (phase == 2)
            {
                if (!raced && !firstCounter.Item.IsEmpty && !secondCounter.Item.IsEmpty)
                { firstItem = firstCounter.Item.Identifier; owner.RequestInteraction(firstCounter); raced = true; }
                if (!raced || !firstCounter.Item.IsEmpty) return;
                RestaurantItem[] carried = actors.Select(actor => actor.GetComponent<RestaurantCarrier>().Item).Where(item => !item.IsEmpty).ToArray();
                Require(carried.Length == 1 && carried[0].Identifier == firstItem && secondCounter.Item.Identifier == secondItem,
                    "Client replica disagreed about the contested ingredient owner.");
                finishedAt = Time.realtimeSinceStartup;
                owner.GetComponent<PlayerInputActions>().SetExternalSource(new ForwardInput());
            }
        }

        private static void Place(RestaurantPlayerInteractionNetwork actor, Vector3 position)
        {
            // This explicit test placement is not locomotion; the normal motor pipeline is unchanged.
            var motor = actor.GetComponent<PlayerMotor>();
            PlayerMotorSnapshot snapshot = motor.CaptureSimulation(); snapshot.Position = position; snapshot.Velocity = Vector3.zero;
            snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0;
            motor.RestoreSimulation(snapshot);
            actor.GetComponent<NetworkTransform>().Teleport(position, actor.transform.rotation, actor.transform.localScale);
            var rotation = actor.GetComponent<PlayerRotation>();
            if (rotation != null && rotation.ResolvedModel != null) { rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; }
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Finish(string result, int code)
        {
            enabled = false;
            Debug.Log(result);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Restaurant-" + role + ".result"), result);
            if (role == "host" && code == 0) StartCoroutine(QuitAfterReplication());
            else Application.Quit(code);
        }
        private static System.Collections.IEnumerator QuitAfterReplication()
        {
            // Keep the server alive until the client has checked its reconciled position.
            yield return new WaitForSecondsRealtime(3);
            Application.Quit(0);
        }
    }
}
#endif
