# PlayerMotor — one collision-respecting movement step

PlayerMotor is the only locomotion component calling CharacterController.Move. It combines the resolver's planar velocity, bounded fading contact impulses and gravity into one displacement per step, then publishes actual collision-resolved state/events. Checkpoint restoration is a correction, not another normal locomotion step.

**Contact Push Speed** defaults to 2 m/s (range 0–4). During normal smoothed locomotion, PlayerBodyContacts checks front-facing contacts with another player's CharacterController. Input without attempted movement, idle players, ground/wall colliders and prediction replay do not create pushes. Each target is considered once per movement step. The receiving motor refreshes a 0.12-second fading impulse rather than adding another burst every frame. Stronger existing dash impulses are preserved. Release or separation stops refreshing; the short remaining impulse fades out. Set speed to 0 to disable ordinary contact pushing independently of Dash.

Normal walking contacts can also notify a physics body that implements `IPlayerContactBody`. The guest body caps that contact at 0.27 m/s and maintains its own return movement. The server and standalone motor supply contact once per collider per step. A walking guest can request a stronger sustained contact through the same bounded impulse API. The cook still moves through one collision-resolved motor step, including when a guest pushes against the requested walking direction.

Unsmoothed burst intents use their own contact rules; the generic resolver passes only the smoothing hint, without identifying abilities. Dash still owns its stronger once-per-burst impulse. Both use the same collision-respecting receiving motor. Combined impulses are bounded to 10 m/s and 0.5 s, never rotate the root, never add vertical launch and never disable controls.

Only authoritative standalone/server motors originate or accept new pushes. Predicted owners can integrate server-restored impulse state, but cannot create impacts. Remote replicas do not run the motor. Checkpoints contain velocity, remaining duration and the previously applied additive velocity so reconciliation can replay without inventing or duplicating contact.

Select a player, open **Player Motor** and adjust **Contact Push Speed**. This setting affects ordinary movement only. Configure burst impact separately in **Player Dash → Player Push Speed / Player Push Duration**. Both players need the standard CharacterController/PlayerMotor foundation, supplied by PlayerWalk's existing dependency setup. No Rigidbody is needed.

Real contact, wall, authority and replay checks run through RestaurantDashContactChecks in explicit Play Mode validation; actual results are recorded in [Validation.md](Validation.md).
