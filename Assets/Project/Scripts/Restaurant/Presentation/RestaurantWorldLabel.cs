using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Creates a small readable station label and faces it toward the gameplay camera.
    internal static class RestaurantWorldLabel
    {
        public static TMP_Text Create(Transform parent, string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(Image)); root.transform.SetParent(parent, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.07f, 0.92f); root.GetComponent<Image>().raycastTarget = false;
            var rect = (RectTransform)root.transform; rect.sizeDelta = new Vector2(320, 86); rect.localScale = Vector3.one * 0.008f;
            var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); text.transform.SetParent(root.transform, false);
            rect = (RectTransform)text.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8, 4); rect.offsetMax = new Vector2(-8, -4);
            var label = text.GetComponent<TextMeshProUGUI>(); label.fontSize = 23; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            return label;
        }
        public static void Position(TMP_Text label, Vector3 position)
        {
            label.transform.parent.position = position;
            if (Camera.main != null) label.transform.parent.rotation = Camera.main.transform.rotation;
        }
    }
}
