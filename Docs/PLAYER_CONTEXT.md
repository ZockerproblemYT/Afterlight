# Player Context foundation

Status: **partially implemented**, 13 August 2026.

## Implemented boundary

`Afterlight.Player.PlayerContext` is the explicit object graph for one player entity. It contains the
player's controller, stats, inventory, equipment and interactor, plus owner-only `PlayerInput`, camera and
audio-listener references. It deliberately contains no HUD or other scene UI. Components on the entity may
be resolved locally; the inventory is an explicit serialized reference and is never discovered globally by
the controller.

The networking adapter must call `ConfigureRuntimeRole(isLocalOwner, hasServerAuthority)` after spawning:

- local ownership enables input, controller, interaction, camera and audio listener;
- remote players keep all of those disabled;
- server authority, independently of ownership, permits survival-stat ticking;
- ownership is not gameplay authority.

The existing scene player has `startAsLocalStandalonePlayer` enabled solely to preserve the current
non-networked scene while package installation is blocked. A future network player prefab must leave it off.

## Confirmed migration limitations

The repository's `Assets/Project/Charackter/Charackter.prefab` is a visual FBX-based prefab variant, not the
complete scene player. The actual player and its gameplay components are authored directly in
`Assets/Scenes/SampleScene.unity`; the inventory is a separate scene object. It cannot safely become a FishNet
spawn prefab before FishNet is installed and Unity can serialize/validate the required `NetworkObject` and
player-spawner components.

Global player/inventory lookups still exist in legacy UI, crafting, harvesting and loot code. They are
recorded technical debt rather than silently replaced in this networking-only slice, because those features
must not be half-networked. Priority 3 must inject the local `PlayerContext` into owner presentation and
interaction code before the scene player is removed.

## FishNet installation blocker

Online verification was attempted again on 13 August 2026. The web research endpoint returned HTTP 401;
GitHub API and Git tag access returned HTTP 403. FishNet is not currently present in `manifest.json` or the
package lock. Therefore no release number was invented, no unverified Git reference was added, and no
FishNet bootstrap/spawner was created. In particular, the suggested `4.7.2R` remains unverified in this
environment.

Once official release and Unity 6 compatibility data are reachable, pin the verified immutable release,
allow Unity Package Manager to resolve its lock entry, compile in Unity, and only then add the FishNet
composition root and server-owned spawn flow.
