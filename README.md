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

## English

Design Editor is a portable Windows app for creating and managing shared themes. Each theme file contains a light palette, a dark palette, and a display mode. Apps that support the shared JSON format can import the same file.

1. Download [Design-Editor.exe](https://github.com/OG-KrizNice/Design-Editor-Codex/releases/latest/download/Design-Editor.exe) and open it directly on Windows 10 or 11.
2. Choose a preset such as **Blurple Studio**, or select **Theme hinzufügen** to add an editable copy. **JSON öffnen** imports another theme. Select **×** to remove the current entry.
3. Edit the **Hell** (*light*) and **Dunkel** (*dark*) palettes. **System** follows Windows appearance settings. Customize the header gradient with two to five stops, their positions, and an angle.
4. Switch between **Desktop**, **Browser**, and **Android** previews. The Android preview includes the status and navigation bars. The contrast panel checks selected color pairs.
5. Select **Theme exportieren** to save the JSON file and import it into a compatible app.

The editor runs locally with a German interface. It stores the library in `%LOCALAPPDATA%\Design-Editor\themes.json`, so replacing the EXE preserves your themes. **Updates prüfen** checks GitHub for new releases.

## Build und Format / Build and format

Windows PowerShell and Node.js are used to build the executable with the Windows .NET Framework compiler.

```powershell
./Build-Design-Editor.ps1
```

The build produces `Release/Design-Editor.exe`. Run `node --test theme.test.js` for JSON compatibility tests. To build and run the Windows UI test with an isolated theme library, use a fresh output directory for the test data.

```powershell
./Build-Design-Editor.ps1 -Verify
./Release/Design-Editor-Verify.exe (Join-Path $env:TEMP ('DesignEditor-Verify-' + [guid]::NewGuid()))
```

- [Gemeinsames JSON-Format und App-Integration / Shared JSON format and app integration](THEME-STANDARD.md)
- [Kostenlose Veröffentlichung bei F-Droid und im Microsoft Store](VEROEFFENTLICHUNG.md)
