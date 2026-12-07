using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Displays the local player's existing dash recovery without changing its input or rules.
    public sealed class DashButtonCooldown : MonoBehaviour
    {
        [SerializeField] private Image recoveryFill;
        [SerializeField] private TMP_Text remainingText;
        private PlayerDash dash;
        private float nextSearch;
        private bool explicitlyBound;
        public void Bind(PlayerDash value) { dash = value; explicitlyBound = true; }
        private void LateUpdate()
        {
            if (!explicitlyBound && (dash == null || !dash.isActiveAndEnabled) && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 0.25f;
                dash = null;
                foreach (var candidate in FindObjectsByType<PlayerDash>())
                    if (candidate.isActiveAndEnabled && candidate.TryGetComponent(out PlayerInputActions input) && input.InputEnabled)
                    { dash = candidate; break; }
            }
            bool busy = dash != null && dash.isActiveAndEnabled && (dash.IsDashing || dash.CooldownRemaining > 0);
            if (recoveryFill != null) recoveryFill.fillAmount = busy ? 1 : 0;
            // Clear legacy scene labels as well as newly configured buttons.
            if (remainingText != null) { remainingText.text = ""; remainingText.gameObject.SetActive(false); }
        }
    }
}
