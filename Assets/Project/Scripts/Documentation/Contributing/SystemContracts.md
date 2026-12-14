# System contracts and scope

Read the relevant system contract before changing that feature. These requirements remain mandatory; documented future work is not implementation approval. Script-relative paths below use Assets/Project/Scripts as their root.

## Project and feature contracts

- Engine: Unity 6.6; C#; 3D game with a top-down camera above the XZ playfield.
- The current mobile target is Android. Do not assume iOS is configured or tested. On mobile devices the whole game must stay in landscape orientation. Allow Landscape Left and Landscape Right only; never enable Portrait or Portrait Upside Down. Mobile UI must also be recognized in Unity Device Simulator, so desktop-only options such as Fullscreen and VSync remain hidden there.
- Movement uses `CharacterController`, not Rigidbody-based locomotion.
- Input uses the Unity Input System.
- Restaurant level-building foundations are authorized under `Project/Scripts/LevelBuilding/`, with their editor tools in `Editor/` and camera code separately under `Project/Scripts/Camera/`. Use ScriptableObject prefab definitions, saved editor-generated tile scenery and unique shared wall edges. The Cinemachine restaurant camera may gently follow all players while preserving full-room framing. Keep these systems independent of player movement and Netcode. The retired standalone dish examples and test scenes have been removed; keep production dish equipment and setups independent. Three playable Burger/Pizza/Kebab scenes with nine 3/4/5-minute variant profiles are authorized and must be assigned to the nine lobby slots and build scenes after dish development, following the workflow below.
- The playable restaurant loop is authorized under `Project/Scripts/Restaurant/`: recipe definitions, item preparation/assembly/burning, carrying, stations, customers/orders, plates/washing, shared rewards and timed results. Keep cooking separate from locomotion, presentation separate from rules, and Netcode adapters under `Restaurant/Networking/` guarded by `KUCHARZE_ONLINE`. The server validates nearby player actions and owns all food, orders and scores. Customer counts mean the total over a shift, not simultaneous customers. See `Documentation/Restaurant/README.md` for the supplied recipes, counts and timings.
- Implement restaurant gameplay one explicitly approved increment at a time. Documented future recipes, level variants and the broader restaurant scope do not authorize implementing every planned feature in the same task.
- Finish the Burger, Pizza and Kebab dish mechanics before connecting the restaurant loop to lobby level selection, completing 3/4/5-minute variants, adding restaurant scoring/rewards and running final full-match Relay/Android validation. Continue targeted local and network verification during each approved recipe increment; this order does not authorize implementing all remaining dishes at once.
- The architecture must remain modular, reusable, independently configurable, and safe for multiple Player instances.
- The game is multiplayer-only for 2–4 players, including the host; do not offer a single-player game mode. A host may wait alone in the lobby, but gameplay requires at least two players. Keep standalone core components usable for development and testing when network adapters are absent.
- The interactive online lobby is authorized under `Networking/Lobby/`, with its scene generator under `Networking/Editor/`. Keep readiness, scene flow and room assignment separate from player movement. Timed restaurant shifts end after 3/4/5 minutes and show shared results. Any connected player may return everyone to the lobby from results; retry after failure requires all current players and at least two peers. Leave Party disconnects only that peer, while host departure ends the session without migration. A restaurant coordinator reacts to the timer; CountdownTimer itself remains a clock/display and does not change scenes.
- The main menu is authorized under `UI/MainMenu/`, with its Relay adapter under `Networking/`. Its scene belongs in `Assets/Project/Scenes/Debug/Kuba/`, uses the supplied `Assets/Project/UI/MainMenu/` artwork and English labels, and follows `Template.png`. Include Host/Join by code, four editable team credits, Quit, and saved Music/Sounds volumes with an optional Inspector-assigned menu music clip. Keep menu navigation, audio settings and networking separate from player movement.
- Lobby and gameplay HUD belong under `UI/HUD/` and reuse the authored Kuba artwork. Keep the production HUD in Lobby and the three restaurant levels; preserve the lobby's original join-code panel. PC shows the local coin balance with the connected-player roster below; Android also shows Menu, joystick and Dash. Roster names and colors come from the replicated player identity and appearance, including the local player; hide empty rows. Respect mobile safe areas and Device Simulator. Opening the local game menu must never pause the online simulation. Finished-round result screens freeze world time on all peers and server movement until a result action begins loading or disconnects; their UI/networking continue on unscaled time, and prior time scale/movement ownership must be restored safely.
- Online multiplayer uses a host-created game joined by code through Unity Relay. The server owns authoritative movement, coin awards and shared timers. Each player saves their coin balance locally. Each client may predict only its own player's movement through the same PlayerMotor pipeline, then reconcile and replay pending inputs against server checkpoints. Clients send controls, never authoritative positions; remote replicas do not simulate locomotion. Keep the movement core independent of Netcode and networking adapters under `KUCHARZE_ONLINE`. Scene, prefab and Unity Services setup is documented in `Documentation/Networking/README.md`.
- The runtime assembly is `PlayerMovementSystem3D`; editor and test assemblies use the same prefix. The existing C# namespace remains `ModularMovement` unless the user explicitly requests a namespace change.
- **Current project phase: Phase 1 implementation.** The user has authorized the complete movement foundation, `PlayerWalk`, `PlayerRun`, `PlayerDash`, `PlayerRotation`, the optional `PlayerMovementDebug` diagnostic view, the optional `PlayerAudio` sound component, and the optional `PlayerVFX` one-shot particle component. Keep this implementation together under `Player/` at the Scripts root, with `Movement/`, `Audio/`, `Animation/`, `VFX/`, `Diagnostics/` and `Editor/` inside it. This grouping does not authorize new features. Additional abilities still require an explicit request. Follow all rules below for implementation and maintenance.

