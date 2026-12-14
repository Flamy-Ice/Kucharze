#if KUCHARZE_ONLINE
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ModularMovement
{
    // Faces a nickname label toward the current camera throughout the online session.
    [DisallowMultipleComponent]
    public sealed class LobbyPlayerNameplate : MonoBehaviour
    {
        [SerializeField] private TextMeshPro label;
        [SerializeField] private string lobbyScene;
        [SerializeField] private Vector3 offset = new Vector3(0, 2.3f, 0);
        private LobbyPlayerNickname nickname;
        private PlayerNetworkAppearance appearance;
        private Camera viewCamera;

        private void Awake()
        {
            nickname = GetComponent<LobbyPlayerNickname>();
            appearance = GetComponent<PlayerNetworkAppearance>();
        }

        private void LateUpdate()
        {
            if (label == null) return;
            Scene scene = SceneManager.GetActiveScene();
            if (viewCamera == null || viewCamera.gameObject.scene != scene) viewCamera = Camera.main;
            bool visible = nickname != null && nickname.IsSpawned
                && (scene.path == lobbyScene || viewCamera != null && viewCamera.gameObject.scene == scene);
            if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
            if (!visible || viewCamera == null) return;
            label.transform.SetPositionAndRotation(transform.position + offset, viewCamera.transform.rotation);
            string text = nickname.Nickname;
            if (label.text != text) label.text = text;
            int paletteIndex = appearance != null ? appearance.PaletteIndex : 0;
            Color color = Color.Lerp(LobbyPlayerColors.Get(paletteIndex), Color.white, 0.25f);
            if (label.color != color) label.color = color;
        }
    }
}
#endif
