# FishNet production integration

## Installed networking stack

Afterlight vendors FishNet **4.7.2R** once, under `Assets/FishNet`. Runtime and code-generation code live in `Assets/FishNet/Runtime` and `Assets/FishNet/CodeGenerating`. The vendored transports are Tugboat, Synapse, and Multipass. FishNet is intentionally not declared as a UPM dependency.

The installed runtime contains `FishNet.Object.NetworkBehaviour`, `FishNet.Object.NetworkObject`, and `FishNet.Managing.NetworkManager`. Prediction support is present on `NetworkBehaviour`/`NetworkObject` and through `PredictionManager`; observer and interest management are present through `NetworkObserver`, `ObserverManager`, observer conditions, and observer RPCs. This integration does not enable movement prediction or a custom observer condition yet: both require measured gameplay requirements rather than speculative defaults.

## Scene and prefab composition

A production gameplay scene has exactly one persistent FishNet `NetworkManager`, one transport selected on its `TransportManager`, and one `AfterlightNetworkSession`. Wire the session's `networkManager` field to that same manager. Do not add another manager or another FishNet installation.

The registered spawnable player prefab has, on its root:

- FishNet `NetworkObject`;
- `AfterlightNetworkPlayer`;
- `PlayerContext` with a complete object graph;
- a dedicated `Inventory` marked `isPlayerInventory`;
- owner presentation references for `PlayerInput`, camera, and audio listener.

Register that exact prefab in FishNet's spawnable prefab collection and assign it to `AfterlightNetworkSession.playerPrefab`. Remove the legacy scene-authored standalone player after the prefab has been validated. Network players are instantiated and spawned only after FishNet authenticates a connection; the server supplies ownership. `PlayerContext` enables input, camera, audio, controller, and interaction only for the local owner. Dedicated server builds force `DedicatedServer` mode and never start a FishNet client.

## Process modes

- Client: default, or `--address <host> --port <port>`.
- Local host: `--host` (server starts before the local client).
- Dedicated server: `--server`; Unity dedicated-server builds force this mode.

Optional server arguments remain `--server-name`, `--save-path`, and `--max-players`. Capacity is parsed but admission enforcement awaits the authentication/admission milestone.

`PersistentEntityId` remains the stable persistence identity and must never be populated from FishNet `ObjectId`, prefab IDs, or connection IDs.
