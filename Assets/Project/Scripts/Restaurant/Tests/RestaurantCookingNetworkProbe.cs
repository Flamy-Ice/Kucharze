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
    // Exercises cooking through real owner requests and server replication only with explicit test arguments.
    public sealed class RestaurantCookingNetworkProbe : MonoBehaviour
    {
        private sealed class IdleInput : IPlayerInputSource { public PlayerInputSnapshot ReadInput() => default; }
        private NetworkManager manager;
        private RestaurantStation supply, counter, stove, trash;
        private string role;
        private int phase;
        private ulong identity;
        private float started, nextRequest, pausedAt = -1, pausedHeat, finishedAt = -1;
        private bool counterSeen;
        private bool burntCounterSeen;
        private float arrivedAtTrash = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            string[] args = Environment.GetCommandLineArgs();
            string role = args.Contains("-kucharze-cooking-host") ? "host" : args.Contains("-kucharze-cooking-client") ? "client" : null;
            if (role == null) return;
            var probe = new GameObject("Explicit Cooking Network Probe").AddComponent<RestaurantCookingNetworkProbe>();
            probe.role = role; probe.started = Time.realtimeSinceStartup; Application.runInBackground = true;
        }
        private void Update()
        {
            try { Check(); }
            catch (Exception exception) { Finish("FAILED: " + role + " phase " + phase + ": " + exception, 1); }
        }
        private void Check()
        {
            if (Time.realtimeSinceStartup - started > 40) throw new InvalidOperationException("Cooking network test timed out.");
            if (manager == null)
            {
                manager = FindAnyObjectByType<NetworkManager>();
                if (manager == null) return;
                manager.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", 7798);
                if (role == "host") manager.StartHost(); else manager.StartClient();
            }
            var actors = FindObjectsByType<RestaurantPlayerInteractionNetwork>().Where(actor => actor.IsSpawned).OrderBy(actor => actor.OwnerClientId).ToArray();
            if (actors.Length != 2 || manager.LocalClient?.PlayerObject == null) return;
            manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>().SetExternalSource(new IdleInput());
            if (stove == null)
            {
                var stations = FindObjectsByType<RestaurantStation>();
                supply = stations.Single(item => item.Kind == RestaurantStationKind.IngredientSupply && item.SuppliedIngredient != null && item.SuppliedIngredient.Identifier == 1);
                stove = stations.Single(item => item.Kind == RestaurantStationKind.Stove);
                trash = stations.Single(item => item.Kind == RestaurantStationKind.Trash);
                counter = stations.Where(item => item.Kind == RestaurantStationKind.Counter && Mathf.Abs(item.transform.position.z) < 0.1f)
                    .OrderBy(item => item.transform.position.x).First();
            }
            Require(stove.HasAuthority == manager.IsServer, "Client received cooking authority.");
            if (role == "host") Server(actors); else Client(actors[1]);
        }
        private void Server(RestaurantPlayerInteractionNetwork[] actors)
        {
            var player = actors[1]; var held = player.GetComponent<RestaurantCarrier>().Item;
            var profile = stove.GetComponent<RestaurantStove>().Cooking;
            if (phase == 0) { Place(actors[0], new Vector3(3, 1.08f, -4)); Place(player, Front(supply)); phase = 1; }
            else if (phase == 1 && held.Definition == profile.Raw)
            { identity = held.Identifier; Place(player, Front(stove)); phase = 2; }
            else if (phase == 2 && held.Definition == profile.Cooked && stove.Item.IsEmpty)
            { Require(held.Identifier == identity && held.HeatingSeconds == 0, "Server did not reset ready meat's timer."); Place(player, Front(counter)); phase = 3; }
            else if (phase == 3)
            {
                if (counter.Item.Definition == profile.Cooked) counterSeen = true;
                if (counterSeen && held.Definition == profile.Cooked && counter.Item.IsEmpty) { Place(player, Front(stove)); phase = 4; }
            }
            else if (phase == 4 && held.Definition == profile.Burnt && stove.Item.IsEmpty)
            { Require(held.Identifier == identity && held.HeatingSeconds == 0, "Server burn timer was not reset on pickup."); Place(player, Front(counter)); phase = 5; }
            else if (phase == 5)
            {
                if (counter.Item.Definition == profile.Burnt) burntCounterSeen = true;
                if (burntCounterSeen && held.Definition == profile.Burnt && counter.Item.IsEmpty) { Place(player, Front(trash)); phase = 6; }
            }
            else if (phase == 6 && held.IsEmpty)
            {
                Require(counter.Item.IsEmpty && stove.Item.IsEmpty && trash.Item.IsEmpty, "Discard left a duplicate food slot.");
                if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                if (Time.realtimeSinceStartup - finishedAt > 0.1f) Finish("PASS: host authoritative cooking, timer reset, item identity and unrestricted disposal through owner RPC.", 0);
            }
        }
        private void Client(RestaurantPlayerInteractionNetwork player)
        {
            var carrier = player.GetComponent<RestaurantCarrier>(); var held = carrier.Item;
            var profile = stove.GetComponent<RestaurantStove>().Cooking;
            if (phase == 0)
            {
                if (held.Definition == profile.Raw) { identity = held.Identifier; phase = 1; }
                else Request(player, supply);
            }
            else if (phase == 1)
            {
                if (held.IsEmpty && stove.Item.Identifier == identity) phase = 2;
                else Request(player, stove);
            }
            else if (phase == 2)
            {
                if (held.Definition == profile.Cooked && stove.Item.IsEmpty) { Require(held.Identifier == identity && held.HeatingSeconds == 0, "Cooked pickup did not preserve state/reset timer."); phase = 3; }
                else if (stove.Item.Definition == profile.Cooked && stove.GetComponent<RestaurantCookingView>().Status.StartsWith("READY")) Request(player, stove);
            }
            else if (phase == 3)
            {
                if (counter.Item.Definition == profile.Cooked)
                {
                    if (!counterSeen) { counterSeen = true; pausedAt = Time.realtimeSinceStartup; pausedHeat = counter.Item.HeatingSeconds; }
                    Require(counter.Item.HeatingSeconds == pausedHeat, "Counter advanced the client's cooking timer.");
                    if (Time.realtimeSinceStartup - pausedAt > 0.4f) Request(player, counter);
                }
                else if (counterSeen && held.Definition == profile.Cooked) phase = 4;
                else if (!held.IsEmpty) Request(player, counter);
            }
            else if (phase == 4)
            {
                if (held.IsEmpty && stove.Item.Identifier == identity) phase = 5;
                else Request(player, stove);
            }
            else if (phase == 5)
            {
                if (held.Definition == profile.Burnt && stove.Item.IsEmpty) { Require(held.HeatingSeconds == 0, "Burnt timer did not reset."); phase = 6; }
                else if (stove.Item.Definition == profile.Burnt && stove.GetComponent<RestaurantCookingView>().Status == "BURNT") Request(player, stove);
            }
            else if (phase == 6)
            {
                if (!held.IsEmpty) Request(player, counter);
                else if (counter.Item.Definition == profile.Burnt)
                {
                    Require(counter.Item.Identifier == identity && counter.Item.HeatingSeconds == 0, "Client counter lost burnt state/reset timer.");
                    phase = 7;
                }
            }
            else if (phase == 7)
            {
                if (held.Definition == profile.Burnt && counter.Item.IsEmpty) phase = 8;
                else Request(player, counter);
            }
            else if (phase == 8)
            {
                if (!held.IsEmpty && RestaurantInteractionRules.CanReach(carrier, trash))
                {
                    if (arrivedAtTrash < 0) arrivedAtTrash = Time.realtimeSinceStartup;
                    if (Time.realtimeSinceStartup - arrivedAtTrash < 0.25f) return;
                    var animation = player.GetComponent<PlayerAnimation>().ResolvedAnimator;
                    int layer = animation.GetLayerIndex(RestaurantCarryAnimation.LayerName);
                    Require(layer >= 0 && animation.GetLayerWeight(layer) > 0.99f, "Client holding pose was missing.");
                    Request(player, trash);
                    // This duplicate still expects the same held identity; it cannot take or delete a new portion.
                    player.RequestInteraction(trash);
                }
                else if (held.IsEmpty && RestaurantInteractionRules.CanReach(carrier, trash))
                {
                    Require(counter.Item.IsEmpty && trash.Item.IsEmpty, "Discard left food in a station.");
                    if (finishedAt < 0) finishedAt = Time.realtimeSinceStartup;
                    if (Time.realtimeSinceStartup - finishedAt > 0.3f) Finish("PASS: client cooking timer reset, carry pose and discarded food with repeated owner RPC protection.", 0);
                }
            }
        }
        private void Request(RestaurantPlayerInteractionNetwork player, RestaurantStation station)
        {
            if (Time.realtimeSinceStartup < nextRequest || !RestaurantInteractionRules.CanReach(player.GetComponent<RestaurantCarrier>(), station)) return;
            nextRequest = Time.realtimeSinceStartup + 0.2f; player.RequestInteraction(station);
        }
        private static Vector3 Front(RestaurantStation station) => station.transform.position + new Vector3(0, 1.08f, -1.7f);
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
            enabled = false; Debug.Log(message);
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Cooking-" + role + ".result"), message);
            if (role == "host" && code == 0) StartCoroutine(QuitAfterClient()); else Application.Quit(code);
        }
        private static IEnumerator QuitAfterClient() { yield return new WaitForSecondsRealtime(2); Application.Quit(0); }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
#endif
