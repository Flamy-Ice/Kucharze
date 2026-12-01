using UnityEngine;

namespace ModularMovement
{
    // Blends the holding pose from confirmed hands while the normal animation still controls the legs.
    [DefaultExecutionOrder(110), DisallowMultipleComponent]
    [RequireComponent(typeof(RestaurantCarrier), typeof(PlayerAnimation))]
    public sealed class RestaurantCarryAnimation : MonoBehaviour
    {
        public const string LayerName = "Restaurant Carry";
        [SerializeField, Min(0.01f), Tooltip("Time to blend the holding pose in or out, in seconds.")] private float blendSeconds = 0.12f;
        private RestaurantCarrier carrier;
        private PlayerAnimation animationView;
        private Animator bound;
        private RuntimeAnimatorController controller;
        private int layer = -1;
        public bool IsHolding => carrier != null && !carrier.Item.IsEmpty;
        private void OnEnable() { carrier = GetComponent<RestaurantCarrier>(); animationView = GetComponent<PlayerAnimation>(); }
        private void Update()
        {
            Animator candidate = animationView != null ? animationView.ResolvedAnimator : null;
            if (candidate != bound || candidate != null && candidate.runtimeAnimatorController != controller)
            {
                ClearLayer(); bound = candidate; controller = bound != null ? bound.runtimeAnimatorController : null;
                layer = bound != null && controller != null ? bound.GetLayerIndex(LayerName) : -1;
            }
            if (bound == null || !bound.isActiveAndEnabled || layer < 0) return;
            float duration = float.IsNaN(blendSeconds) || float.IsInfinity(blendSeconds) ? 0.12f : Mathf.Max(0.01f, blendSeconds);
            bound.SetLayerWeight(layer, Mathf.MoveTowards(bound.GetLayerWeight(layer), IsHolding ? 1 : 0, Time.deltaTime / duration));
        }
        private void ClearLayer()
        {
            if (bound != null && bound.runtimeAnimatorController == controller && layer >= 0 && layer < bound.layerCount && bound.GetLayerName(layer) == LayerName)
                bound.SetLayerWeight(layer, 0);
            bound = null; controller = null; layer = -1;
        }
        private void OnDisable() => ClearLayer();
    }
}
