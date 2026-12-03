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
    // Checks confirmed hand assembly at supplies and paused plated food on a server-owned stove.
    public sealed class RestaurantSurfaceNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantStation plates, buns, meat, counter, otherCounter, stove, trash;
        private string role;
        private int phase;
        private ulong plateId;
        private float started, nextRequest, phaseAt, finishedAt = -1, atTrash = -1;
        private bool dropped, sentDuplicate;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-surface-host") ? "host" : args.Contains("-kucharze-surface-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Surface Assembly Probe").AddComponent<RestaurantSurfaceNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
        }
        private void Update() { try { Check(); } catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); } }
        private void Check()
        {
            if (Time.realtimeSinceStartup - started > 45) throw new InvalidOperationException("Surface network test timed out.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>(); if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7796);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var actors = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(actor => actor.IsSpawned).OrderBy(actor => actor.OwnerClientId).ToArray();
            if (actors.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (plates == null)
            {
                var stations = FindObjectsByType<RestaurantStation>(); plates = Supply(stations, 5); buns = Supply(stations, 4); meat = Supply(stations, 1);
                stove = stations.Single(item => item.Kind == RestaurantStationKind.Stove); trash = stations.Single(item => item.Kind == RestaurantStationKind.Trash);
                var counters = stations.Where(item => item.Kind == RestaurantStationKind.Counter && Mathf.Abs(item.transform.position.z) < 0.1f).OrderBy(item => item.transform.position.x).ToArray();
                counter = counters[0]; otherCounter = counters[1];
            }
            var player = actors[1]; var held = player.GetComponent<RestaurantCarrier>().Item;
            if (role == "host") Server(actors[0], player, held); else Client(player, held);
        }
        private void Server(RestaurantPlayerInteractionNetwork host, RestaurantPlayerInteractionNetwork player, RestaurantItem held)
        {
            int kind = held.IsEmpty ? 0 : held.Definition.Identifier;
            switch (phase)
            {
                case 0: Place(host, new Vector3(3, 1.08f, -4)); Move(player, plates, 1); break;
                case 1: if (kind == 5) { plateId = held.Identifier; Move(player, buns, 2); } break;
                case 2: if (kind == 6) { Require(held.Identifier == plateId && buns.Item.IsEmpty, "Supply combination left hands or changed plate."); Move(player, counter, 3); } break;
                case 3: if (kind == 0 && Is(counter, 6)) Move(player, meat, 4); break;
                case 4: if (kind == 1) Move(player, stove, 5); break;
                case 5: if (kind == 0 && Is(stove, 2)) Move(player, counter, 6); break;
                case 6: if (kind == 6 && counter.Item.IsEmpty) Move(player, stove, 7); break;
                case 7:
                    if (kind == 0 && Is(stove, 7)) { Require(stove.Item.Identifier == plateId, "Stove result lost plate identity."); phase = 8; phaseAt = Time.realtimeSinceStartup; }
                    break;
                case 8:
                    Require(kind == 0 && Is(stove, 7) && stove.Item.HeatingSeconds == 0, "Plated food burned or went directly into hands.");
                    if (Time.realtimeSinceStartup - phaseAt > 3.3f) phase = 9;
                    break;
                case 9: if (kind == 7 && stove.Item.IsEmpty) Move(player, otherCounter, 10); break;
                case 10:
                    if (Is(otherCounter, 7)) dropped = true;
                    if (dropped && kind == 7 && otherCounter.Item.IsEmpty) Move(player, trash, 11);
                    break;
                case 11:
                    if (kind == 0)
                    {
                        Require(stove.Item.IsEmpty && counter.Item.IsEmpty && otherCounter.Item.IsEmpty && trash.Item.IsEmpty, "Disposal left a duplicate.");
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - finishedAt > 0.1f) Finish("PASS: host supply assembly in hands, counter/stove placement, preserved plate identity and stopped cooking beyond burn time.", 0);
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
                case 1:
                    if (kind == 6) { Require(held.Identifier == plateId && buns.Item.IsEmpty, "Client supply result was not retained in hands."); phase = 2; }
                    else if (kind == 5 && Reach(player, buns))
                    {
                        Request(player, buns);
                        if (!sentDuplicate) { player.RequestInteraction(buns); sentDuplicate = true; }
                    }
                    break;
                case 2: if (kind == 0 && Is(counter, 6)) phase = 3; else if (kind == 6) Request(player, counter); break;
                case 3: if (kind == 1) phase = 4; else Request(player, meat); break;
                case 4: if (kind == 0 && !stove.Item.IsEmpty) phase = 5; else if (kind == 1) Request(player, stove); break;
                case 5: if (kind == 6) phase = 6; else if (Is(counter, 6)) Request(player, counter); break;
                case 6:
                    if (kind == 0 && Is(stove, 7)) { Require(stove.Item.Identifier == plateId, "Client stove combination lost plate."); phase = 7; phaseAt = Time.realtimeSinceStartup; }
                    else if (kind == 6) Request(player, stove);
                    break;
                case 7:
                    if (kind == 7) phase = 8;
                    else
                    {
                        Require(Is(stove, 7) && stove.Item.HeatingSeconds == 0, "Client plated food continued heating.");
                        if (Time.realtimeSinceStartup - phaseAt > 3.6f) Request(player, stove);
                    }
                    break;
                case 8: if (kind == 0 && Is(otherCounter, 7)) phase = 9; else if (kind == 7) Request(player, otherCounter); break;
                case 9: if (kind == 7) phase = 10; else Request(player, otherCounter); break;
                case 10:
                    if (kind == 7 && Reach(player, trash))
                    {
                        if (atTrash < 0) atTrash = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - atTrash > 0.25f) Request(player, trash);
                    }
                    else if (kind == 0 && Reach(player, trash))
                    {
                        if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                        if (Time.realtimeSinceStartup - finishedAt > 0.3f) Finish("PASS: client confirmed hand assembly at source, duplicate protection, hot-surface result, stopped cooking and separate pickup/transfer/disposal.", 0);
                    }
                    break;
            }
        }
        private void Move(RestaurantPlayerInteractionNetwork player, RestaurantStation station, int next) { Place(player, station.transform.position + new Vector3(0, 1.08f, -1.7f)); phase = next; }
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
            enabled = false; Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Surface-" + role + ".result"), message);
            if (role == "host" && code == 0) StartCoroutine(QuitAfterClient()); else Application.Quit(code);
        }
        private static IEnumerator QuitAfterClient() { yield return new WaitForSecondsRealtime(2); Application.Quit(0); }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
#endif
