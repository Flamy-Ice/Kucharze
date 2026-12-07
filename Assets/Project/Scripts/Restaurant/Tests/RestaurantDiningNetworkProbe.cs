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
    // Checks a real client checkout, order, dirty plate, washing and stock return through owner RPCs.
    public sealed class RestaurantDiningNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantPlatePool pool;
        private RestaurantDiningTable table;
        private RestaurantStation rack;
        private RestaurantPreparationStation sink;
        private string role;
        private int phase;
        private float started, nextRequest, phaseAt, finishedAt = -1;
        private ulong plateId;
        private bool wrongStored;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            var args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-dining-host") ? "host" : args.Contains("-kucharze-dining-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Dining Network Probe").AddComponent<RestaurantDiningNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
        }
        private void Update() { try { Check(); } catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); } }
        private void Check()
        {
            if (finishedAt >= 0 && Time.realtimeSinceStartup - finishedAt > 0.5f)
            { Finish("PASS: " + role + " finite checkout, wrong/correct order, eating, dirty identity, wash release/reset, clean pickup and stock restored to ten.", 0); return; }
            if (Time.realtimeSinceStartup - started > 60) throw new InvalidOperationException("Dining network test timed out.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>(); if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7799);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var players = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(player => player.IsSpawned).OrderBy(player => player.OwnerClientId).ToArray();
            if (players.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (pool == null)
            {
                pool = FindObjectsByType<RestaurantPlatePool>().Single(); table = FindObjectsByType<RestaurantDiningTable>().Single();
                rack = FindObjectsByType<RestaurantStation>().Single(station => station.GetComponent<RestaurantPlateRack>() != null);
                sink = FindObjectsByType<RestaurantPreparationStation>().Single(work => work.Preparation.Input.Identifier == 14);
            }
            if (role == "host") Server(players[0], players[1]); else Client(players[1]);
        }
        private void Server(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); int held = carrier.Item.IsEmpty ? 0 : carrier.Item.Definition.Identifier;
            switch (phase)
            {
                case 0:
                    Place(host, new Vector3(3, 1.08f, -4)); Place(player, rack.transform.position + new Vector3(0, 1.08f, -1.7f));
                    if (held == 5 && table.Phase == RestaurantDiningPhase.Waiting)
                    {
                        plateId = carrier.Item.Identifier; Require(pool.AvailableCount == 9, "Checkout did not consume one real plate.");
                        int wrong = table.RequestedDish.Identifier >= 51 ? table.RequestedDish.Identifier == 51 ? 53 : 51
                            : table.RequestedDish.Identifier >= 28 ? table.RequestedDish.Identifier == 28 ? 34 : 28 : table.RequestedDish.Identifier == 7 ? 12 : 7;
                        carrier.SetItem(new RestaurantItem(plateId, carrier.Catalog.Find(wrong))); carrier.NotifyChanged();
                        Place(player, table.Station.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = 1; phaseAt = Time.realtimeSinceStartup;
                    }
                    break;
                case 1:
                    if (!table.Station.Item.IsEmpty)
                    { Require(table.Phase == RestaurantDiningPhase.Waiting && table.Station.Item.Definition != table.RequestedDish, "Guest ate the wrong stored dish."); wrongStored = true; }
                    if (wrongStored && !carrier.Item.IsEmpty && table.Station.Item.IsEmpty && Time.realtimeSinceStartup - phaseAt > 0.8f)
                    {
                        Require(table.Phase == RestaurantDiningPhase.Waiting && carrier.Item.Identifier == plateId && table.Station.Item.IsEmpty, "Wrong order was accepted.");
                        carrier.SetItem(new RestaurantItem(plateId, table.RequestedDish)); carrier.NotifyChanged(); phase = 2;
                    }
                    break;
                case 2:
                    if (table.MealsFinished == 1 && held == 14)
                    {
                        Require(carrier.Item.Identifier == plateId && pool.AvailableCount == 9, "Dirty pickup changed plate identity or stock.");
                        Place(player, rack.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = 3; phaseAt = Time.realtimeSinceStartup;
                    }
                    break;
                case 3:
                    if (Time.realtimeSinceStartup - phaseAt > 0.7f)
                    { Require(held == 14 && pool.AvailableCount == 9, "Dirty plate returned as clean."); Place(player, sink.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = 4; }
                    break;
                case 4:
                    if (held == 5)
                    {
                        Require(carrier.Item.Identifier == plateId && pool.AvailableCount == 9 && sink.Station.Item.IsEmpty, "Washing lost the plate or returned it automatically.");
                        Place(player, rack.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = 5;
                    }
                    break;
                case 5:
                    if (held == 0 && pool.AvailableCount == 10)
                    { Require(table.MealsFinished == 1, "Meal was counted incorrectly."); if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup; }
                    break;
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); int held = carrier.Item.IsEmpty ? 0 : carrier.Item.Definition.Identifier;
            switch (phase)
            {
                case 0:
                    if (held == 5) { plateId = carrier.Item.Identifier; phase = 1; }
                    else Interact(player, rack);
                    break;
                case 1:
                    if (held == 0 && table.Phase == RestaurantDiningPhase.Eating) phase = 2;
                    else if (held == 7 || held == 12 || held == 28 || held == 34 || held == 51 || held == 53 || held == 0 && !table.Station.Item.IsEmpty) Interact(player, table.Station);
                    break;
                case 2:
                    if (held == 14) { Require(carrier.Item.Identifier == plateId, "Client received another dirty plate."); phase = 3; }
                    else if (table.Phase == RestaurantDiningPhase.Dirty) Interact(player, table.Station);
                    break;
                case 3:
                    if (held == 0 && !sink.Station.Item.IsEmpty) phase = 4;
                    else if (Reach(player, sink.Station)) Interact(player, sink.Station);
                    else Interact(player, rack);
                    break;
                case 4:
                    if (sink.Seconds > 0.5f) { player.RequestPreparation(sink.Station, false); phase = 5; phaseAt = Time.realtimeSinceStartup; }
                    else Hold(player);
                    break;
                case 5:
                    if (!sink.IsWorking && sink.Seconds == 0 && Time.realtimeSinceStartup - phaseAt > 0.2f)
                    { Require(sink.Station.Item.Definition.Identifier == 14, "Release cleaned plate prematurely."); phase = 6; }
                    break;
                case 6:
                    if (held == 5) { player.RequestPreparation(sink.Station, false); phase = 7; }
                    else if (!sink.Station.Item.IsEmpty && sink.Station.Item.Definition.Identifier == 5) Interact(player, sink.Station);
                    else Hold(player);
                    break;
                case 7:
                    if (held == 0 && pool.AvailableCount == 10)
                    {
                        Require(pool.RecoveryCount == 0 && FindObjectsByType<RestaurantGuestSchedule>().Single().Completed == 1,
                            "A completed cycle left abandoned plates or did not replicate its completed guest.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                    }
                    else if (held == 5) Interact(player, rack);
                    break;
            }
        }
        private static bool Reach(RestaurantPlayerInteractionNetwork player, RestaurantStation station) => RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(), station);
        private void Interact(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
        { if (Time.realtimeSinceStartup < nextRequest || !Reach(player, station)) return; nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(station); }
        private void Hold(RestaurantPlayerInteractionNetwork player)
        { if (Time.realtimeSinceStartup < nextRequest) return; nextRequest = Time.realtimeSinceStartup + 0.1f; player.RequestPreparation(sink.Station, true); }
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
        { Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Dining-" + role + ".result"), message); Application.Quit(code); }
    }
}
#endif
