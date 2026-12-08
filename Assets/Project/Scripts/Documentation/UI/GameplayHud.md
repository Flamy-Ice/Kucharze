# Gameplay HUD

BurgerRestaurant has an opt-in [service HUD](../Restaurant/ServiceLoop.md): the top interaction debug hint is hidden, the existing CountdownTimer shows 3:00 at the bottom, and queue/table patience bars and a result overlay present the service state without pausing global time.

The authored HUD in `Project/Placeholders/Scenes/Development/Kuba.unity` is shared by PC and Android. Existing money, menu, joystick, Dash and player-panel artwork stays in use.

The same HUD is also saved in Lobby.unity as PlayerHUD. Kuba retains its HUD. The lobby keeps its original code panel separately, adds one EventSystem for touch controls and a scene-local replicated LobbyCoins wallet, and omits the unused countdown object. Copy/update it through `Tools > Kucharze > HUD > Copy HUD To Lobby`; this leaves Kuba unchanged. Add `-kucharze-hud-lobby` to both development probe processes to test the lobby directly.

- PC: coins at the top right, connected players listed vertically below them.
- Android base HUD in Lobby/Kuba: the same coins and roster, plus Menu at the top left, a floating joystick in the lower left touch area, and Dash at the bottom right. Pickup/work stay hidden in this template; the independent restaurant examples provide their own functional action controls.
- Lobby keeps Dash as its only action button, alongside joystick and menu navigation. Restaurant examples have separate pickup and held-work icons without captions underneath, plus Dash recovery feedback. Pickup enables only for a valid current transfer/assembly/source operation; see [Controls](../Restaurant/Controls.md). The join-code label uses white text and a dark outline on its dedicated LobbyCode material.
- Four roster rows support the complete session, including the local player. Empty rows disappear. Ordering follows the replicated palette index, then owner ID. Names come from LobbyPlayerNickname; colors come from PlayerNetworkAppearance and LobbyPlayerColors. Plain-text names fit within the panel and support Polish characters.
- PlatformUI defaults to Automatic and uses UnityEngine.Device.Application for Device Simulator support. Its editor preview remains available. HudSafeArea accounts for screen cutouts and system navigation space. Keep Android in landscape as configured by the project.

HudPlayerRoster only reads replicated player data and updates UI. The player tint material keeps the original panel silhouette/shading while replacing its baked hue with the player's actual palette. It does not edit the original sprite files.

FloatingJoystick sends `<Gamepad>/leftStick`; OnScreenButton sends `<Gamepad>/buttonEast`, matching PlayerControls Dash. The owning PlayerInputActions handles these through its existing Input System map. Remote players never consume this local virtual gamepad. Joystick and Dash can be held with separate fingers.

The currency label is right-aligned tightly beside the coin, accounting for the text and sprite padding, with geometry-centered vertical alignment. Its right anchor offset is -120 canvas units. The joystick's handle center may reach the base rim so roughly half the handle protrudes at full deflection. Travel is capped at the base radius in base-local units. The touch origin reserves space for that protrusion at screen edges. Both scenes save a 120-unit travel maximum for the current 240-unit base and 100-unit handle.

Before the server receives a valid nickname, LobbyPlayerNickname exposes `Loading...` rather than a numbered player name. The same placeholder is used in the HUD, room signs and overhead labels; the actual validated nickname replaces it through normal replication.

HudGameMenu opens from the Android Menu button or Escape on PC. Resume restores local input. Leave Game uses the existing connection shutdown and entry-scene return. The popup explains that the online game continues and that the host leaving ends the session. New local controls are blocked and touch controls are hidden while the popup is open. An already accepted Dash completes normally, including its cooldown; opening the menu does not reset its input version. New presses during the menu are discarded. Full input disable, focus loss and application suspension retain their existing hard-reset behavior. Time.timeScale is never changed.

The timer is outside the requested HUD. Only its graphics are hidden through CanvasGroup; its GameObject, countdown logic and network adapter remain active. CoinDisplay continues to read the existing shared CoinWallet.

