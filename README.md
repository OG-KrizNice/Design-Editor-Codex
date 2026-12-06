# Design-Editor

[Deutsch](#deutsch) · [English](#english) · [Windows-Download](https://github.com/OG-KrizNice/Design-Editor-Codex/releases/latest/download/Design-Editor.exe)

![Kurze Einführung in den nativen Editor · Quick tour of the native editor](docs/design-editor.gif)

## Deutsch

Der Design-Editor ist eine portable Windows-App zum Erstellen und Verwalten gemeinsamer Themes. Eine Theme-Datei enthält die helle und die dunkle Palette sowie den Darstellungsmodus. Apps mit Unterstützung für das gemeinsame JSON-Format können dieselbe Datei importieren.

1. Lade [Design-Editor.exe](https://github.com/OG-KrizNice/Design-Editor-Codex/releases/latest/download/Design-Editor.exe) herunter und öffne die Datei direkt unter Windows 10 oder 11.
2. Wähle eine Vorlage wie **Blurple Studio** oder füge mit **Theme hinzufügen** eine bearbeitbare Kopie zur Sammlung hinzu. **JSON öffnen** importiert eine weitere Vorlage. Mit **×** entfernst du den gewählten Eintrag.
3. Passe die Farben für **Hell** und **Dunkel** an. Beim Modus **System** folgt die Vorschau der Windows-Einstellung. Den Kopfzeilenverlauf kannst du mit zwei bis fünf Farbstopps, ihren Positionen und einem Winkel gestalten.
4. Wechsle zwischen **Desktop**, **Browser** und **Android**. Die Android-Vorschau enthält Statusleiste und Systemnavigation. Die Kontrastanzeige prüft ausgewählte Farbpaare.
5. Speichere das Theme mit **Theme exportieren** und importiere die JSON-Datei in einer kompatiblen App.

Der Editor arbeitet lokal. Die Sammlung liegt unter `%LOCALAPPDATA%\Design-Editor\themes.json` und bleibt beim Austausch der EXE erhalten. Über **Updates prüfen** kannst du neue Releases auf GitHub abfragen.

### Neu in 1.2.0

- **Website importieren** erstellt aus den sichtbaren Farben einer Webseite ein bearbeitbares Theme. Der Editor prüft beide Darstellungsmodi der Seite mit installiertem Edge oder Chrome im Hintergrund.
- Hexwerte wie `#A855F7` lassen sich direkt neben den Farbkacheln und bei Farbstopps eingeben. **Palette zurücksetzen** stellt die Originalfarben und den Verlauf der ausgewählten Theme-Palette wieder her.
- Kontrast, GTA, Minecraft und Diablo haben eigene Hellpaletten. Die gemeinsame Vorlage **Weltblick** verwendet die Farbwerte von Weltblick Web und Android.

## English

Design Editor is a portable Windows app for creating and managing shared themes. Each theme file contains a light palette, a dark palette, and a display mode. Apps that support the shared JSON format can import the same file.

1. Download [Design-Editor.exe](https://github.com/OG-KrizNice/Design-Editor-Codex/releases/latest/download/Design-Editor.exe) and open it directly on Windows 10 or 11.
2. Choose a preset such as **Blurple Studio**, or select **Theme hinzufügen** to add an editable copy. **JSON öffnen** imports another theme. Select **×** to remove the current entry.
3. Edit the **Hell** (*light*) and **Dunkel** (*dark*) palettes. **System** follows Windows appearance settings. Customize the header gradient with two to five stops, their positions, and an angle.
4. Switch between **Desktop**, **Browser**, and **Android** previews. The Android preview includes the status and navigation bars. The contrast panel checks selected color pairs.
5. Select **Theme exportieren** to save the JSON file and import it into a compatible app.

The editor runs locally with a German interface. It stores the library in `%LOCALAPPDATA%\Design-Editor\themes.json`, so replacing the EXE preserves your themes. **Updates prüfen** checks GitHub for new releases.

### New in 1.2.0

- **Website importieren** creates an editable theme from a webpage's visible colors. The editor checks both display modes using an installed copy of Edge or Chrome in the background.
- Enter hex colors such as `#A855F7` beside color swatches and at gradient stops. **Palette zurücksetzen** restores the original colors and gradient of the selected theme palette.
- Kontrast, GTA, Minecraft, and Diablo have distinct light palettes. The shared **Weltblick** preset uses the same colors as Weltblick on the web and Android.

## Build und Format / Build and format

Ab **1.4.0** umfasst der Windows-Editor 45 Canva-Paletten mit deutschen Namen und je einer hellen und dunklen Variante. Eigene Themes bleiben in der Sammlung. **Palette zurücksetzen** stellt für die benannten Vorlagen die gewählte Referenzpalette samt Verlauf wieder her. Die jeweils andere Palette behält ihre Änderungen.

Version **1.4.0** adds 45 Canva palettes with German names and both light and dark variants to the Windows editor. Custom themes remain in your collection. **Palette zurücksetzen** restores the selected reference palette and gradient for named presets while keeping edits to the other palette.

**App-Vorschau** zeigt die eingebundenen Original-Oberflächen von Radwetter, Weltblick und Mein Kartenarchiv mit lokalen Beispieldaten. **Automatisch** folgt der jeweiligen App-Vorlage und zeigt die Canva-Paletten in Mein Kartenarchiv. **Android** zeigt das schmale Web-Layout. Über **Farbkachel → Bildschirmpipette** kannst du Farben aus anderen Fenstern übernehmen.

**App-Vorschau** renders the bundled Radwetter, Weltblick, and Mein Kartenarchiv interfaces with local sample data. **Automatisch** follows the app preset and previews Canva palettes in Mein Kartenarchiv. **Android** selects a narrow web viewport. To pick a color from another window, open a swatch and choose **Bildschirmpipette**.

Windows PowerShell and Node.js are used to build the executable with the Windows .NET Framework compiler.

```powershell
./Build-Design-Editor.ps1
```

The build produces `Release/Design-Editor.exe`. Run `node --test theme.test.js` for JSON compatibility tests. To build and run the Windows UI test with an isolated theme library, use a fresh output directory for the test data.

The app-preview resources are bundled from adjacent Radwetter and Weltblick-Codex source folders and, when available, the built Mein-Kartenarchiv-Codex web output. Use `-PreviewProjects` to specify another parent folder.

```powershell
./Build-Design-Editor.ps1 -Verify
./Release/Design-Editor-Verify.exe (Join-Path $env:TEMP ('DesignEditor-Verify-' + [guid]::NewGuid()))
```

- [Gemeinsames JSON-Format und App-Integration / Shared JSON format and app integration](THEME-STANDARD.md)
- [Kostenlose Veröffentlichung bei F-Droid und im Microsoft Store](VEROEFFENTLICHUNG.md)
