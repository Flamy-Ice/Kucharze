using UnityEngine;

namespace ModularMovement
{
    // Reuses the chef's idle, locomotion and looping interaction clips for the guest.
    public sealed class RestaurantGuestAnimation : MonoBehaviour
    {
        private static readonly int Move = Animator.StringToHash(PlayerAnimation.StateParameterName);
        private static readonly int Speed = Animator.StringToHash(PlayerAnimation.RunSpeedParameterName);
        private RestaurantGuestBody guest;
        private Animator animator;
        private int interactionLayer;
        private bool wasEating;

        internal void Bind(RestaurantGuestBody body)
        {
            guest = body;
            animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            // The chef clips contain footsteps that belong to the player audio system.
            animator.fireEvents = false;
            interactionLayer = animator.GetLayerIndex(RestaurantPreparationAnimation.LayerName);
            animator.SetFloat(Speed, .65f);

            var color = new Color(.25f, .90f, .16f);
            var properties = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < Mathf.Min(2, materials.Length); i++)
                {
                    renderer.GetPropertyBlock(properties, i);
                    properties.SetColor("_BaseColor", color);
                    properties.SetColor("_EmissionColor", color * .15f);
                    renderer.SetPropertyBlock(properties, i);
                }
            }
        }

        private void Update()
        {
            if (guest == null || animator == null) return;
            animator.SetInteger(Move, guest.Walking ? PlayerAnimation.RunState : PlayerAnimation.IdleState);
            var position = transform.localPosition;
            position.y = Mathf.MoveTowards(position.y, guest.Seated ? -.24f : 0f, Time.deltaTime * 2f);
            transform.localPosition = position;

            if (interactionLayer < 0) return;
            if (guest.Eating && !wasEating) animator.Play("Interact", interactionLayer, 0);
            animator.SetLayerWeight(interactionLayer, Mathf.MoveTowards(animator.GetLayerWeight(interactionLayer),
                guest.Eating ? 1f : 0f, Time.deltaTime * 12f));
            wasEating = guest.Eating;
        }
    }
}
