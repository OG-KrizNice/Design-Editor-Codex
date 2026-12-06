# Gemeinsames Theme für bestehende und neue Apps

## Dateiformat

`app-theme.json` ist UTF-8-JSON mit `version: 1`, dem Modus `light`, `dark` oder `system` in `mode` und je einem vollständigen Objekt in `palettes.light` und `palettes.dark`. Alle Farben sind sRGB-Werte als `#RRGGBB`. Der Modus `system` verwendet die aktuelle Betriebssystempalette und reagiert auf deren Wechsel.

| Farbschlüssel | Verwendung |
|---|---|
| `background`, `surface`, `raised`, `line` | Fensterhintergrund, Flächen, erhöhte Flächen und Trennlinien |
| `text`, `muted`, `primary`, `onPrimary` | Text, Sekundärtext, Akzent und Text auf Akzent |
| `focus`, `error` | Tastaturfokus und Fehlermeldung. Status zusätzlich durch Text oder Symbol vermitteln. |
| `statusBar`, `onStatusBar` | Hintergrund und Vordergrund der Statusleiste |
| `navigationBar`, `onNavigationBar` | Hintergrund und Vordergrund der Systemnavigation |

Die neun bisherigen Farbschlüssel stehen zusätzlich auf oberster Ebene. Der Editor schreibt dort die im Exportzeitpunkt sichtbare Palette. Altversionen von Bing-Archiv und YT-Playlist-Archiv ignorieren die übrigen Felder und lesen diese neun Werte. Neue Leser verwenden bei einer versionierten Datei die beiden Paletten und den Modus. Sie dürfen Altdateien mit flachen Farben weiterhin als einzelne Palette lesen.

Die optionalen Palettenfarben `inactiveTab` und `onInactiveTab` setzen Fläche und Text inaktiver Tabs in Radwetter. Aktive Tabs verwenden weiterhin `primary` und `onPrimary`. Bei einem älteren Theme ohne Tabfarben zeigt Radwetter seine bisherige Darstellung.

Optionale Felder sind `name` mit bis zu 60 Zeichen sowie `gradients` mit einem Kopfzeilenverlauf für `light`, `dark` oder beide Paletten. Ein Verlauf enthält `angle` als ganzzahligen CSS-Winkel von 0 bis 359 und `stops` als zwei bis fünf Einträge mit `color` und der ganzzahligen Prozentposition `at`. Positionen beginnen bei 0, steigen strikt und enden bei 100. Ohne passenden Verlauf bleibt die Kopfzeile einfarbig. Statusleiste und Systemnavigation behalten ihre eigenen Farben.

Importe werden als benannte Einträge zur lokalen Sammlung hinzugefügt. Die App speichert die aktive Auswahl und zeigt ein × neben jedem entfernbaren Import. Beim Entfernen der aktiven Palette wählt sie einen verbleibenden Eintrag oder den Systemmodus. Die App speichert Auswahl und Sammlung zusammen und behält ältere Theme- und App-Daten.

Validiere den vollständigen Inhalt vor der Übernahme. Bei fehlerhafter Datei oder unbekannter Version bleibt das letzte gültige Theme aktiv. Beim Erststart stehen mitgelieferte Standardpaletten zur Verfügung. Beim Ersetzen einer lokalen Datei schreibe zuerst eine temporäre Datei am Zielort und ersetze die bisherige Datei atomar, soweit das Dateisystem es unterstützt. Platziere das Theme bei der App-Konfiguration im Benutzerprofil oder importiere es über den plattformeigenen Dateidialog. Android und Browser verwenden eine importierte lokale Kopie. Die Aktualisierung eines Themes ist unabhängig vom Update des Programms.

## Umsetzung je Projekt

Die gemeinsame Schnittstelle ist die Theme-Datei. Die Projektsprachen und der Programmcode bleiben für den Theme-Import nutzbar. Änderungen an der Laufzeitumgebung brauchen einen konkreten Grund und einen geprüften Migrationsweg.

