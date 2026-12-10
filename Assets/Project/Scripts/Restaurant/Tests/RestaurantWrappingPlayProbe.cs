using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ModularMovement
{
    // Explicit local test of real timed wrapping on every ordinary worktop, using two independent test actors.
    public sealed class RestaurantWrappingPlayProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isEditor && Environment.GetCommandLineArgs().Contains("-restaurant-wrapping-probe"))
                new GameObject("Explicit ordinary-worktop wrapping probe").AddComponent<RestaurantWrappingPlayProbe>();
        }
        private IEnumerator Start()
        {
            yield return null;
            var scenario = Check();
            while (true)
            {
                object step;
                try { if (!scenario.MoveNext()) break; step = scenario.Current; }
                catch (Exception exception) { Finish("FAILED ordinary wrapping: " + exception, 1); yield break; }
                yield return step;
            }
            Finish("PASS ordinary wrapping: both tortilla recipes, real work duration, raw-tortilla rejection and independent actors on every counter/preparation worktop.", 0);
        }
        private IEnumerator Check()
        {
            var actors = RestaurantProbePlayers.EnsurePair();
            foreach (var actor in actors)
            { actor.GetComponent<RestaurantInteractionInput>().enabled = false; actor.GetComponent<PlayerMovementResolver>().SimulationEnabled = false; }
            foreach (var schedule in FindObjectsByType<RestaurantGuestSchedule>()) schedule.enabled = false;
            var stations = FindObjectsByType<RestaurantStation>().Where(s => s.Kind == RestaurantStationKind.Counter
                || s.Kind == RestaurantStationKind.Preparation && s.GetComponent<RestaurantStove>() == null
                && s.GetComponent<RestaurantPreparationSupply>() == null && s.GetComponent<RestaurantPreparationStation>().Preparation.Input.PlateState != RestaurantPlateState.Dirty).ToArray();
            Require(stations.Length >= 3, "Expected ordinary worktops.");
            foreach (var station in stations)
            {
                var preparation = station.GetComponent<RestaurantPreparationStation>();
                for (int variant = 0; variant < 2; variant++)
                {
                    var actor = actors[variant]; var other = actors[1 - variant];
                    int source = variant == 0 ? 43 : 44, result = variant == 0 ? 45 : 48;
                    var item = RestaurantInteractionRules.CreateItem(actor.Catalog.Find(source));
                    actor.SetItem(item); actor.NotifyChanged(); BurgerRestaurantPlayProbe.Approach(actor, station);
                    Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not place tortilla on " + station.name);
                    Require(other.Item.IsEmpty, "The other actor inherited food.");
                    var action = actor.GetComponent<RestaurantPreparationAction>(); float started = Time.time;
                    while (station.Item.Definition.Identifier != result)
                    {
                        Require(Time.time - started < 2.5f && action.RefreshAuthoritative(station), "Wrapping did not advance on " + station.name);
                        yield return null;
                    }
                    Require(Time.time - started >= .9f && station.Item.Identifier == item.Identifier, "Wrapping skipped its duration or changed identity.");
                    Require(RestaurantInteractionRules.TryInteract(actor, station), "Could not take wrapped tortilla.");
                    actor.SetItem(default); actor.NotifyChanged();
                }
                var raw = RestaurantInteractionRules.CreateItem(actors[0].Catalog.Find(38));
                actors[0].SetItem(raw); actors[0].NotifyChanged(); BurgerRestaurantPlayProbe.Approach(actors[0], station);
                Require(RestaurantInteractionRules.TryInteract(actors[0], station), "Could not place a raw tortilla.");
                Require(!preparation.CanPrepare, "An incomplete tortilla can be wrapped.");
                Require(RestaurantInteractionRules.TryInteract(actors[0], station), "Could not recover a raw tortilla.");
                actors[0].SetItem(default); actors[0].NotifyChanged();
            }
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "RestaurantCleanup-wrapping.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#endif
        }
    }
}
