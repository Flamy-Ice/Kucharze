using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Presents scene-loading status without owning scene changes or the match clock.
    [DisallowMultipleComponent]
    public sealed class HudLoadingScreen : MonoBehaviour
    {
        [SerializeField] private GameObject content;
        [SerializeField] private Text status;
        [SerializeField] private RectTransform spinner;
        public bool IsVisible => content != null && content.activeSelf;
        public bool IsWaiting { get; private set; }

        public void Present(bool visible, bool waiting)
        {
            IsWaiting = visible && waiting;
            if (status != null) status.text = IsWaiting
                ? "Waiting for other players..." : "Loading...";
            if (content != null && content.activeSelf != visible) content.SetActive(visible);
        }

        private void Update()
        {
            if (IsVisible && spinner != null)
                spinner.Rotate(0, 0, -150 * Time.unscaledDeltaTime);
        }
    }
}