Editor setup: `Tools > Kucharze > HUD > Configure Kuba HUD`. This updates the saved scene without rebuilding level geometry. Save Kuba first if it is open and modified. The setup checks bindings and generates temporary desktop, wide-phone and tablet previews; these previews contain sample names for inspection only. Runtime roster rows always use connected players.

Development-only integration probe: use a lobby/game development build with `-kucharze-hud-probe host REPORT_DIRECTORY` and a second process with `-kucharze-hud-probe client REPORT_DIRECTORY`. The probe uses local UDP port 17841, enters the real game through the lobby readiness gate and checks the roster, coins, hidden timer graphics, mobile touch input and local menu. It is inactive without those explicit arguments. Actual executed checks are recorded in Movement/Validation.md.


## Supplied pause artwork

The GameMenu overlay in Lobby and Kuba uses the supplied cream patterned panel, MENU heading and online-not-paused notice. Options / Recipes / End Session now match Main Menu buttons: purple fill, thick dark rounded border, outlined cream Jua captions, and the same scale/press feedback. Recipes opens the local six-dish cookbook. The previous unavailable state is superseded by the approved recipe tutorial increment. Clicking or tapping outside the cream menu container, or pressing Escape, resumes local controls. The old X button is removed. A bottom hint reads `Click or tap outside to close`. The dimmer receives outside clicks; the cream panel absorbs clicks in its empty space, and the hint does not block pointer events. Options opens a copy of the existing menu settings with the same persistent audio/video services and platform rules. Back returns to the pause menu. End Session uses the existing connection shutdown.

Artwork lives under Project/Gameplay/UI/PauseMenu/Artwork (pause-menu-panel.png, pause-menu-title.png, online-game-not-paused.png) and Buttons (options-button.png, recipes-button.png, end-session-button.png). AssetDatabase.MoveAsset preserves GUIDs; import settings are Single Sprite, transparent alpha, no mipmaps, bilinear/clamp and uncompressed UI textures. TAKEIT is removed only after all six destinations are verified and the source folder is empty.

HudMenuCaptureFeature is installed on the PC and Mobile renderers. While GameMenu is active, it copies the completed scene after postprocessing and applies separate horizontal and vertical Gaussian filters at half resolution before overlay UI. The filter samples adjacent texels with sigma 5 (about ten full-resolution pixels), instead of using widely spaced UI samples. HudMenuBackdrop owns/resizes that texture and assigns it to RawImage and a per-open material instance, so the texture dimensions used by the blur stay explicit. The render graph exports the copy to establish the overlay UI read dependency. The UI shader samples _MainTex using normal quad UVs, without global camera textures or manual Y-flip flags; a separate 65% black dimmer sits below the sharp artwork. Closing the menu unregisters and releases the capture. No camera properties or Time.timeScale are changed. PauseMenuArtworkSetup rebuilds only the overlay, configures the same recipe guide and updates Jakub's credits; GameHudSetup retains the new hierarchy when configuring the surrounding HUD.


The backdrop UI shader declares and samples the UI-required _MainTex property and has exactly one pass. Fullscreen Gaussian passes live in the separate Hidden/Kucharze/Menu Gaussian Blur shader and MenuGaussianBlur material, used only by the renderer feature. Do not put renderer filter passes in a Canvas material: Game View can draw those additional passes with unbound blit inputs and overwrite the correct backdrop with gray. The renderer copy keeps the camera aspect ratio and is independent of Screen Space Overlay coordinates, opaque-texture downsampling and camera render-target flip state. HudMenuCaptureSetup installs only this menu capture feature while preserving each renderer's existing features.


DashButtonCooldown prezentuje pełne wyszarzenie przez aktywny dash i jego cooldown, bez licznika. Pełne przykrycie zaczyna się już przy IsDashing, również zanim CooldownRemaining zacznie odliczać, i znika od razu po odzyskaniu gotowości.


## Pause recipes and opaque buttons

Lobby and Kuba preserve the original source PNGs, but the displayed Options / Recipes / End Session buttons now use opaque rounded geometry and outlined Jua text to match Main Menu. The original sprites contained partial alpha (209/255 inside the fill); the current style remains opaque.

