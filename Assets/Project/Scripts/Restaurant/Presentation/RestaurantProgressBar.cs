using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Adds a small reusable progress strip to world-space restaurant labels.
    internal static class RestaurantProgressBar
    {
        public static Image Create(Transform parent)
        {
            var track = new GameObject("Progress track", typeof(RectTransform), typeof(Image)); track.transform.SetParent(parent, false);
            var rect = (RectTransform)track.transform; rect.anchorMin = new Vector2(.05f, .035f); rect.anchorMax = new Vector2(.95f, .14f);
            rect.offsetMin = rect.offsetMax = Vector2.zero; track.GetComponent<Image>().color = new Color(.15f, .18f, .18f);
            var fill = new GameObject("Progress", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(track.transform, false);
            rect = (RectTransform)fill.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = fill.GetComponent<Image>(); image.raycastTarget = false; track.GetComponent<Image>().raycastTarget = false; return image;
        }
        public static void Set(Image image, float progress, bool patience)
        {
            image.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1);
            image.color = patience && progress < .25f ? new Color(.95f, .23f, .18f) : patience && progress < .5f
                ? new Color(1, .7f, .2f) : new Color(.3f, .8f, .48f);
        }
    }
}
