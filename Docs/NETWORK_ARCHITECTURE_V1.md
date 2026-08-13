# Afterlight Network Architecture V1

Status: **Produktionsentscheidung**, 13. August 2026
Entscheidung: **FishNet**, server-authoritativ, ein Gameplay-Server für Hosted, Community Dedicated und Local Host.

> Die Web-Recherche wurde versucht, war in dieser Arbeitsumgebung aber sowohl über das Recherchewerkzeug
> (HTTP 401) als auch per direktem Zugriff (HTTP 403) blockiert. Deshalb wurde bewusst keine unbestätigte
> Paketversion in `manifest.json` eingetragen. Vor der Installation muss der aktuelle stabile FishNet-Release
> anhand der [offiziellen Dokumentation](https://fish-networking.gitbook.io/docs/) und dessen Unity-6-Support
> verifiziert und als unveränderliche Version/Commit gepinnt werden. Vergleichsquellen sind außerdem die
> offiziellen Dokumentationen von [NGO](https://docs-multiplayer.unity3d.com/netcode/current/about/) und
> [Mirror](https://mirror-networking.gitbook.io/docs/).

Die Verifikation wurde am 13. August 2026 erneut versucht und ist weiterhin blockiert: Recherchewerkzeug
HTTP 401, GitHub API und Git-Tags HTTP 403. FishNet ist deshalb weiterhin **nicht installiert**; insbesondere
ist `4.7.2R` nicht verifiziert und wurde nicht blind in das Manifest geschrieben. Der implementierte Stand
des Player-Kontexts und seine verbleibenden Grenzen sind in [`PLAYER_CONTEXT.md`](PLAYER_CONTEXT.md) erfasst.

## 1. Verifizierter Ist-Stand

Das Projekt verwendet Unity `6000.2.10f1`, Input System `1.14.2` und enthält 51 eigene Runtime-/UI-Skripte.
Vorhanden und erhaltenswert sind insbesondere:

- Items (`Item`, `ItemStack`), Slot-Inventar/Hotbar, Loot-Drops und Container;
- Crafting, Recipes, Research/Blueprints und Furnace;
- Resource Nodes, Tool-Typen, Respawn und Harvest-Feedback;
- Building Definitionen, Placement, Sockets, Strukturen und Chests;
- Rigidbody-Player, Kamera, Stats, Equipment, Interaktion und HUD.

Das ist eine brauchbare Singleplayer-Gameplay-Schicht, aber noch kein autoritatives Domain-Modell:

- `Inventory` besitzt öffentliche Mutable-Listen und öffentliche Mutatoren. `FindPlayerInventory()` wählt
  global „ein“ Inventar. Jede lokale Instanz kann Items erzeugen, verschieben oder entfernen.
- `PlayerStats.Update()` simuliert Hunger, Durst, Schaden und Tod auf jeder Instanz.
- `BuildingPlacer`, `LootableItem`, `CraftingManager`, `ResourceNode` und UI rufen Gameplay-Mutationen direkt auf.
- Im eigenen Code wurden 24 globale Object-Lookups gefunden. Unter anderem greifen Tool, Crafting, Slots,
  UI und Resource Nodes implizit auf „den Player“ zu.
- Elf Dateien verwenden Legacy `Input.*`/`KeyCode`; gleichzeitig existieren `PlayerInput`, Input Actions und
  `Keyboard.current`. Input ist damit nicht einheitlich und nicht sauber auf den lokalen Owner begrenzt.
- Harvesting läuft sowohl über `PlayerController.TryHarvestNearbyResource()` (SphereCast), `ToolHitbox` als
  auch `ResourceNode.OnTriggerEnter()`. Der Trigger fällt sogar auf globale Equipment-/Inventory-Suchen
  zurück. Das ist ein konkretes Double-Hit-/Wrong-Player-Risiko.
- `PlayerInteractor` raycastet und führt `IInteractable.OnInteract` unmittelbar clientseitig aus. Direkte
  E-Abfragen in Interactables/UI bilden weitere Pfade.
- Es gibt keine Trennung zwischen Session-Netzwerk-ID und persistenter Entity-ID, keine Connection-
  Authentisierung, Observers/Interest Management, Save-Transaktionen oder Disconnect-Recovery.

## 2. Bewertungsmatrix

Legende: ✅ sehr gut, 🟢 gut, 🟡 akzeptabel/selbst zu ergänzen, 🟠 problematisch, 🔴 ungeeignet. Bewertungen
sind eine Eignungsanalyse für **Afterlight**, keine allgemeinen Qualitätsurteile.

| Kriterium | NGO | FishNet | Mirror | Begründung für Afterlight |
|---|---:|---:|---:|---|
| Dedicated Server | ✅ | ✅ | ✅ | Alle unterstützen server-only Builds |
| Headless Server | ✅ | ✅ | ✅ | Unity Dedicated Server/Batchmode nutzbar |
| Self Hosting | 🟢 | ✅ | ✅ | FishNet/Mirror transportoffen und community-host-freundlich |
| Hosted Server | ✅ | ✅ | ✅ | Hosting ist Deployment, nicht Gameplay-Framework |
| Local / Offline | ✅ | ✅ | ✅ | Hostmodus in einem Prozess möglich |
| Server Authority | ✅ | ✅ | ✅ | Muss im Afterlight-Domaincode durchgesetzt werden |
| Client Prediction | 🟡 | ✅ | 🟠 | FishNet bietet die stärkste integrierte Prediction-Basis |
| Reconciliation | 🟡 | ✅ | 🟠 | Entscheidend für FPS-Bewegung und Mounts |
| Interpolation | 🟢 | ✅ | 🟢 | In allen möglich; FishNet gut mit Prediction verzahnt |
| Lag Compensation | 🟠 | 🟢 | 🟡 | Rewind-Historie/Validierung bleibt eigenes Combat-Thema |
| Hitscan PvP | 🟡 | 🟢 | 🟡 | FishNet ist bessere Basis; keine Lösung liefert fertiges sicheres PvP |
| Projectile Combat | 🟡 | ✅ | 🟡 | Predicted/replicated objects müssen profiliert werden |
| Viele Network Objects | 🟡 | ✅ | 🟢 | FishNet pooling/observer/update-orientiert; Messung bleibt Pflicht |
| Basebuilding | 🟡 | ✅ | 🟢 | Custom Systeme möglich; keine Survival-Ersetzung nötig |
| Viele persistente Structures | 🟡 | ✅ | 🟢 | Dormancy + Chunk-Snapshots wichtiger als rohe Spawnzahl |
| Inventory Networking | 🟢 | ✅ | 🟢 | Owner-scoped snapshots/deltas selbst implementieren |
| Container Networking | 🟡 | ✅ | 🟢 | Observer nur für nahe/öffnende Spieler |
| Loot Networking | 🟡 | ✅ | 🟢 | Server spawn/despawn plus spatial observers |
| Animal AI | 🟢 | ✅ | 🟢 | AI ausschließlich Server; Clients erhalten Präsentationszustand |
| Viele AI Entities | 🟡 | ✅ | 🟢 | Region activation, sleep und Rate-LOD erforderlich |
| Riding / Mounts | 🟡 | ✅ | 🟡 | Prediction/ownership transitions begünstigen FishNet |
| Interest Management | 🟡 | ✅ | ✅ | FishNet Observer Conditions; Mirror gute Interest-Systeme |
| Große offene Welt | 🟡 | ✅ | 🟢 | FishNet gewinnt kombiniert mit Prediction/Observers |
| Scene Streaming | 🟢 | ✅ | 🟢 | Additive Szenen möglich; eigenes Chunk-Orchestrating nötig |
| Persistence Integration | 🟢 | ✅ | 🟢 | Bei sauberer Trennung frameworkneutral |
| Steam Integration | 🟢 | 🟢 | ✅ | Transport/Steamworks-Adapter separat evaluieren |
| Server Browser | 🟡 | 🟡 | 🟡 | Eigenes Directory/Steam Query, nicht Kern-Netcode |
| Community Dedicated | 🟢 | ✅ | ✅ | Konfigurations- und Save-Produkt sind Afterlight-Aufgaben |
| NAT / Direct IP | 🟡 | 🟢 | 🟢 | Direct IP transportabhängig; NAT/relay separates Produktproblem |
| Erweiterbarkeit | 🟢 | ✅ | ✅ | FishNet/Mirror quelloffen; Adaptergrenze beibehalten |
| Debugging | 🟢 | 🟢 | ✅ | Mirror besonders lange etabliert; Telemetrie selbst ergänzen |
| Performance | 🟢 | ✅ | 🟢 | Aussage nur durch Afterlight-Lasttest belegbar |
| Dokumentation | ✅ | 🟢 | ✅ | NGO/Mirror reifer; FishNet APIs vor Pinning prüfen |
| Community / Ecosystem | ✅ | 🟢 | ✅ | NGO vendor-backed; Mirror sehr etabliert |
| Unity-6-Kompatibilität | ✅ | 🟢 | 🟢 | Exakte aktuelle Releases konnten hier nicht online verifiziert werden |
| Langfristiges Risiko | 🟢 | 🟡 | 🟢 | FishNet kleineres Maintainer-/Ökosystem-Risiko; durch Adapter/Pinning senken |
| Integration in aktuellen Code | 🟡 | ✅ | 🟢 | FishNet ergänzt eigene Systeme ohne Survival-Framework-Zwang |

### Klare Entscheidung

**EMPFOHLENE NETWORKING-LÖSUNG FÜR AFTERLIGHT: FishNet.**

FishNet passt am besten zur Kombination aus server-authoritativem FPS-Gameplay, Prediction/Reconciliation,
Observer Conditions, vielen dynamischen Entities und drei Betriebsarten. Mirror wäre die zweite Wahl und ist
bei Reife/Community stark, verlangt für die geplante FPS-/Mount-Prediction aber mehr eigenes Fundament. NGO
hat den niedrigsten Vendor-Risikowert und sehr gute Unity-Integration, seine Standardwerkzeuge sind für diese
konkrete Open-World-FPS-Last jedoch weniger komplett; Unity Services lösen Community-Server, Persistence und
Relevanz nicht automatisch.

FishNet-Risiken: kleineres Kernteam, API-/Release-Risiko, Transport- und Steam-Kompatibilität sowie mögliche
Kosten/Lizenzbedingungen einzelner Zusatzangebote. Gegenmaßnahmen: stabilen Release pinnen, Lizenzprüfung,
FishNet nur in `Infrastructure.Networking.FishNet` referenzieren, Save-Daten frei von Network-Typen halten,
Upgrade-Testszene und Lasttests. **Kein Framework** löst Datenbank, Anti-Cheat, Server Browser, NAT, World
Partition, AI-Budgeting oder sichere Combat-Validierung für uns.

## 3. Finale Zielarchitektur

```text
Client presentation/input
  -> intent (sequence, tick, persistent target ID, compact payload)
  -> FishNet transport/session boundary
  -> connection auth + rate limits
  -> authoritative command handler
  -> domain services (Inventory/Build/Harvest/Combat/Animals)
  -> transaction + persistence outbox
  -> authoritative state/delta
  -> observer-filtered replication
  -> owning UI / nearby presentations
```

```text
Assets/Project/Scripts
├── Shared/Domain          # IDs, immutable definitions, commands/results, pure rules
├── Client                 # Input, camera, HUD, audio/VFX, interpolation presentation
├── Server                 # command validation, simulation, AI, spawning, saves, admin
├── Networking
│   ├── Foundation         # frameworkfreie modes/config/IDs (begonnen)
│   └── FishNet            # bootstrap, behaviours, serializers, observers, transport adapters
└── Features               # schrittweise vertikale Inventory/Building/... Adapter
```

Assembly Definitions sollen Servercode aus Client-Assemblies ausschließen. Shared darf weder UI noch FishNet
kennen. Server kennt Shared und abstrahierte Repositories/Clock/Random; FishNet-Adapter kennt Server und Shared.
ScriptableObjects bleiben Definitionen (Item/Recipe/Structure), gespeichert und übertragen werden stabile
Definition-Keys statt Asset-Referenzen.

### Drei Betriebsarten, ein Regelwerk

- **Hosted:** `Client -> Internet -> Linux Dedicated Server -> transactional persistence + backups`.
- **Self-hosted:** `Client -> LAN/Internet -> Community Dedicated Server -> lokaler Save + Backups`.
- **Local:** standardmäßig FishNet-**Host im selben Prozess** -> identische Server Services -> lokaler Save.
  Das liefert geringe Startzeit, kein Prozessmanagement und dieselben Commands/RPCs. Der Host darf keine
  Sonderrechte erhalten: auch Loopback-Requests laufen durch Validierung. Nachteil sind Shared-Memory-Bugs und
  Pause/Lifecycle-Kopplung; deshalb läuft CI zusätzlich als zwei Prozesse. Optional kann später „Local Isolated“
  den unveränderten Dedicated Build über localhost starten (bessere Isolation/Crash Recovery, aber höhere RAM-
  Kosten, Firewall-, Patch- und Prozessmanagement). Es ist ein Deployment-Wechsel, kein Gameplay-Fork.

## 4. Network Architecture V1

### Bootstrap und Startup

1. Ein composition root liest `ServerConfiguration`, validiert Config/Secrets/Save-Pfad und bestimmt Client,
   Host oder Dedicated. Headless wird auch über Unity Dedicated-Server-Define erkannt; widersprüchliche Flags
   führen zu einem harten Startfehler.
2. Server startet Logging/metrics, Persistence und Migrationen, lädt World-Metadaten/Chunks, dann FishNet-
   Transport und akzeptiert erst anschließend Connections.
3. Client startet Presentation, lädt Endpoint/Session-Ticket, dann Transport. Keine Gameplay-Entity existiert
   vor erfolgreicher Authentisierung.
4. Local startet dieselbe Server-Pipeline und danach den lokalen Client. Keine direkte Domainmutation als
   Abkürzung.

### Connection, Player und Ownership

- Handshake enthält Protocol-/Content-Version, Auth-Ticket und Capability-Flags. Der Server prüft Ban,
  Whitelist, Passwort, Kapazität und Duplicate Login; Antworten verraten keine Secrets.
- Eine authentisierte stabile `PlayerId` ist nicht `ClientId`. Reconnect tauscht Connection/Owner aus, nicht
  Player- oder Entity-IDs. Grace period verhindert Dupes; Sessions besitzen generation/nonces.
- Server lädt den Player atomar, bestimmt eine sichere Position und spawnt die Network-Presentation. Nur Input-
  Intent/Prediction gehört dem Client; Inventory, Stats, Equipment und Welt bleiben Server Authority.
- `PlayerContext` wird explizit an UI/Interactor/Equipment injiziert und enthält lokale Presentation,
  Connection und read-only View Models. Keine `FindPlayerInventory()`- oder `Camera.main`-Semantik.

Implementierungsstand: Ein erster frameworkfreier `PlayerContext` grenzt Owner-Input/-Kamera von
Server-Authority ab. `PlayerController` und `PlayerInteractor` verwenden dessen explizite Referenzen;
`PlayerStats` tickt nur mit gesetzter Server-Authority. Die übrigen UI-/Feature-Lookups sind noch nicht
migriert und FishNet-Spawning bleibt bis zur verifizierten Paketinstallation blockiert.

### Identitäten und Nachrichtenregeln

- FishNet `ObjectId` ist flüchtig und nur Routing innerhalb einer Session.
- `PersistentEntityId` (128-bit UUID) identifiziert persistierte Player, Structures, Container, Tiere und
  relevante World Entities. Einzig der Server vergibt sie; beim Restore geschieht dies vor Observer Spawn.
- Definitionen erhalten separat versionierte String-/Hash-IDs. Save-Schemas besitzen Version/Migration.
- Client sendet **Absichten**, nie Resultate: `PickupRequest(targetId, sequence)`, nicht neue Itemmenge.
- Jeder Request prüft Sender/Owner, Zustand, Distanz/Line-of-sight, Cooldown, Kosten, Rechte, erwartete Revision
  und Rate Limit. Wiederholte Sequenzen sind idempotent. Ungültige Payloads werden verworfen und auditiert.
- Reliable ordered: Inventory/Build/Ownership/Doors/Crafting. Unreliable sequenced: Input, Aim und häufige
  Transforms. Events sind keine dauerhafte Zustandsquelle; Late Join erhält Snapshots.

### Authority pro Feature

- **Inventory/Container:** Server-Domainmodell mit Revision; Commands sind Move/Split/Use/Transfer. Owner erhält
  Snapshots/Deltas, Container-Inhalt nur autorisierte aktuelle Viewer. Mutation + World pickup/despawn ist eine
  atomare Transaktion. UI bindet ausschließlich View Models.
- **Items/Loot:** Server würfelt aus seeded/überwachbarem RNG, erzeugt ID und entscheidet Spawn/Pickup/Drop.
  Clients dürfen nur Presentation vorhersagen.
- **Building:** Client zeigt Ghost und sendet Definition/Transform/Snap-ID. Server prüft Inventar, Reichweite,
  Kollision, Terrain, Socket, Privilege/Raid-Regeln; in einer Transaktion Kosten abziehen + Structure speichern +
  spawnen. Schaden, Owner, Locks und Upgrades serverseitig.
- **Harvest:** genau ein `HarvestCommandHandler`. Animation Events erzeugen höchstens einen Request pro Swing-
  Sequenz. Server raycastet/validiert Tool, Tick, Reichweite, Node-Health/Cooldown und zahlt Loot atomar aus.
  `ToolHitbox` wird später reine lokale Treffer-Vorschau, niemals zweite Lootquelle.
- **AI/Tiere:** State Machine, Targeting, Navigation, Taming, Inventory und Damage nur serverseitig. Client
  empfängt low-rate state/animation plus interpolierte Transform-Snapshots. Mount-Input ist ein validierter
  Owner-Intent; das Tier bleibt server-owned.
- **Combat:** Owner predicted movement/recoil/feedback, Server simuliert Ammo/Fire Rate/Damage. Hitscan speichert
  eine begrenzte, tick-indexierte Hitbox-Historie; der Server clamp't den beanspruchten Tick an RTT-/Policy-
  Grenzen, rewound nur Ziele und validiert muzzle/aim/occlusion. Projektile werden serverseitig simuliert und
  optional visuell vorhergesagt. Explosions- und Gebäudeschaden laufen über ein gemeinsames Damage-Modell.

### Interest Management und Open World

- Weltpartition ist ein stabiles 2D-Spatial-Grid plus additive Terrain/POI-Chunks. Network-Observers und Scene-
  Streaming verwenden dieselben Region IDs, sind aber getrennte Services.
- Relevanz = räumliche Zelle + Nachbarzellen + Entity-Typ/Distanz + Party/Owner + explizite Beziehung (offener
  Container, Mount, Combat). Der Server ist immer Observer seiner Welt.
- Statische Structures senden Spawn-Snapshot und danach nur Zustandsänderungen; keine Transform-Ticks.
  Geschlossene Container senden keinen Inhalt. World Items/Resources haben niedrige Raten; aktive Spieler,
  Projektile und Nahkampf temporär höhere.
- Dormancy: keine Änderungen -> keine regelmäßigen Pakete. Wake bei Damage, Interaktion, Timer, Spieler-Nähe
  oder Abhängigkeit. Entfernte Wild-AI wird regionenweise geschlafen oder mit grobem Zeitmodell fortgeschrieben;
  gezähmte Tiere nutzen strengere Persistenzregeln. Respawn wird als Timestamp gespeichert, nicht als Coroutine
  für jeden ungeladenen Node.
- Chunk load: Persistence-Snapshot laden -> server simulation activation -> Network spawn nur für Observer.
  Unload erst nach Dirty-Flush/Lease-Prüfung. Nie Network Object IDs in Chunk-Saves schreiben.
- Update-Budgets sind konfigurierbar und adaptiv. Priorität: kontrollierter Player/Combat > nahe AI > dynamische
  Items > statische Änderungen. Bandbreite, serialisierte Bytes, observer count, main-thread ms und save queue
  werden pro Entity-Klasse gemessen.

### Persistence und Lifecycle

- Repository/Unit-of-Work-Grenze liegt unter Domain Services. Snapshots enthalten Schema-Version, revision,
  Persistent ID und Definition-ID. Netzwerkserialisierung und Save-DTO sind getrennt.
- Mutationen markieren Aggregate dirty und schreiben kritische Transfers/Ownership sofort transaktional bzw.
  über Write-Ahead-Log/Outbox. Periodische inkrementelle Chunk-/Player-Snapshots vermeiden Full-World-Pausen.
- Disconnect: Input stoppen, Avatar nach Regelwerk sichern/temporär weiter simulieren, Player-Snapshot flushen,
  Session lease freigeben. Reconnect übernimmt nach Auth/Generation-Prüfung dieselbe Entity.
- Shutdown: Join schließen -> Spieler informieren -> Simulation drain -> alle dirty Aggregate flushen ->
  Checkpoint/Backup -> Transport schließen. Timeout führt zu Recovery-fähigem Journal, nicht stillem Datenverlust.
- Hosted kann eine verwaltete DB verwenden; Community/Local zunächst SQLite oder atomare Dateien hinter exakt
  demselben Repository-Vertrag. Save-Pfade werden kanonisiert und Serverconfig niemals vom Client übernommen.

## 5. Skalierung ohne erfundene Spielergrenze

Keine seriöse Spielerzahl folgt allein aus der Bibliothek. Ein realistisches Ziel wird nach Profiling als
**Simulations- und Bandbreitenbudget** formuliert: worst-case Raid, dichteste Base, viele aktive AI, Inventar-
Transfers und Join-Snapshot. Ein einzelner Unity-Serverprozess wird typischerweise zuerst durch Main-Thread-
Physik/AI, Observer-Berechnung, Serialisierung/Bandbreite oder Save-Latenz begrenzt, nicht durch eine deklarierte
Connection-Zahl.

Früh unveränderlich festlegen: server authority, fixed network tick, stabile IDs, versionierte Protokolle/Saves,
spatial regions, idempotente Commands, Entity-Rateklassen, keine Network-ID in Persistence und Messbarkeit.
Später anhand Messdaten optimieren: Zellgröße, Raten, Quantisierung, Kompression, Poolgrößen, AI-Ticks,
Collider-LOD, Snapshot-Batches und DB-Indizes. World-Sharding/mehrere Simulationsprozesse ist eine spätere große
Produktentscheidung; V1 verhindert sie nicht, verspricht aber keine nahtlosen Tausende Spieler.

## 6. Implementierungsreihenfolge

1. Stabilen FishNet-Release, Lizenz, Unity-6-Kompatibilität und Transportmatrix verifizieren; Commit pinnen.
2. Assembly Definitions und Client/Shared/Server/FishNet-Abhängigkeitsregeln einführen.
3. `ServerConfiguration` um versionierte Configdatei, Secrets und Dedicated-Build-Erkennung ergänzen.
4. Composition root/FishNet bootstrap für Client, Host und Dedicated plus Prozess-Integrationstests bauen.
5. Auth/approval, Protocol-Version und stabile `PlayerId` implementieren.
6. Expliziten `PlayerContext` einführen; globale Player-, Camera- und Inventory-Lookups beseitigen.
7. Player spawn/despawn, owner-only Komponenten und predicted movement/reconciliation vertikal fertigstellen.
8. Input komplett auf Input Actions migrieren und nur für den lokalen Owner aktivieren.
9. Ein serverseitiges Interaction-Command-Gateway schaffen; E-/Nähe-Direktmutationen entfernen.
10. Inventory intern kapseln, versionierte Commands/Snapshots und atomaren Item-Pickup liefern.
11. Harvesting auf einen Serverpfad reduzieren; deterministische Tests gegen Duplicate Requests hinzufügen.
12. Persistence Repository, Save-Schema/Migration, Journaling und `PersistentEntityId`-Registry bauen.
13. Spatial grid/Observers/Dormancy und Chunk lifecycle vor massenhaft Network Objects implementieren.
14. Container, Loot und Resource Nodes als erster World-Chunk-Vertical-Slice migrieren und lasttesten.
15. Building Place/Destroy/Lock/Save über Servertransaktionen migrieren.
16. Tick-Historie und Combat-Sicherheits-Vertical-Slice (Movement + Hitscan + Damage) entwickeln.
17. AI activation/sleep und ein Wildtier migrieren; danach Taming/Inventory/Mount-Prediction.
18. Server Browser/Steam/Direct-IP/NAT als Transport- und Directory-Adapter samt Security Review ergänzen.

## 7. Technische Schulden, Risiken und bewusste Nicht-Änderungen

Unverändert bleiben zunächst Item-/Recipe-/Structure-Definitionen, Slot-UI, Crafting-Oberfläche, Building-Ghost,
Terrain und visuelles Harvesting. Sie werden nicht ersetzt, sondern später an Commands/View Models angebunden.
Noch offen sind: FishNet-Version/Transport, Tickrate, Authanbieter, Persistenzbackend, World-Partition-Größe,
Steamworks-Anbieter, Save-Migrationsstrategie, Server-Rewind-Budget, DDOS/Relay und Deployment/Updates für
Community Server.

Die neuen Foundation-Typen sind absichtlich frameworkfrei: `NetworkRunMode` verhindert Local-Sonderregeln,
`ServerConfiguration` validiert die ersten gemeinsamen Startparameter, und `PersistentEntityId` trennt dauerhafte
Identität von der künftigen FishNet-Session. Ein FishNet-Mock-Bootstrap ohne verifiziertes Paket wäre Wegwerfcode
und wurde daher ausdrücklich nicht erstellt.

## 8. Nächste zehn konkrete Aufgaben

1. FishNet Release/Unity-6-Smoke-Test dokumentieren und Paket/Lockfile pinnen.
2. Tugboat/Steam-Transportentscheidung mit Direct-IP-, NAT- und Lizenzmatrix treffen.
3. Shared/Client/Server/FishNet `.asmdef`-Grenzen hinzufügen.
4. Bootstrap mit CLI + config file + headless lifecycle implementieren.
5. Zwei-Prozess-PlayMode-Test „Dedicated start, client connect, clean shutdown“ bauen.
6. `PlayerContext` prefab-lokal injizieren und alle globalen Player-Lookups inventarisieren/entfernen.
7. Owner-only Input/Kamera/UI und serverseitigen Player Spawn implementieren.
8. Predicted Rigidbody-Movement unter latency/jitter/loss testen.
9. Interaction Request/Validation/Result als ersten durchgängigen Command Flow implementieren.
10. Inventory kapseln und Item-Pickup mit Revision, Idempotenz und atomarem Save testen.