Open the local menu with Escape, the Android Menu button or gamepad Start. Choose **Recipes**, select one of six dishes on the left, and use **Next / Previous** to read the individual steps. Recipes: Nothing Burger, Heisenburger, Regular Dude, Shitty Special, It's Toilet Time and Sultan Princess. The guide shows ingredients, a numbered preparation card and separate preparation/cooking time. It contains no control legend or button instructions. It uses the implemented sequence: spread tomato before cheese, chocolate after pizza baking, automatic meat-spit pickup, sauce then wrapping then the matching warmer/cauldron, and plating for service. Dishwashing is outside the recipe instructions. Preparation and heating/burning times are read from the existing recipe definitions, not copied into UI timing constants.

**Back**, B/Circle or Escape returns from Recipes/Options to the pause menu; outside click/tap or Start closes it and restores local controls. Native dropdown cancel is handled before closing Options. The recipe card absorbs blank-space clicks. Controller focus moves off a page button when it becomes disabled at either end. The world clock and online simulation continue while reading. No recipe actions, item changes, scores or network requests are performed by the guide.

RestaurantRecipeTutorial stores functional tutorial data under `Project/Gameplay/Restaurant/Tutorials/` (six shared assets). HudRecipeBook only presents selection/pages; HudGameMenu owns local menu flow and existing input blocking. The guide has no dependency on Netcode. Its data text remains editable in the Inspector; duration fields reference the actual RestaurantPreparationDefinition / RestaurantCookingDefinition assets. Existing tutorials are preserved on setup reruns.

After saving scenes and leaving Play Mode, use **Tools > Kucharze > HUD > Configure Pause Recipes** to update only the pause buttons and recipe panel in Lobby/Kuba. It preserves the world, existing settings panel, source artwork, scene GUIDs and build order. The full pause artwork generator invokes the same configuration. `PauseMenuRecipesValidation.PlayBatch` with `-kucharze-pause-recipes` runs the explicit saved-scene and Play Mode probe; actual executed checks and device limitations are recorded in Movement/Validation.md.

### Recipe presentation and dish icons

Recipes uses a dark sidebar with persistent teal selection, reserved icon tiles beside each dish name, and a separate light detail sheet. Back has a cream fill and dark label so it remains visible against the sidebar. Unavailable page buttons use a muted light fill and readable gray label; available page buttons retain the dark style. Borderless cards use their own fill color for edge smoothing, without a dark border fringe. Ingredients, the current numbered preparation step and timing have distinct areas; Previous/Next remain at the bottom. The guide contains food preparation and serving only, without keyboard/gamepad/touch instructions or dishwashing pages. Timings still come from the cooking definitions.

To add artwork: in **Assets > Project > Gameplay > Restaurant > Tutorials**, select the relevant recipe asset and drag a **Sprite** into its **Icon** field in the Inspector. One optional sprite supplies both the list entry and the larger tile beside the selected recipe name. Images preserve their aspect ratio; an unassigned icon leaves a reserved tile without a broken-image symbol. Reopening Recipes refreshes all list icons. Setup reruns preserve assigned icons and recipe GUIDs. HudRecipeBook separates instruction text from timing presentation and retains the original GetStep API on RestaurantRecipeTutorial for existing consumers.



**Tools > Kucharze > HUD > Match Pause Buttons To Main Menu** updates only the three pause action buttons in Lobby/Kuba, preserving their references/actions and the recipe/settings panels. Their shared text material is `Project/Shared/UI/Materials/PauseButtonCaption.mat`; the supplied Jua font/material and Main Menu artwork remain unchanged. The full pause/recipe generators use the same style.



Recipe Back / Previous / Next reuse MenuSelectableScale and MenuSoundFeedback: desktop hover and controller selection scale to 1.045, press scales to 0.975, and the response time is 0.035 s, matching Main Menu. Disabled page buttons do not animate or play hover feedback; mobile does not keep mouse hover. The targeted Tools > Kucharze > HUD > Enable Recipe Navigation Hover command preserves the current recipe layout and adds missing feedback components only. Full recipe generation includes the same setup.


