using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if KUCHARZE_ONLINE
using Unity.Netcode;
#endif

namespace ModularMovement
{
    // Opens a local menu without pausing the shared online game.
    [DisallowMultipleComponent]
    public sealed class HudGameMenu : MonoBehaviour
    {
        [SerializeField] private Button menuButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject[] touchControls;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button optionsBackButton;
        [SerializeField] private GameObject menuContent;
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private Button recipesButton, recipesBackButton;
        [SerializeField] private GameObject recipesPanel;
        [SerializeField, InspectorName("Open / Close Sound")] private AudioClip openSound;
        private bool[] controlsWereActive;
        private PlayerInputActions blockedInput;
        private bool controlsWereBlocked;
        private bool pendingSelection;
        private Selectable preferredSelection;
        public bool IsOpen => panel != null && panel.activeSelf;

        private void OnEnable()
        {
            menuButton.onClick.AddListener(Open);
            resumeButton.onClick.AddListener(Close);
            leaveButton.onClick.AddListener(Leave);
            if (optionsButton != null) optionsButton.onClick.AddListener(OpenOptions);
            if (optionsBackButton != null) optionsBackButton.onClick.AddListener(BackToMenu);
            if (recipesButton != null) recipesButton.onClick.AddListener(OpenRecipes);
            if (recipesBackButton != null) recipesBackButton.onClick.AddListener(BackToMenu);
        }

        private void Update()
        {
            if(IsOpen) MenuInputMode.ReadNavigationInput();
            bool toggle=Gamepad.current!=null && Gamepad.current.startButton.wasPressedThisFrame;
            bool back=Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
                || IsOpen && Gamepad.current!=null && Gamepad.current.buttonEast.wasPressedThisFrame;
            if(toggle) { MenuInputMode.UseNavigation(); if(IsOpen) Close(); else Open(); }
            else if(back && !MenuInputMode.BackConsumedThisFrame)
            {
                if(IsOpen && optionsPanel!=null && optionsPanel.activeSelf)
                    foreach(var dropdown in optionsPanel.GetComponentsInChildren<Dropdown>())
                        if(dropdown.transform.Find("Dropdown List")!=null) return;
                if (IsOpen && recipesPanel != null && recipesPanel.activeSelf && recipesBackButton != null
                    && recipesBackButton.IsActive() && recipesBackButton.IsInteractable())
                    recipesBackButton.onClick.Invoke();
                else if (IsOpen && (optionsPanel != null && optionsPanel.activeSelf || recipesPanel != null && recipesPanel.activeSelf)) BackToMenu();
                else if (IsOpen) Close(); else Open();
            }
        }

        private void LateUpdate()
        {
            if(!IsOpen || EventSystem.current==null) return;
            if(!MenuInputMode.UsingNavigation) { pendingSelection=false; preferredSelection=null; return; }
            var root=optionsPanel!=null && optionsPanel.activeSelf ? optionsPanel
                : recipesPanel!=null && recipesPanel.activeSelf ? recipesPanel : menuContent;
            if(root==null) return;
            var selected=EventSystem.current.currentSelectedGameObject;
            var control=selected!=null ? selected.GetComponent<Selectable>() : null;
            if(!pendingSelection && control!=null && control.IsActive() && control.IsInteractable()
                && control.transform.IsChildOf(root.transform)) return;
            var scope=root.GetComponent<MenuNavigationScope>();
            var target=preferredSelection!=null && preferredSelection.IsActive() && preferredSelection.IsInteractable()
                ? preferredSelection : scope!=null ? scope.FirstAvailable : null;
            // Options becomes interactable during its entrance; retry until its controls are available.
            if(target==null) return;
            EventSystem.current.SetSelectedGameObject(target.gameObject);
            pendingSelection=false; preferredSelection=null;
        }

