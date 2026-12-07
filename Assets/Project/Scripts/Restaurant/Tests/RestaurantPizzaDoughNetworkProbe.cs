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
    // Checks real source checkout and interrupted work, including cheese on the shared board.
    public sealed class RestaurantPizzaDoughNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantStation supply;
        private RestaurantPreparationStation rolling;
        private string role;
        private int phase;
        private float started, nextRequest, phaseAt, finishedAt = -1;
        private ulong portionId;
        private bool placed;
        private bool cheese;
        private bool spread;
        private int InputKind => spread ? 21 : cheese ? 19 : 15;
        private int OutputKind => spread ? 22 : cheese ? 20 : 16;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-pizza-host") ? "host" : args.Contains("-kucharze-pizza-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Pizza Network Probe").AddComponent<RestaurantPizzaDoughNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
            probe.cheese = args.Contains("-kucharze-pizza-cheese");
            probe.spread = args.Contains("-kucharze-pizza-spread");
        }
        private void Update() { try { Check(); } catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); } }
        private void Check()
        {
            if (finishedAt >= 0 && Time.realtimeSinceStartup - finishedAt > 0.5f)
            { Finish("PASS: " + role + " owner RPC placement, preparation " + (spread ? "completion" : "progress/reset") + ", full " + (spread ? "0.5" : cheese ? "1.5" : "1") + "-second work, identity and pickup.", 0); return; }
            if (Time.realtimeSinceStartup - started > 40) throw new InvalidOperationException("Pizza network test timed out.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>(); if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7800);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var players = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(player => player.IsSpawned).OrderBy(player => player.OwnerClientId).ToArray();
            if (players.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (supply == null)
            {
                supply = spread ? FindObjectsByType<RestaurantStation>().Where(station => station.Kind == RestaurantStationKind.Counter)
                    .OrderBy(station => station.transform.position.x).ThenBy(station => station.transform.position.z).First()
                    : FindObjectsByType<RestaurantStation>().Single(station => station.Kind == RestaurantStationKind.IngredientSupply && station.SuppliedIngredient.Identifier == InputKind);
                rolling = spread ? supply.GetComponent<RestaurantPreparationStation>()
                    : FindObjectsByType<RestaurantPreparationStation>().Single(work => work.GetPreparation(new RestaurantItem(99999, supply.Catalog.Find(InputKind))) != null);
            }
            if (role == "host") Server(players[0], players[1]); else Client(players[1]);
        }
        private void Server(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); int held = carrier.Item.IsEmpty ? 0 : carrier.Item.Definition.Identifier;
            if (!placed)
            {
                if (spread) { supply.SetItem(new RestaurantItem(64000, supply.Catalog.Find(21))); supply.NotifyChanged(); }
                Place(host, new Vector3(3, 1.08f, -4)); Place(player, supply.transform.position + new Vector3(0, 1.08f, -1.7f)); placed = true;
            }
            switch (phase)
            {
                case 0:
                    if (held == InputKind) { portionId = carrier.Item.Identifier; Place(player, rolling.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = 1; }
                    break;
                case 1:
                    // A half-second task may finish before a release request crosses the network.
                    if (spread) { if (!rolling.Station.Item.IsEmpty && rolling.Station.Item.Definition.Identifier == OutputKind) phase = 3; break; }
                    if (rolling.Seconds > 0.15f) phase = 2;
                    break;
                case 2:
                    if (!rolling.IsWorking && rolling.Seconds == 0)
                    { Require(rolling.Station.Item.Definition.Identifier == InputKind && rolling.Station.Item.Identifier == portionId, "Release changed the portion."); phase = 3; }
                    break;
                case 3:
                    if (held == OutputKind)
                    {
                        Require(carrier.Item.Identifier == portionId && rolling.Station.Item.IsEmpty && !rolling.IsWorking, "Completion duplicated or replaced dough.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                    }
                    break;
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); int held = carrier.Item.IsEmpty ? 0 : carrier.Item.Definition.Identifier;
            switch (phase)
            {
                case 0:
                    if (held == InputKind) { portionId = carrier.Item.Identifier; phase = 1; } else Interact(player, supply);
                    break;
                case 1:
                    if (held == 0 && !rolling.Station.Item.IsEmpty) phase = 2; else Interact(player, rolling.Station);
                    break;
                case 2:
                    if (spread) { phase = 4; phaseAt = Time.realtimeSinceStartup; Hold(player); break; }
                    if (rolling.Seconds > (spread ? 0.1f : 0.25f)) { player.RequestPreparation(rolling.Station, false); phase = 3; phaseAt = Time.realtimeSinceStartup; }
                    else Hold(player);
                    break;
                case 3:
                    if (!rolling.IsWorking && rolling.Seconds == 0 && Time.realtimeSinceStartup - phaseAt > 0.2f)
                    { Require(rolling.Station.Item.Definition.Identifier == InputKind, "Ingredient completed after release."); phase = 4; phaseAt = Time.realtimeSinceStartup; }
                    break;
                case 4:
                    if (!rolling.Station.Item.IsEmpty && rolling.Station.Item.Definition.Identifier == OutputKind)
                    {
                        Require(Time.realtimeSinceStartup - phaseAt >= (spread ? 0.4f : cheese ? 1.4f : 0.9f) && rolling.Station.Item.Identifier == portionId && !rolling.CanPrepare, "Preparation finished early or lost identity.");
                        player.RequestPreparation(rolling.Station, false); phase = 5;
                    }
                    else Hold(player);
                    break;
                case 5:
                    if (held == OutputKind)
                    { Require(carrier.Item.Identifier == portionId && rolling.Station.Item.IsEmpty && carrier.CarryPoint != null, "Client pickup or carry point is wrong."); if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup; }
                    else Interact(player, rolling.Station);
                    break;
            }
        }
        private void Interact(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
        {
            if (Time.realtimeSinceStartup < nextRequest || !RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(), station)) return;
            nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(station);
        }
        private void Hold(RestaurantPlayerInteractionNetwork player)
        { if (Time.realtimeSinceStartup < nextRequest) return; nextRequest = Time.realtimeSinceStartup + 0.1f; player.RequestPreparation(rolling.Station, true); }
        private static void Place(RestaurantPlayerInteractionNetwork player, Vector3 position)
        {
            var motor = player.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = position;
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            player.GetComponent<NetworkTransform>().Teleport(position, player.transform.rotation, player.transform.localScale);
            var rotation = player.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Finish(string message, int code)
        { Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Pizza-" + role + ".result"), message); Application.Quit(code); }
    }
}
#endif