| Projekt | Anschluss |
|---|---|
| Bing-Archiv | Der Test-Build unterstützt beide Paletten, Systemmodus, Legacy-Import, Kopfzeilenverlauf und die Theme-Sammlung mit ×. Taskleistenidentität und Paketierung des endgültigen Releases prüfen. |
| YT-Playlist-Archiv | Test-Build 1.1.5 unterstützt beide Paletten, Systemmodus, Legacy-Import, Kopfzeilenverlauf und die Theme-Sammlung mit ×. Der Tk-Test deckt auch die Übernahme von Playlist-Daten und noch nicht exportierten Einträgen ab. |
| Headset-Wachhalter | Im aktiven C#-WinForms-Projekt importieren. Fenstertitel, Taskleiste, Infobereich und Autostart mitprüfen. |
| Mein Kartenarchiv | Vorhandene CSS-Variablen und die eingesetzte Browser-UI verwenden. Den Austausch der Windows-EXE mit einer Kopie des bestehenden Benutzerprofils testen. |
| Radwetter | Der Android-Testbuild 1.2.8 enthält die Theme-Sammlung, den Import und Kopfzeilenverläufe. Der auf dem Pixel installierte Build stimmt mit der lokalen Test-APK überein. Widgets und gespeicherte Beobachtungen in die Release-Abnahme einbeziehen. |
| Weltblick | Android 0.4.3 mit der Theme-Verwaltung ist auf dem Pixel installiert. Gespeicherte Einträge und laufende Übersetzungswarteschlangen in die Release-Abnahme einbeziehen. |
| Sprachassistent | Android 0.2.9 mit der Theme-Verwaltung ist auf dem Pixel installiert. Aufnahmen und Modelle in die Release-Abnahme einbeziehen. |
| ArtCraft | Die bereitgestellten Ordner enthalten installierte Versionen der Open-Source-Projekte FilmCraft, PhotoCraft und Launcher. Für eigene Builds kommen die Upstream-Repositories oder deren Theme-Schnittstellen infrage. Die Lizenzhinweise der installierten Builds haben gesonderte Vorgaben für die Marken und Icons. [ArtCraft-Projektübersicht](https://www.getartcraft.com/) |

## Plattform und Tests

- **Browser:** CSS-Variablen auf die Anwendung anwenden. Für Systemwechsel `matchMedia('(prefers-color-scheme: dark)')` und das zugehörige Änderungsereignis verwenden. Tab-Icon und gegebenenfalls Web-App-Icons einbinden.
- **Windows:** Internen Modus und Titelleiste gemeinsam aktualisieren. Fenster-ICO, EXE-Ressource und bei Programmen mit Infobereich auch das Tray-Icon setzen. Das Icon in kleiner Darstellung und an eine Taskleiste angeheftet prüfen.
- **Linux:** Vorhandene UI an die Desktop-Einstellung anbinden. Desktop-Datei und Icon mit der Paketierung installieren und die Darstellung im Anwendungsmenü und in der Fensterliste prüfen.
- **Android:** App-Inhalte mit Systemleisten und Insets abstimmen, bei aktuellen Edge-to-edge-Versionen mit gezeichnetem Hintergrund unter den Leisten. Aus den Vordergrundfarben die native helle oder dunkle Symbolvariante ableiten. Gesten- und Drei-Tasten-Navigation testen. Adaptive Launcher-Icons und gegebenenfalls ein einfarbiges Benachrichtigungssymbol verwenden.
- **Buildabnahme:** Jede App zuerst mit dem vorherigen Release und Testdaten installieren, dann das Update auf dieselbe Installation anwenden. Daten, Einstellungen, zuletzt gewählte Palette, Betriebssystemwechsel bei geöffneter App und Icons prüfen. Auf Android zuerst Geräteautorisierung, App-ID, installierte Version, Signatur und Zielversion vergleichen. Erst danach die geprüfte Release-APK mit `adb install -r PFAD_ZUR_APK` installieren.
- **App-Updates:** In Store-Builds erledigt der jeweilige Kanal die Aktualisierung. Bei Linux-Repositories nutzt die App den Paketmanager. Bei portablen Windows-Releases werden die Programme am selben Ort ersetzt. Automatisches Ersetzen erst nach Prüfung einer vertrauenswürdigen Signatur, mit temporärer Datei und Möglichkeit zur Wiederherstellung freigeben. Direkte Android-APKs können auf Updates prüfen und den Android-Installationsdialog öffnen. Die stille Installation ist abhängig von den Rechten des Installers. Browser-Updates werden über den bestehenden Web-Bereitstellungsweg verteilt, bei installierbarer Web-App mit einer kontrollierten Cache-Aktualisierung.