## Responsive pause Options and Recipes

Options and Recipes live under GameMenu > MenuSafeArea, which reuses HudSafeArea and UnityEngine.Device.Screen so both cards respect Android/Device Simulator cutouts. The dimmer and blur remain under the fullscreen GameMenu; the regular HUD keeps its own safe-area container. MenuSafeArea is independent of the existing entrance animation on PauseOptions.

HudPanelFit on OptionsCard and RecipeCard uniformly fits the authored card inside its parent with **Padding = 24** canvas units per edge and **Maximum Scale = 1**. It reads the current parent rect in LateUpdate, so window resizing, aspect changes and safe-area changes are applied after HUD updates without altering the global CanvasScaler, fonts or control proportions. Smaller viewports shrink the whole card; larger viewports restore its authored size. Disabling the optional fitter stops automatic resizing and leaves the latest layout intact. OptionsCard is centered at (0, 0), replacing the Main Menu-only (0, -85) offset; the Main Menu scene itself is unchanged.

After saving scenes and leaving Play Mode, **Tools > Kucharze > HUD > Fit Pause Panels To Screen** updates just this layout in Lobby/Kuba. Full recipe/pause generation invokes the same configuration. Existing serialized button/settings/recipe references remain valid; only the panel roots gain a safe-area parent. Cookbook regeneration replaces the referenced recipe root inside that parent instead of creating duplicates.

Validation exercises narrow, 4:3 and wide parent rectangles, expansion back to desktop size, symmetric padding/uniform scaling, and runtime resize/disable behavior. Rendered previews use explicit viewport sizes and simulated asymmetric safe-area margins, independent of the physical editor window. They are layout checks, not proof of running the actual Device Simulator or an Android device.

## Controller pause navigation

Start/Menu (PlayStation Options) opens or closes the local pause menu and immediately enters navigation mode. D-pad/left stick selects, A/Cross activates and B/Circle backs out one level; in Options an open dropdown closes before its parent screen. Left/Right adjusts sliders. Focus retries after the Options entrance makes controls interactable and recovers when the selected control disappears or becomes unavailable. Returning from Recipes restores its pause-menu entry. Pointer interaction still switches presentation back to pointer mode; no controller instruction legend was added to the recipe text.

All actual pause controls reuse Main Menu's MenuControlFocus turquoise outline, matched to rounded button shapes. Dropdown template rows are excluded and keep native list highlighting/scrolling. MenuDpadTiming on the existing scene EventSystem uses the same 0.22/0.09 held-D-pad timing as Main Menu and preserves analog timing. Options navigates successive vertical rows, skipping hidden/disabled controls; horizontal navigation stays within the Fullscreen/VSync row, while slider arrows retain value adjustment.

HudRecipeNavigation owns explicit recipe-list/page links: Up/Down browses the list and Back, Right enters available page controls, and Up from the page controls returns to the selected dish. LB/RB (L1/R1) changes steps directly while the book is open. The dedicated navigator temporarily takes direction management from MenuNavigationScope, leaving its FirstAvailable lookup usable for menu focus; disabling it restores ordinary spatial navigation. Recipe selection, page bounds and disabled-button styling remain owned by HudRecipeBook.

After saving scenes and leaving Play Mode, **Tools > Kucharze > HUD > Configure Pause Controller Navigation** updates Lobby/Kuba without replacing the recipe/settings panels or source artwork. Full recipe generation invokes the same configuration. HudGameMenu retains local input blocking/restoration and does not change world time or network authority.


Pause navigation uses the dedicated `Project/Gameplay/UI/PauseMenu/PauseNavigation.asset` Value action for UI/Navigate. Its bindings are copied from the original UI navigation layout; pointer, Submit and Cancel retain their existing references. Value conflict resolution keeps the active D-pad direction when another binding reports a centered stick, preventing lost presses and broken held-repeat caused by PassThrough zero reports. Main Menu retains its existing action configuration, and movement inputs are unchanged. PauseMenuControllerSetup installs/preserves the navigation asset and its reference.

