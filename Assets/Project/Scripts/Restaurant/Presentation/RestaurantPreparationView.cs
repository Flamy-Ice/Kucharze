using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Shows confirmed work progress and the matcha stream without advancing the recipe.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantPreparationStation))]
    public sealed class RestaurantPreparationView : MonoBehaviour
    {
        [SerializeField] private GameObject pouringStream;
        [SerializeField] private string progressLabel = "MATCHA";
        [SerializeField] private Color progressColor = new Color(0.3f, 0.65f, 0.12f);
        private RestaurantPreparationStation preparation;
        private GameObject display;
        private Image fill;
        private TMP_Text label;
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            preparation = GetComponent<RestaurantPreparationStation>();
            display = new GameObject("Preparation Progress", typeof(RectTransform), typeof(Canvas));
            display.transform.SetParent(transform, false);
            display.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)display.transform;
            rect.sizeDelta = new Vector2(220, 42); rect.localScale = Vector3.one * 0.01f;
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(display.transform, false);
            Stretch((RectTransform)background.transform);
            background.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.04f, 0.95f);
            var bar = new GameObject("Progress", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(background.transform, false); Stretch((RectTransform)bar.transform);
            fill = bar.GetComponent<Image>(); fill.color = progressColor;
            var text = new GameObject("Status", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(display.transform, false); Stretch((RectTransform)text.transform);
            label = text.GetComponent<TextMeshProUGUI>(); label.fontSize = 20; label.alignment = TextAlignmentOptions.Center;
            foreach (var graphic in display.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private void LateUpdate()
        {
            if (display == null) return;
            bool working = preparation.IsWorking;
            if (pouringStream != null) pouringStream.SetActive(working);
            display.SetActive(working);
            if (!working) return;
            fill.rectTransform.anchorMax = new Vector2(preparation.Progress, 1);
            label.text = progressLabel + " " + Mathf.RoundToInt(preparation.Progress * 100) + "%";
            display.transform.position = preparation.Station.ItemPosition + Vector3.up * 1.15f;
            if (Camera.main != null) display.transform.rotation = Camera.main.transform.rotation;
        }
        private void OnDisable()
        {
            if (pouringStream != null) pouringStream.SetActive(false);
            if (display != null) Destroy(display);
        }
    }
}
