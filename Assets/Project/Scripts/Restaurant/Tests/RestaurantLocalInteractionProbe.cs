using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ModularMovement
{
    // Checks local targeting and presentation only with an explicit development-test argument.
    [AddComponentMenu("")]
    public sealed class RestaurantLocalInteractionProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if ((!Application.isEditor && !Debug.isDebugBuild) || !Environment.GetCommandLineArgs().Contains("-kucharze-restaurant-local")) return;
            new GameObject("Explicit Local Restaurant Probe").AddComponent<RestaurantLocalInteractionProbe>();
        }
        private IEnumerator Start()
        {
            IEnumerator checks = Check();
            while (true)
            {
                object current;
                try { if (!checks.MoveNext()) break; current = checks.Current; }
                catch (Exception exception) { Finish("FAILED: " + exception, 1); yield break; }
                yield return current;
            }
            Finish("PASS: local target selection, single carried visual, counter transfer, menu input blocking, independent players and scene save/reload.", 0);
        }
        private IEnumerator Check()
        {
            RestaurantCarrier[] carriers = FindObjectsByType<RestaurantCarrier>().OrderBy(carrier => carrier.name).ToArray();
            Require(carriers.Length == 2, "Expected two local example players.");
            RestaurantCarrier actor = carriers[0];
            RestaurantCarrier other = carriers[1];
            IEnumerator keyboardChecks = RestaurantKeyboardControlsChecks.Run(actor, other);
            while (keyboardChecks.MoveNext()) yield return keyboardChecks.Current;
            IEnumerator contacts = RestaurantDashContactChecks.Run(actor, other);
            while (contacts.MoveNext()) yield return contacts.Current;
            RestaurantStation supply = FindObjectsByType<RestaurantStation>().Single(station => station.Kind == RestaurantStationKind.IngredientSupply && station.SuppliedIngredient != null && station.SuppliedIngredient.Identifier == 1);
            RestaurantStation counter = FindObjectsByType<RestaurantStation>().Where(station => station.Kind == RestaurantStationKind.Counter && Mathf.Abs(station.transform.position.z) < 0.1f)
                .OrderBy(station => station.transform.position.x).First();
            IEnumerator locomotion = CheckBlockedLocomotion(actor, counter);
            while (locomotion.MoveNext()) yield return locomotion.Current;
            Place(actor, supply.transform.position + new Vector3(0, 1.08f, -1.7f));
            Place(other, new Vector3(3, 1.08f, -4));
            var controller = actor.GetComponent<RestaurantInteractionController>();
            yield return null; yield return null;
            Require(controller.Target == supply, "Nearest reachable fridge was not selected.");
            Require(actor.GetComponentsInChildren<LineRenderer>().Any(line => line.enabled), "The local target highlight is missing.");
            controller.Interact();
            yield return null;
            Require(!actor.Item.IsEmpty && other.Item.IsEmpty, "Pickup changed the wrong player or failed.");
            controller.Interact();
            yield return null;
            Require(actor.Item.IsEmpty, "Interacting with the fridge while holding meat did not return it.");
            controller.Interact();
            yield return null;
            Require(!actor.Item.IsEmpty, "Could not take meat after returning it.");
            ulong identity = actor.Item.Identifier;
            string visualName = actor.Item.Definition.VisualPrefab.name + "(Clone)";
            Transform visual = actor.transform.Cast<Transform>().Single(child => child.name == visualName);
            Require(Vector3.Distance(visual.position, actor.ItemPosition) < 0.01f && visual.GetComponentsInChildren<Collider>().Length == 0,
                "Carried visual has the wrong position or added collision geometry.");
            Place(actor, counter.transform.position + new Vector3(0, 1.08f, -1.7f));
            yield return null; yield return null;
            Require(controller.Target == counter, "The target did not change to the counter.");
            var input = actor.GetComponent<PlayerInputActions>();
            input.SetControlsBlocked(true);
            controller.Interact();
            Require(actor.Item.Identifier == identity && counter.Item.IsEmpty, "A blocked player still interacted.");
            input.SetControlsBlocked(false);
            yield return null;
            controller.Interact();
            yield return null;
            Require(actor.Item.IsEmpty && counter.Item.Identifier == identity, "Placing did not move the ingredient to the counter.");
            Require(!actor.transform.Cast<Transform>().Any(child => child.name == visualName), "Placing left a duplicate carried visual.");
            controller.Interact();
            yield return null;
            Require(actor.Item.Identifier == identity && counter.Item.IsEmpty, "Picking up changed the ingredient identity.");
            Require(FindObjectsByType<TMP_Text>().Any(label => label.text.Contains("Place on counter")), "The interaction prompt did not update.");
            IEnumerator cooking = RestaurantCookingChecks.Run(actor, other);
            while (cooking.MoveNext()) yield return cooking.Current;
            IEnumerator disposal = RestaurantDisposalChecks.Run(actor, other);
            while (disposal.MoveNext()) yield return disposal.Current;
            IEnumerator burger = RestaurantBurgerChecks.Run(actor, other);
            while (burger.MoveNext()) yield return burger.Current;
            IEnumerator flexible = RestaurantFlexibleAssemblyChecks.Run(actor, other);
            while (flexible.MoveNext()) yield return flexible.Current;
            IEnumerator surfaces = RestaurantAssemblySurfaceChecks.Run(actor);
            while (surfaces.MoveNext()) yield return surfaces.Current;
            Capture(Camera.main);
        }
        private static void Place(RestaurantCarrier carrier, Vector3 position)
        {
            carrier.GetComponent<PlayerMovementResolver>().SimulationEnabled = false;
            var motor = carrier.GetComponent<PlayerMotor>(); var snapshot = motor.CaptureSimulation();
            snapshot.Position = position; snapshot.Velocity = Vector3.zero; snapshot.RequestedHorizontalVelocity = Vector3.zero;
            snapshot.ImpulseVelocity = snapshot.AppliedImpulseVelocity = Vector3.zero; snapshot.ImpulseRemaining = snapshot.ImpulseDuration = 0;
            motor.RestoreSimulation(snapshot);
            var rotation = carrier.GetComponent<PlayerRotation>();
            rotation.enabled = false; rotation.ResolvedModel.rotation = Quaternion.identity;
            Physics.SyncTransforms();
        }
        private static IEnumerator CheckBlockedLocomotion(RestaurantCarrier actor, RestaurantStation counter)
        {
            Place(actor, counter.transform.position + new Vector3(0, 1.08f, -3));
            var resolver = actor.GetComponent<PlayerMovementResolver>();
            resolver.ManualSimulation = true; resolver.SimulationEnabled = true;
            var rotation = actor.GetComponent<PlayerRotation>(); rotation.enabled = true;
            Require(Mathf.Abs(rotation.RotationSpeed - 1080) < 0.1f, "The example did not save fast gradual turning.");
            for (int step = 0; step < 120; step++) resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = Vector2.up });
            Vector3 blockedPosition = actor.transform.position;
            yield return new WaitForSecondsRealtime(0.25f);
            var animation = actor.GetComponent<PlayerAnimation>(); Animator animator = animation.ResolvedAnimator;
            Require(!actor.GetComponent<PlayerStates>().IsMoving && animation.CurrentState == PlayerAnimation.RunState,
                "A blocked attempt did not keep locomotion presentation separate from actual displacement.");
            Require(Mathf.Abs(animator.GetFloat(PlayerAnimation.RunSpeedParameterName) - 1) < 0.001f, "Collision slowed the actual Animator playback multiplier.");
            Require(animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "The actual Animator did not enter Run while blocked.");
            float phase = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            float clipLength = animator.GetCurrentAnimatorClipInfo(0)[0].clip.length;
            yield return new WaitForSecondsRealtime(0.2f);
            Require((animator.GetCurrentAnimatorStateInfo(0).normalizedTime - phase) * clipLength > 0.1f, "The blocked Run clip stopped advancing normally.");
            Require(Vector3.Distance(actor.transform.position, blockedPosition) < 0.001f, "Animation moved the collision root through the counter.");
            resolver.Simulate(1f / 60, new PlayerInputSnapshot { Move = new Vector2(-1, 1) });
            yield return new WaitForSecondsRealtime(0.1f);
            Require(Vector3.Dot(rotation.ResolvedModel.forward, new Vector3(-1, 0, 1).normalized) > 0.999f, "W+A did not quickly face the chosen diagonal at a counter.");
            Require(Mathf.Abs(animator.GetFloat(PlayerAnimation.RunSpeedParameterName) - 1) < 0.001f, "Diagonal sliding slowed the clip.");
            Debug.Log("PASS: actual Animator advances normally while blocked; diagonal facing is immediate and root collisions remain intact.");
        }
        internal static void Capture(Camera camera, string filename = "Kucharze-Restaurant-preview.png")
        {
            var target = new RenderTexture(1280, 720, 24);
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target; texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), filename), texture.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; Destroy(target); Destroy(texture); }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string result, int code)
        {
            Debug.Log(result); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-Restaurant-local.result"), result);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