        public void Open()
        {
            if (panel == null || IsOpen) return;
            var loadingScreen = FindAnyObjectByType<HudLoadingScreen>();
            if (loadingScreen != null && (loadingScreen.IsVisible || loadingScreen.IsCountingDown)) return;
            if (FindAnyObjectByType<HudServiceResultScreen>() != null) return;
#if KUCHARZE_ONLINE
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && manager.LocalClient != null && manager.LocalClient.PlayerObject != null)
                blockedInput = manager.LocalClient.PlayerObject.GetComponent<PlayerInputActions>();
            if (manager == null || !manager.IsListening)
#endif
            {
                PlayerInputActions candidate = null;
                int count = 0;
                foreach (var context in FindObjectsByType<PlayerContext>())
                    if (context.gameObject.scene == gameObject.scene)
                    { candidate = context.GetComponent<PlayerInputActions>(); count++; }
                if (count == 1) blockedInput = candidate;
            }
            if (blockedInput != null)
            {
                controlsWereBlocked = blockedInput.ControlsBlocked;
                blockedInput.SetControlsBlocked(true);
            }
            controlsWereActive = new bool[touchControls.Length];
            for (int i = 0; i < touchControls.Length; i++)
            {
                if (touchControls[i] == null) continue;
                controlsWereActive[i] = touchControls[i].activeSelf;
                touchControls[i].SetActive(false);
            }
            panel.SetActive(true);
            MenuAudioSettings.Instance?.PlayEffect(openSound);
            BackToMenu();
        }

        public void OpenOptions()
        {
            if (!IsOpen || optionsPanel == null) return;
            if (menuContent != null) menuContent.SetActive(false);
            optionsPanel.SetActive(true);
            if(recipesPanel!=null) recipesPanel.SetActive(false);
            SelectFirst(optionsPanel);
        }

        public void OpenRecipes()
        {
            if(!IsOpen || recipesPanel==null) return;
            if(menuContent!=null) menuContent.SetActive(false);
            if(optionsPanel!=null) optionsPanel.SetActive(false);
            recipesPanel.SetActive(true);
            SelectFirst(recipesPanel);
        }

        private void SelectFirst(GameObject root)
        {
            if(root==null) return;
            pendingSelection=true; preferredSelection=null;
            if(EventSystem.current!=null) EventSystem.current.SetSelectedGameObject(null);
        }

        public void BackToMenu()
        {
            bool returningFromRecipes=recipesPanel!=null && recipesPanel.activeSelf;
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (recipesPanel != null) recipesPanel.SetActive(false);
            if (menuContent != null) menuContent.SetActive(true);
            if(IsOpen) SelectFirst(menuContent);
            if(IsOpen && returningFromRecipes && recipesButton!=null && EventSystem.current!=null)
                preferredSelection=recipesButton;
        }

        public void Close()
        {
            if (IsOpen) MenuAudioSettings.Instance?.PlayEffect(openSound);
            Dismiss();
        }

        public void Dismiss()
        {
            BackToMenu();
            if (panel != null) panel.SetActive(false);
            pendingSelection=false; preferredSelection=null;
            if(EventSystem.current!=null && EventSystem.current.currentSelectedGameObject!=null && panel!=null
                && EventSystem.current.currentSelectedGameObject.transform.IsChildOf(panel.transform)) EventSystem.current.SetSelectedGameObject(null);
            if (blockedInput != null) blockedInput.SetControlsBlocked(controlsWereBlocked);
            blockedInput = null;
            if (controlsWereActive == null) return;
            for (int i = 0; i < touchControls.Length; i++)
                if (touchControls[i] != null) touchControls[i].SetActive(controlsWereActive[i]);
            controlsWereActive = null;
        }

        private void Leave()
        {
            Dismiss();
#if KUCHARZE_ONLINE
            var manager = NetworkManager.Singleton;
            if (manager == null) return;
            if (manager.TryGetComponent(out RelayConnection connection)) connection.Disconnect();
            else manager.Shutdown();
#endif
        }

        private void OnDisable()
        {
            menuButton.onClick.RemoveListener(Open);
            resumeButton.onClick.RemoveListener(Close);
            leaveButton.onClick.RemoveListener(Leave);
            if (optionsButton != null) optionsButton.onClick.RemoveListener(OpenOptions);
            if (optionsBackButton != null) optionsBackButton.onClick.RemoveListener(BackToMenu);
            if (recipesButton != null) recipesButton.onClick.RemoveListener(OpenRecipes);
            if (recipesBackButton != null) recipesBackButton.onClick.RemoveListener(BackToMenu);
            Dismiss();
        }
    }
}