## Component specifications

Before implementing or changing a feature, consult its design files under `Documentation/`:

- `Documentation/Movement/README.md` — architecture, component map, overall scope, and acceptance criteria.
- `Documentation/Movement/PlayerContext.md` — local references for one Player.
- `Documentation/Movement/PlayerBus.md` — per-Player events.
- `Documentation/Movement/PlayerStates.md` — readable runtime movement state.
- `Documentation/Movement/PlayerInputActions.md` — player-specific input adapter.
- `Documentation/Movement/PlayerMovementResolver.md` — resolution of competing horizontal movement intents.
- `Documentation/Movement/PlayerHorizontalMovement.md` — shared horizontal acceleration, deceleration, and settings migration.
- `Documentation/Movement/PlayerMotor.md` — execution of `CharacterController` movement.
- `Documentation/Movement/PlayerGravity.md` — vertical velocity and gravity.
- `Documentation/Movement/PlayerRotation.md` — visual facing toward the requested movement direction and model setup.
- `Documentation/Movement/PlayerDash.md` — short directional burst, cooldown, and tests.
- `Documentation/Movement/PlayerRun.md` — running module, Hold/Toggle configuration, and tests.
- `Documentation/Movement/PlayerWalk.md` — walking module, configuration, and tests.
- `Documentation/Diagnostics/PlayerMovementDebug.md` — optional diagnostic view, appearance, and tests.
- `Documentation/Audio/PlayerAudio.md` — footsteps for walking/running and the dash sound.
- `Documentation/Animation/PlayerAnimation.md` — the existing model animation adapter and controller setup.
- `Documentation/VFX/PlayerVFX.md` — one-shot particle effects using the same footstep and accepted-dash signals as Audio.
- `Documentation/Networking/README.md` — online authority, replication contracts, package requirements and step-by-step Unity/Relay setup.
- `Documentation/LevelBuilding/README.md` — restaurant tiles, shared walls, editor authoring, camera framing and example scene setup.
- `Documentation/Restaurant/README.md` — playable shifts, recipes, cooking, serving, controls and server authority.

These `.md` files define the contracts; code is maintained in its system folder under `Player/`, with editor-only code under `Player/Editor/`. Existing assembly names and the ModularMovement namespace stay unchanged; runtime asmref assets connect Audio, Animation, VFX and Diagnostics to PlayerMovementSystem3D. Never claim a system is implemented or tested solely because its documentation exists. Distinguish implemented behavior, verified results, and future scope.
If the documentation and the user's latest request conflict, follow the explicit request and explain the deviation. Do not silently change the architectural contract.
