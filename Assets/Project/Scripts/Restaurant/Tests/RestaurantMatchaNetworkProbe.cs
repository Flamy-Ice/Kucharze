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
    // Checks real owner requests and confirmed timed preparation between two development players.
    public sealed class RestaurantMatchaNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantPreparationStation work;
        private string role;
        private int phase;
        private float started, nextRequest, phaseAt, finishedAt = -1;
        private bool placed;
        private bool unplated;
        private bool assemble;
        private int InputKind => unplated ? 9 : 7;
        private int ResultKind => unplated ? 13 : 12;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-matcha-host") ? "host" : args.Contains("-kucharze-matcha-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Matcha Network Probe").AddComponent<RestaurantMatchaNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
            probe.assemble = args.Contains("-kucharze-matcha-assembly");
            probe.unplated = probe.assemble || args.Contains("-kucharze-matcha-unplated");
        }
        private void Update() { try { Check(); } catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); } }
        private void Check()
        {
            if (finishedAt >= 0 && Time.realtimeSinceStartup - finishedAt > 0.5f)
            {
                Finish(role == "host"
                    ? "PASS: host validated owner hold, exclusive worker, release reset, authoritative completion and magic burger pickup."
                    : "PASS: client confirmed progress, full interaction animation, release reset, two-second transformation and owner-RPC pickup.", 0);
                return;
            }
            if (Time.realtimeSinceStartup - started > 40) throw new InvalidOperationException("Matcha network test timed out.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>(); if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7798);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var players = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(player => player.IsSpawned).OrderBy(player => player.OwnerClientId).ToArray();
            if (players.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (work == null) work = FindObjectsByType<RestaurantPreparationStation>().Single(item => item.Preparation != null && item.Preparation.Input.Identifier == 7);
            if (role == "host") Server(players[0], players[1]); else Client(players[1]);
        }
        private void Server(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player)
        {
            if (!placed)
            {
                work.Station.SetItem(new RestaurantItem(64000, work.Station.Catalog.Find(assemble ? 4 : InputKind))); work.Station.NotifyChanged();
                if (assemble)
                {
                    var carrier = player.GetComponent<RestaurantCarrier>();
                    carrier.SetItem(new RestaurantItem(64002, carrier.Catalog.Find(2))); carrier.NotifyChanged();
                }
                Place(host, -0.5f); Place(player, 0.5f); placed = true;
            }
            switch (phase)
            {
                case 0:
                    if (work.Seconds > 0.3f)
                    {
                        Require(player.GetComponent<RestaurantPreparationAction>().IsWorking, "Server worker state is missing.");
                        Require(!host.GetComponent<RestaurantPreparationAction>().RefreshAuthoritative(work.Station)
                            && !RestaurantInteractionRules.TryInteract(host.GetComponent<RestaurantCarrier>(), work.Station), "Host stole the client's active dish.");
                        phase = 1;
                    }
                    break;
                case 1:
                    if (!work.IsWorking && work.Seconds == 0)
                    {
                        Require(work.Station.Item.Definition.Identifier == InputKind, "Release finished the burger early.");
                        phase = 2;
                    }
                    break;
                case 2:
                    if (!work.Station.Item.IsEmpty && work.Station.Item.Definition.Identifier == ResultKind)
                    {
                        Require(work.Station.Item.Identifier == 64000 && !work.IsWorking && player.GetComponent<RestaurantCarrier>().Item.IsEmpty,
                            "Completion changed identity, kept work active or picked the dish up.");
                        phase = 3;
                    }
                    break;
                case 3:
                    var held = player.GetComponent<RestaurantCarrier>().Item;
                    if (!held.IsEmpty && held.Definition.Identifier == ResultKind)
                    {
                        Require(held.Identifier == 64000 && work.Station.Item.IsEmpty, "Pickup duplicated or replaced the plate.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                    }
                    break;
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>();
            var action = player.GetComponent<RestaurantPreparationAction>();
            if (!RestaurantInteractionRules.CanReach(carrier, work.Station)) return;
            switch (phase)
            {
                case 0:
                    if (assemble && !work.Station.Item.IsEmpty && work.Station.Item.Definition.Identifier == 4
                        && !carrier.Item.IsEmpty && carrier.Item.Definition.Identifier == 2 && Time.realtimeSinceStartup >= nextRequest)
                    { nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(work.Station); }
                    if (work.Station.Item.IsEmpty || work.Station.Item.Definition.Identifier != InputKind) return;
                    if (work.Seconds > 0.55f)
                    {
                        var animator = player.GetComponent<PlayerAnimation>().ResolvedAnimator;
                        Require(action.IsWorking && animator.GetLayerWeight(animator.GetLayerIndex(RestaurantPreparationAnimation.LayerName)) > 0.5f,
                            "Client did not receive work or its animation.");
                        player.RequestPreparation(work.Station, false); phase = 1; phaseAt = Time.realtimeSinceStartup;
                    }
                    else Hold(player);
                    break;
                case 1:
                    if (Time.realtimeSinceStartup - phaseAt > 0.2f && !work.IsWorking && work.Seconds == 0 && !action.IsWorking)
                    { phase = 2; phaseAt = Time.realtimeSinceStartup; }
                    break;
                case 2:
                    if (!work.Station.Item.IsEmpty && work.Station.Item.Definition.Identifier == ResultKind)
                    {
                        Require(work.Station.Item.Identifier == 64000 && carrier.Item.IsEmpty && Time.realtimeSinceStartup - phaseAt >= 1.9f,
                            "Client saw an early result or wrong plate identity.");
                        player.RequestPreparation(work.Station, false); phase = 3; phaseAt = Time.realtimeSinceStartup;
                    }
                    else Hold(player);
                    break;
                case 3:
                    if (!carrier.Item.IsEmpty && carrier.Item.Definition.Identifier == ResultKind)
                    {
                        Require(work.Station.Item.IsEmpty && carrier.Item.Identifier == 64000 && !action.IsWorking, "Confirmed pickup has duplicate food or stale work.");
                        Require(carrier.CarryPoint != null && Vector3.Distance(carrier.ItemPosition, carrier.CarryPoint.position) < 0.001f
                            && carrier.ItemPosition.y < carrier.transform.position.y + 0.4f, "Network food did not follow its front carry point.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                    }
                    else if (Time.realtimeSinceStartup - phaseAt > 0.2f && Time.realtimeSinceStartup >= nextRequest)
                    { nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(work.Station); }
                    break;
            }
        }
        private void Hold(RestaurantPlayerInteractionNetwork player)
        {
            if (Time.realtimeSinceStartup < nextRequest) return;
            nextRequest = Time.realtimeSinceStartup + 0.1f; player.RequestPreparation(work.Station, true);
        }
        private void Place(RestaurantPlayerInteractionNetwork player, float x)
        {
            var position = work.Station.transform.position + new Vector3(x, 1.08f, -1.7f);
            var motor = player.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = position;
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            player.GetComponent<NetworkTransform>().Teleport(position, player.transform.rotation, player.transform.localScale);
            var rotation = player.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Finish(string result, int code)
        {
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Matcha-" + role + ".result"), result);
            Debug.Log(result); Application.Quit(code);
        }
    }
}
#endif
