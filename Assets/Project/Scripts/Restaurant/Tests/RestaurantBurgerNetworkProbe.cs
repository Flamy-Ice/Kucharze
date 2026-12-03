#if KUCHARZE_ONLINE
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace ModularMovement
{
    // Checks a real client assembling and carrying a burger while the server owns every food transition.
    public sealed class RestaurantBurgerNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantStation plates, buns, meat, counter, otherCounter, stove, trash;
        private string role;
        private int phase;
        private ulong plateId, meatId;
        private float started, nextRequest, phaseAt, finishedAt = -1, atTrash = -1;
        private bool invalidTried, dropped;
        private bool anyOrder;
        private ulong bunId;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-burger-host") || args.Contains("-kucharze-anyorder-host") ? "host"
                : args.Contains("-kucharze-burger-client") || args.Contains("-kucharze-anyorder-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Burger Network Probe").AddComponent<RestaurantBurgerNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
            probe.anyOrder = args.Contains("-kucharze-anyorder-host") || args.Contains("-kucharze-anyorder-client");
        }
        private void Update() { try { Check(); } catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); } }
        private void Check()
        {
            if (Time.realtimeSinceStartup - started > 45) throw new InvalidOperationException("Burger network test timed out.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>(); if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7797);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var actors = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(actor => actor.IsSpawned).OrderBy(actor => actor.OwnerClientId).ToArray();
            if (actors.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (plates == null)
            {
                var stations = FindObjectsByType<RestaurantStation>();
                plates = Supply(stations, 5); buns = Supply(stations, 4); meat = Supply(stations, 1);
                stove = stations.Single(item => item.Kind == RestaurantStationKind.Stove); trash = stations.Single(item => item.Kind == RestaurantStationKind.Trash);
                var counters = stations.Where(item => item.Kind == RestaurantStationKind.Counter && Mathf.Abs(item.transform.position.z) < 0.1f).OrderBy(item => item.transform.position.x).ToArray();
                counter = counters[0]; otherCounter = counters[1];
            }
            Require(counter.HasAuthority == manager.IsServer, "Client received food authority.");
            var player = actors[1]; var held = player.GetComponent<RestaurantCarrier>().Item;
            if (anyOrder)
            { if (role == "host") ServerFlexible(actors[0], player, held); else ClientFlexible(player, held); }
            else { if (role == "host") Server(actors[0], player, held); else Client(player, held); }
        }
        private void ServerFlexible(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player, RestaurantItem held)
        {
            int kind = held.IsEmpty ? 0 : held.Definition.Identifier;
            switch (phase)
            {
                case 0: Place(host, new Vector3(3, 1.08f, -4)); Move(player, buns, 1); break;
                case 1: if (kind == 4) { bunId = held.Identifier; Move(player, counter, 2); } break;
                case 2: if (Is(counter, 4) && kind == 0) Move(player, meat, 3); break;
                case 3: if (kind == 1) { meatId = held.Identifier; Move(player, stove, 4); } break;
                case 4:
                    if (kind == 2 && stove.Item.IsEmpty) { Require(held.Identifier == meatId && held.HeatingSeconds == 0, "Flexible cooking lost meat state."); Move(player, counter, 5); }
                    break;
                case 5:
                    if (Is(counter, 9) && kind == 0) { Require(counter.Item.Identifier == bunId, "Unplated combination lost its base identity."); Move(player, plates, 6); }
                    break;
                case 6: if (kind == 5) { plateId = held.Identifier; Move(player, counter, 7); } break;
                case 7:
                    if (Is(counter, 7) && kind == 0) { Require(counter.Item.Identifier == plateId, "Adding a held plate did not retain the plate identity."); phase = 8; }
                    break;
                case 8: if (kind == 7 && counter.Item.IsEmpty) Move(player, otherCounter, 9); break;
                case 9:
                    if (Is(otherCounter, 7)) dropped = true;
                    if (dropped && kind == 7 && otherCounter.Item.IsEmpty) Move(player, trash, 10);
                    break;
                case 10:
                    if (kind == 0)
                    {
                        Require(counter.Item.IsEmpty && otherCounter.Item.IsEmpty && stove.Item.IsEmpty && trash.Item.IsEmpty, "Flexible disposal left food behind.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - finishedAt > 0.1f) Finish("PASS: host bun/meat combination, held plate added last, plate identity, carry/transfer and disposal via real owner RPC.", 0);
                    }
                    break;
            }
        }
        private void ClientFlexible(RestaurantPlayerInteractionNetwork player, RestaurantItem held)
        {
            int kind = held.IsEmpty ? 0 : held.Definition.Identifier;
            switch (phase)
            {
                case 0: if (kind == 4) { bunId = held.Identifier; phase = 1; } else Request(player, buns); break;
                case 1: if (Is(counter, 4) && kind == 0) phase = 2; else if (kind == 4) Request(player, counter); break;
                case 2: if (kind == 1) phase = 3; else Request(player, meat); break;
                case 3: if (kind == 0 && !stove.Item.IsEmpty) phase = 4; else if (kind == 1) Request(player, stove); break;
                case 4: if (kind == 2) phase = 5; else if (Is(stove, 2)) Request(player, stove); break;
                case 5:
                    if (kind == 0 && Is(counter, 9)) { Require(counter.Item.Identifier == bunId, "Client unplated identity differs."); phase = 6; }
                    else if (kind == 2) Request(player, counter);
                    break;
                case 6: if (kind == 5) { plateId = held.Identifier; phase = 7; } else Request(player, plates); break;
                case 7:
                    if (kind == 0 && Is(counter, 7)) { Require(counter.Item.Identifier == plateId, "Client late plate identity differs."); phase = 8; }
                    else if (kind == 5) Request(player, counter);
                    break;
                case 8: if (kind == 7) phase = 9; else Request(player, counter); break;
                case 9: if (kind == 0 && Is(otherCounter, 7)) phase = 10; else if (kind == 7) Request(player, otherCounter); break;
                case 10: if (kind == 7) phase = 11; else Request(player, otherCounter); break;
                case 11:
                    if (kind == 7 && Reach(player, trash))
                    {
                        if (atTrash < 0) atTrash = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - atTrash < 0.25f) return;
                        Require(held.Identifier == plateId && player.GetComponent<RestaurantCarryAnimation>().IsHolding, "Client late plate was lost while carrying.");
                        Request(player, trash);
                    }
                    else if (kind == 0 && Reach(player, trash))
                    {
                        Require(counter.Item.IsEmpty && otherCounter.Item.IsEmpty && trash.Item.IsEmpty, "Client flexible disposal duplicated a burger.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - finishedAt > 0.3f) Finish("PASS: client bun/meat first, plate held and added last, partial/complete replication and carry/transfer/disposal.", 0);
                    }
                    break;
            }
        }
        private void Server(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player, RestaurantItem held)
        {
            int kind = held.IsEmpty ? 0 : held.Definition.Identifier;
            switch (phase)
            {
                case 0: Place(host, new Vector3(3, 1.08f, -4)); Move(player, plates, 1); break;
                case 1: if (kind == 5) { plateId = held.Identifier; Move(player, counter, 2); } break;
                case 2: if (Is(counter, 5) && kind == 0) { Require(counter.Item.Identifier == plateId, "Plate identity changed."); Move(player, buns, 3); } break;
                case 3: if (kind == 4) Move(player, counter, 4); break;
                case 4: if (Is(counter, 6) && kind == 0) { Require(counter.Item.Identifier == plateId, "Bun addition replaced plate identity."); Move(player, meat, 5); } break;
                case 5: if (kind == 1) { meatId = held.Identifier; Move(player, counter, 6); } break;
                case 6:
                    if (Time.realtimeSinceStartup - phaseAt > 0.6f)
                    { Require(kind == 1 && held.Identifier == meatId && Is(counter, 6), "Raw addition consumed food or completed burger."); Move(player, stove, 7); }
                    break;
                case 7:
                    if (kind == 2 && stove.Item.IsEmpty)
                    { Require(held.Identifier == meatId && held.HeatingSeconds == 0, "Cooking/pickup lost the meat identity or reset rule."); Move(player, counter, 8); }
                    break;
                case 8:
                    if (Is(counter, 7) && kind == 0) { Require(counter.Item.Identifier == plateId, "Assembly replaced the plate identity."); phase = 9; }
                    break;
                case 9:
                    if (kind == 7 && counter.Item.IsEmpty) { Require(held.Identifier == plateId, "Pickup lost assembled identity."); Move(player, otherCounter, 10); }
                    break;
                case 10:
                    if (Is(otherCounter, 7)) dropped = true;
                    if (dropped && kind == 7 && otherCounter.Item.IsEmpty) Move(player, trash, 11);
                    break;
                case 11:
                    if (kind == 0)
                    {
                        Require(counter.Item.IsEmpty && otherCounter.Item.IsEmpty && stove.Item.IsEmpty && trash.Item.IsEmpty, "Disposal left an assembled duplicate.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - finishedAt > 0.1f) Finish("PASS: host authoritative plate/bun/meat assembly, raw rejection, stable plate identity, cooking, carry/transfer and disposal through owner RPC.", 0);
                    }
                    break;
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player, RestaurantItem held)
        {
            int kind = held.IsEmpty ? 0 : held.Definition.Identifier;
            switch (phase)
            {
                case 0: if (kind == 5) { plateId = held.Identifier; phase = 1; } else Request(player, plates); break;
                case 1: if (Is(counter, 5) && kind == 0) phase = 2; else if (kind == 5) Request(player, counter); break;
                case 2: if (kind == 4) phase = 3; else Request(player, buns); break;
                case 3: if (Is(counter, 6) && kind == 0) { Require(counter.Item.Identifier == plateId, "Plated bun identity differs."); phase = 4; } else if (kind == 4) Request(player, counter); break;
                case 4: if (kind == 1) phase = 5; else Request(player, meat); break;
                case 5:
                    if (!invalidTried && Reach(player, counter)) { player.RequestInteraction(counter); invalidTried = true; }
                    if (invalidTried && Reach(player, stove)) { Require(kind == 1 && Is(counter, 6), "Client raw rejection failed."); phase = 6; }
                    break;
                case 6: if (kind == 0 && !stove.Item.IsEmpty) phase = 7; else if (kind == 1) Request(player, stove); break;
                case 7: if (kind == 2) phase = 8; else if (Is(stove, 2)) Request(player, stove); break;
                case 8:
                    if (kind == 0 && Is(counter, 7)) { Require(counter.Item.Identifier == plateId, "Completed plate identity differs."); phase = 9; }
                    else if (kind == 2) Request(player, counter);
                    break;
                case 9: if (kind == 7) phase = 10; else Request(player, counter); break;
                case 10: if (kind == 0 && Is(otherCounter, 7)) phase = 11; else if (kind == 7) Request(player, otherCounter); break;
                case 11: if (kind == 7) phase = 12; else Request(player, otherCounter); break;
                case 12:
                    if (kind == 7 && Reach(player, trash))
                    {
                        if (atTrash < 0) atTrash = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - atTrash < 0.25f) return;
                        Require(held.Identifier == plateId && player.GetComponent<RestaurantCarryAnimation>().IsHolding, "Carrying lost complete plate.");
                        Request(player, trash);
                    }
                    else if (kind == 0 && Reach(player, trash))
                    {
                        Require(counter.Item.IsEmpty && otherCounter.Item.IsEmpty && trash.Item.IsEmpty, "Client retained a duplicate burger.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - finishedAt > 0.3f) Finish("PASS: client confirmed recipe stages, raw rejection, cooked ingredient, complete plate identity and carry/transfer/disposal via real owner RPC.", 0);
                    }
                    break;
            }
        }
        private void Move(RestaurantPlayerInteractionNetwork player, RestaurantStation station, int next) { Place(player, station.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = next; phaseAt = Time.realtimeSinceStartup; }
        private void Request(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
        { if (Time.realtimeSinceStartup >= nextRequest && Reach(player, station)) { nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(station); } }
        private static bool Reach(RestaurantPlayerInteractionNetwork player, RestaurantStation station) => RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(), station);
        private static bool Is(RestaurantStation station, int kind) => !station.Item.IsEmpty && station.Item.Definition.Identifier == kind;
        private static RestaurantStation Supply(RestaurantStation[] stations, int id) => stations.Single(item => item.Kind == RestaurantStationKind.IngredientSupply && item.SuppliedIngredient != null && item.SuppliedIngredient.Identifier == id);
        private static void Place(RestaurantPlayerInteractionNetwork player, Vector3 position)
        {
            var motor = player.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation(); snapshot.Position = position;
            snapshot.Velocity = snapshot.RequestedHorizontalVelocity = snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero;
            snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0; motor.RestoreSimulation(snapshot);
            player.GetComponent<NetworkTransform>().Teleport(position, player.transform.rotation, player.transform.localScale);
            var rotation = player.GetComponent<PlayerRotation>(); rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private void Finish(string message, int code)
        {
            enabled = false; Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Burger-" + role + ".result"), message);
            if (role == "host" && code == 0) StartCoroutine(QuitAfterClient()); else Application.Quit(code);
        }
        private static IEnumerator QuitAfterClient() { yield return new WaitForSecondsRealtime(2); Application.Quit(0); }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
#endif
