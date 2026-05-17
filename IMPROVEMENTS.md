# Afterlight – Verbesserungs- und Feature-Ideen

Dieses Dokument sammelt konkrete Verbesserungen, die beim Code-Review aufgefallen sind, sowie Ideen für neue Spielsysteme.

## Bereits umgesetzte Verbesserungen

- **Sicheres Crafting:** Crafting prüft nun vor dem Entfernen der Zutaten, ob das Ergebnis im Inventar oder im Building-Radialmenü abgelegt werden kann. Dadurch gehen keine Ressourcen verloren, wenn kein Platz vorhanden ist.
- **Besseres Item-Stacking:** Normale Crafting-Ergebnisse verwenden wieder das ursprüngliche Item-Asset, damit sie mit bestehenden Stacks zusammengelegt werden können. Blueprint-modifizierte Items werden weiterhin als eigene Instanz erzeugt.
- **Harvesting robuster gemacht:** ResourceNodes brechen sauber ab, wenn kein Inventar gefunden wird, beachten fehlenden Inventarplatz und suchen die Harvest-UI nur einmal pro Harvest-Vorgang.

## Kurzfristige Verbesserungen

- **Respawn-System:** `PlayerStats.Die()` enthält aktuell nur einen Log-Eintrag. Sinnvoll wären Respawn-Punkte, temporärer Kontrollverlust, Item-Drop beim Tod und UI-Feedback.
- **Speichern/Laden:** Inventar, platzierte Strukturen, Spielerwerte und freigeschaltete Blueprints sollten serialisiert werden, damit Fortschritt erhalten bleibt.
- **Inventar-Feedback:** Bei vollem Inventar sollte eine UI-Meldung erscheinen, nicht nur ein `Debug.LogWarning`.
- **Tool-Durability:** Werkzeuge könnten bei ResourceNode-Treffern Haltbarkeit verlieren und bei 0 Haltbarkeit kaputtgehen.
- **Crafting-Queues:** Längere Crafting-Vorgänge mit Timer, Abbrechen und Warteschlange würden das Survival-Gefühl stärken.

## Mittelfristige Feature-Ideen

- **Base-Upkeep:** Gebäude könnten regelmäßig Ressourcen benötigen, sonst verlieren sie Haltbarkeit.
- **Wetter und Temperatur:** Kälte, Regen und Tageszeit können Hunger, Durst, Sichtweite und Ausdauer beeinflussen.
- **Erweiterte Blueprints:** Blueprint-Raritäten könnten zufällige Stat-Rolls, Reparaturkosten und besondere Effekte erhalten.
- **Loot-Container:** Kisten, Fässer oder Wracks mit Loot-Tabellen und Respawn-Timer.
- **Furnace-Ausbau:** Brennstoff-Effizienz, mehrere Input-Slots, Output-Warteschlange und Rauch/Hitze-Effekte.

## Qualitäts- und Technik-Ideen

- **Automatisierte PlayMode-Tests:** Besonders für Inventar, Crafting, ResourceNodes und Building-Platzierung.
- **ScriptableObject-Validierung:** Editor-Warnungen für Rezepte ohne Output, Drops ohne Item, falsche Stackgrößen oder fehlende Prefabs.
- **Caching statt `FindAnyObjectByType`:** Häufige Lookups in Hotpaths sollten über Referenzen oder Service-Komponenten laufen.
- **Layer-/Tag-Konstanten:** Strings wie `ToolHitbox`, `Resource` oder `Default` zentralisieren, um Tippfehler zu vermeiden.
- **Debug-Log-Level:** Debug-Ausgaben optional machen, damit Release-Builds nicht mit Logs geflutet werden.
