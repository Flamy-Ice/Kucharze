using UnityEngine;

namespace ModularMovement
{
    // Plays the full interaction clip only while this player's work is confirmed.
    [DefaultExecutionOrder(120), DisallowMultipleComponent]
    [RequireComponent(typeof(RestaurantPreparationAction), typeof(PlayerAnimation))]
    public sealed class RestaurantPreparationAnimation : MonoBehaviour
    {
        public const string LayerName = "Restaurant Preparation";
        private RestaurantPreparationAction action;
        private PlayerAnimation animationView;
        private Animator bound;
        private RuntimeAnimatorController controller;
        private int layer = -1;
        private bool wasWorking;
        private void OnEnable() { action = GetComponent<RestaurantPreparationAction>(); animationView = GetComponent<PlayerAnimation>(); }
        private void Update()
        {
            var candidate = animationView != null ? animationView.ResolvedAnimator : null;
            if (candidate != bound || candidate != null && candidate.runtimeAnimatorController != controller)
            {
                Clear(); bound = candidate; controller = bound != null ? bound.runtimeAnimatorController : null;
                layer = bound != null && controller != null ? bound.GetLayerIndex(LayerName) : -1;
            }
            if (bound == null || !bound.isActiveAndEnabled || layer < 0) return;
            bool working = action != null && action.isActiveAndEnabled && action.IsWorking;
            if (working && !wasWorking) bound.Play("Interact", layer, 0);
            bound.SetLayerWeight(layer, Mathf.MoveTowards(bound.GetLayerWeight(layer), working ? 1 : 0, Time.deltaTime / 0.08f));
            wasWorking = working;
        }
        private void Clear()
        {
            if (bound != null && bound.runtimeAnimatorController == controller && layer >= 0 && layer < bound.layerCount)
                bound.SetLayerWeight(layer, 0);
            layer = -1; bound = null; controller = null; wasWorking = false;
        }
        private void OnDisable() => Clear();
    }
}
