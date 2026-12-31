#if KUCHARZE_ONLINE
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Shows each level's icon, availability and shared selection in the lobby room.
    [DisallowMultipleComponent]
    public sealed class LobbyLevelRoomView : MonoBehaviour
    {
        [SerializeField] private Renderer[] pads = new Renderer[9];
        [SerializeField] private Renderer[] selectedCenters = new Renderer[9];
        [SerializeField] private TMP_Text[] titles = new TMP_Text[9];
        [SerializeField] private SpriteRenderer[] icons = new SpriteRenderer[9];
        [SerializeField] private TextMesh[] placeholders = new TextMesh[9];
        private LobbyConnectionView view;
        private MaterialPropertyBlock properties;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color32 LightCaption = new Color32(255, 248, 220, 255);
        private static readonly Color32 DarkCaption = new Color32(28, 53, 32, 255);

        private void LateUpdate()
        {
            // Create native drawing data on the main thread, including after script reloads.
            if (properties == null) properties = new MaterialPropertyBlock();
            if (view == null && NetworkManager.Singleton != null)
                view = NetworkManager.Singleton.GetComponent<LobbyConnectionView>();
            LobbyLevelSelection selection = view != null && view.Session != null ? view.Session.LevelSelection : null;
            for (int index = 0; index < 9; index++)
            {
                bool available = selection != null && selection.IsLevelAvailable(index);
                bool chosen = selection != null && selection.HasSelection && selection.SelectedIndex == index;
                if (pads != null && index < pads.Length && pads[index] != null)
                {
                    properties.Clear();
                    // This renderer includes the wooden frame. Selection only switches the inset below.
                    properties.SetColor(BaseColor, available ? Color.white : new Color(0.38f, 0.40f, 0.41f));
                    pads[index].SetPropertyBlock(properties);
                }
                if (selectedCenters != null && index < selectedCenters.Length && selectedCenters[index] != null)
                    selectedCenters[index].enabled = chosen;
                if (titles != null && index < titles.Length && titles[index] != null)
                {
                    string title = selection != null ? selection.GetTitle(index) : "Level " + (index + 1);
                    string text = available || selection == null ? title : title + "\nUNAVAILABLE";
                    if (titles[index].text != text) titles[index].text = text;
                    Color caption = chosen ? DarkCaption : LightCaption;
                    if (titles[index].color != caption) titles[index].color = caption;
                }
                Sprite icon = selection != null ? selection.GetIcon(index) : null;
                if (icons != null && index < icons.Length && icons[index] != null && icons[index].sprite != icon)
                {
                    icons[index].sprite = icon;
                    if (icon != null)
                    {
                        Vector2 size = icon.bounds.size;
                        float scale = 0.9f / Mathf.Max(0.001f, Mathf.Max(size.x, size.y));
                        icons[index].transform.localScale = new Vector3(scale, scale, 1);
                    }
                }
                if (placeholders != null && index < placeholders.Length && placeholders[index] != null)
                    placeholders[index].gameObject.SetActive(icon == null);
            }
        }
    }
}
#endif
