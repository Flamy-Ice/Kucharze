# Movement architecture and modularity

Required for movement, player presentation signals and player prediction changes. Read the matching component specification as well.

## Single responsibility contracts

**Every script, class, and component must have one clear reason to change.**

- A movement ability owns only its ability-specific rules and settings.
- `PlayerWalk` calculates walking intent; it must not directly move the Player, rotate the model, control animations, operate the camera, or know about Dash.
- `PlayerMotor` is the **only** component that invokes `CharacterController.Move` for locomotion. It combines resolved horizontal velocity, bounded fading contact impulses and gravity into one move per movement step. Dash may queue one bounded impulse per target per burst; ordinary locomotion may refresh a separate contact-speed setting without stacking force every frame. The receiving motor applies both through normal collisions. Online impacts originate only on the server, and checkpoint replay must not create duplicate pushes.
- `PlayerMovementResolver` selects among registered horizontal movement providers. It must not contain special-case code for every ability.
- `PlayerRotation` turns only a local visual child toward the winning provider's requested horizontal target stored in PlayerStates, including diagonal requests while blocked or sliding. Collisions affect displacement, not the chosen facing or locomotion animation tempo. Releasing movement keeps the last chosen facing; default turning is fast and gradual (Rotation Speed = 1080 degrees/s), with zero still available for an explicit instant-turn setting. It must not move or rotate the Player root, read input devices, or require Walk/Run/Dash. It requires PlayerStates and reads the completed movement state in LateUpdate. Actual movement and movement events remain based on the collision-resolved motor result. Footstep audio uses the animation markers and the grounded Walk/Run request, including requests blocked by walls.
- `PlayerGravity` calculates vertical velocity; it never directly moves the Player.
- `PlayerInputActions` reads, clamps and applies one shared Input Deadzone to directional input; it does not decide movement speed.
- `PlayerHorizontalMovement` applies shared Acceleration and Deceleration once to the winning target when its intent requests smoothing, starting from the last actual horizontal velocity. Walk and Run provide target velocities and do not duplicate these settings or smoothing.
- `PlayerStates` exposes movement state; it does not decide movement behavior.
- `PlayerBus` distributes events; it is not a state store, movement executor, or global event bus.
- `PlayerContext` supplies local component references; it does not implement gameplay decisions.
- `PlayerVFX` reacts to local footstep and accepted-dash signals; it owns visual effects only and must work without PlayerAudio. It never changes input, movement, animation or audio.

Do not create god classes, general-purpose `PlayerManager` classes, circular dependencies, or convenience methods that move another component's responsibility into the wrong script.

## Modular setup

The intended workflow is: **add a movement component to a Player, and it works with safe defaults**.

- Make each optional ability a separate `MonoBehaviour` with its own Inspector settings.
- Resolve or provision required base components automatically where practical; never require manual reference wiring as the normal setup flow.
- Reuse existing components instead of making duplicates.
- Validate missing dependencies and preserve safe failure behavior. Movement scripts must not log to the Console, including errors, warnings, and caught exceptions. Keep debug-only fields, drawing, and tracing out of movement logic; the explicitly requested `PlayerMovementDebug` owns the diagnostic view and only reads local movement data. It must not add movement dependencies or change gameplay. Inspector configuration validation may remain.
- When useful, combine `RequireComponent` with appropriate validation/editor setup; do not assume `RequireComponent` repairs all existing scenes and prefabs.
- Modules should register/unregister with the appropriate shared service when enabled/disabled.
- Adding, removing, or disabling an optional movement module must not break unrelated modules.
- New abilities that provide horizontal velocity should implement the common movement-provider contract, **not require edits to `PlayerWalk`, `PlayerMotor`, or a central list of named abilities**.
- Movement-provider priorities are fixed in each module's code, not exposed as Inspector settings. Choose and document values according to the module's intended precedence; basic walking uses `Priority = 0`. Dash uses Priority = 100 and outranks Walk (0) and Run (10) while it offers an intent. Burst providers can use the generic UseSharedSmoothing=false hint; do not identify abilities by name in the resolver. Keep the resolver generic and do not add named-ability special cases. Implement new abilities only when explicitly requested.

## Coordinated simulation

- Move on the world XZ plane; Y is vertical. The camera is top-down, positioned above the playfield and looking down at it.
- Default movement is world-relative, not camera-relative. Set up the scene camera so screen-up corresponds to world +Z and screen-right to world +X. Do not add camera-follow, camera-rotation, or camera-input scripts unless explicitly requested.
- Use one coordinated movement step. Do not rely on incidental `Update` execution order among unrelated components.
- For each step: read the player-specific input, collect provider intents, resolve one horizontal target, apply shared horizontal smoothing when requested by the selected intent, calculate gravity, perform **one** `CharacterController.Move`, update actual state, then emit change events.
- No other movement module may call `CharacterController.Move`, `transform.Translate`, or directly change `transform.position` to perform normal locomotion.
- Remote online replicas do not run local locomotion. The owning client may predict through PlayerMotor, restore authoritative motor/ability checkpoints and replay unacknowledged inputs; replay suppresses duplicate effects. Netcode's server-authoritative NetworkTransform applies positions to remote replicas, while the owner's checkpoint path replaces delayed position interpolation. Server scene placement invalidates earlier input history. PlayerRotation calculates owner/server facing; other replicas receive smoothed server facing. A scene-level NetworkManager is not a global Player state store.
- `CharacterController.Move` receives a displacement, not velocity. Convert using the step's `deltaTime` only in `PlayerMotor`.
- Normalize directional input once and prevent faster diagonal walking.
- Expose actual movement after collisions, rather than treating requested input as actual movement.
- Publish movement-start, movement-stop, grounded, and provider-change events only on meaningful transitions, not every frame.
- No global Player singleton. Each Player has its own context, input state, events, and runtime state.
- Input, state, and events are owned by each Player instance; never store them in a global Player singleton.

## Verification

For movement changes, verify automatic PlayerWalk dependency setup, keyboard/gamepad input, deadzone, diagonal speed, shared acceleration/braking, Walk/Run transitions, collisions and grounding against the matching specs. Verify independent state on two Players and that disabling an optional module leaves the foundation usable.
