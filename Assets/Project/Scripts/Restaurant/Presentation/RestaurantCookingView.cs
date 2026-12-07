using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Shows confirmed cooking progress above a stove without advancing its timer.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStove))]
    public sealed class RestaurantCookingView : MonoBehaviour
    {
        private RestaurantStation station;
        private RestaurantStove stove;
        private GameObject display;
        private Image fill;
        private TMP_Text label;
        public string Status => label != null ? label.text : string.Empty;
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            station = GetComponent<RestaurantStation>(); stove = GetComponent<RestaurantStove>();
            display = new GameObject("Cooking Progress", typeof(RectTransform), typeof(Canvas));
            display.transform.SetParent(transform, false);
            display.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)display.transform; rect.sizeDelta = new Vector2(180, 50); rect.localScale = Vector3.one * 0.01f;
            Image background = Box("Background", display.transform, new Color(0.06f, 0.07f, 0.09f, 0.95f));
            fill = Box("Progress", background.transform, Color.green);
            var text = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(display.transform, false);
            label = text.GetComponent<TextMeshProUGUI>(); label.fontSize = 21; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            var textRect = (RectTransform)text.transform; textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            label.color = Color.white;
        }
        private static Image Box(string name, Transform parent, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            var rect = (RectTransform)obj.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }
        private void LateUpdate()
        {
            if (display == null) return;
            bool visible = stove.Cooking != null && stove.Cooking.Supports(station.Item);
            display.SetActive(visible);
            if (!visible) return;
            var definition = stove.Cooking;
            bool burnt = station.Item.Definition == definition.Burnt;
            bool ready = station.Item.Definition == definition.Cooked;
            float elapsed = ready ? Mathf.Max(definition.CookSeconds, station.Item.HeatingSeconds) : station.Item.HeatingSeconds;
            float progress = ready ? 1 - (elapsed - definition.CookSeconds) / definition.BurnSeconds : elapsed / definition.CookSeconds;
            fill.rectTransform.anchorMax = new Vector2(burnt ? 1 : Mathf.Clamp01(progress), 1);
            fill.color = burnt ? new Color(0.6f, 0.08f, 0.05f) : ready ? new Color(0.1f, 0.55f, 0.15f) : new Color(0.65f, 0.35f, 0.03f);
            label.text = burnt ? definition.OverheatedLabel : ready ? "READY · " + Mathf.Max(0, definition.CookSeconds + definition.BurnSeconds - elapsed).ToString("0.0") + "s" : "COOKING " + Mathf.RoundToInt(progress * 100) + "%";
            display.transform.position = station.ItemPosition + Vector3.up * 0.7f;
            if (Camera.main != null) display.transform.rotation = Camera.main.transform.rotation;
        }
        private void OnDisable() { if (display != null) { display.SetActive(false); Destroy(display); } }
    }
}
