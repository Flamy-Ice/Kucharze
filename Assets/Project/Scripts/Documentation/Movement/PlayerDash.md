# PlayerDash — dash and player contact

PlayerDash provides a timed horizontal intent with fixed priority 100, above Run (10) and Walk (0). It owns burst direction, duration, cooldown and accepted-input state. The generic resolver selects its intent without identifying the ability by name. PlayerMotor remains the only locomotion executor.

PlayerDashContacts records CharacterController contacts and queues one impulse per receiving player per authoritative burst. Ground contacts, replicas and prediction replay cannot originate dash pushes. Ordinary locomotion has separate sustained contact pushing owned by PlayerMotor. A later dash can push the same target again. Disabling Dash leaves ordinary locomotion intact.

An accepted push sends a presentation event through the receiving player's PlayerBus. The host plays it locally and PlayerNetworkState relays it to clients, including the receiving owner. **Player Audio > Dash Impact Clip** is optional and uses the existing dash volume and SFX output. The dash start clip still uses the separate accepted-dash signal.

Default **Player Push Speed** is 8 m/s and **Player Push Duration** is 0.4 s. Velocity fades linearly, giving about 1.6 m of unblocked displacement from one stationary hit. Speed 0 disables pushing. Combined impulses are capped at 10 m/s and 0.5 s. This adds no stun or loss of input. The receiving motor combines the impulse, locomotion and gravity into its one collision-respecting move. Walls still block movement and may reduce the distance.

Shared smoothing removes the previous additive impulse from its velocity baseline so a push cannot become ongoing walking acceleration. Integration uses average fading velocity over the step, including a partial final step.

Online, PlayerNetworkInput grants contact authority only to the server. An owner may integrate a server-restored impulse during reconciliation but cannot originate pushes. Motor checkpoints include impulse velocity, remaining time, duration and previous applied impulse; dash checkpoints include burst identity. Replay suppresses contact creation. All participants require the updated checkpoint wire format.

A new owner dash press is sent as soon as the prediction step sees it. When a dash pushes a remote owner, the server sends that owner a reliable motor checkpoint immediately. The same increasing checkpoint identifier orders both reliable impact and periodic checkpoints so older packets cannot undo a confirmed push.

The owning client's prediction synchronizes physics transforms before moving against the displayed player replicas. Its horizontal visual correction is limited at those players' capsules. If an authoritative checkpoint briefly overlaps an older displayed replica, the visual stays on the side from which it approached. This presentation adjustment leaves the server's contact impulse and motor checkpoint intact.

Select a Player in the Hierarchy, open **Player Dash** in the Inspector and change **Player Push Speed** and **Player Push Duration**. Test in Gameplay on a clear row and again with the receiving player against a wall. Tune turning separately in **Player Rotation → Rotation Speed**.

PlayerImpulseTests covers step rates, duration, walls, replay, authority and optional Walk. RestaurantDashContactChecks exercises real contacts, one hit per burst and later bursts. Actual results are in [Validation.md](Validation.md).
