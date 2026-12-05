# Kostenlos veröffentlichen

Stand 5. Dezember 2026.

## Android bei F-Droid

Für den offiziellen F-Droid-Katalog ist die Einreichung kostenlos. Voraussetzung ist eine öffentlich zugängliche, frei lizenzierte App, die der Katalog aus den Quellen bauen kann. Prüfe App-Code, Abhängigkeiten und mitgelieferte Ressourcen wie Icons, Schriftarten und Modelle. Dokumentiere bei Apps wie Sprachassistent und Weltblick, wie optionale Modelle bezogen werden und welche Lizenzen dafür gelten. Prüfe die Eignung pro App. [F-Droid-Aufnahmeregeln](https://f-droid.org/en/docs/Inclusion_Policy/)

1. Lege Lizenz, Buildanleitung, unterstützte Android-Versionen und Installationshinweise ins öffentliche Quellrepository. Verwende für die Einreichung einen festen Release-Tag. Hinterlege Beschreibung, Icon und Screenshots als Fastlane-Metadaten, falls verfügbar.
2. Entscheide die Signatur vor der ersten Einreichung. Für ein Update einer vorhandenen APK müssen Paket-ID und Signatur kompatibel bleiben und der `versionCode` steigen. F-Droid kann selbst signieren. Sollen bestehende Installationen deiner APK den Kanal wechseln können, richte einen reproduzierbaren Build ein und lasse F-Droid den mit deinem vorhandenen Schlüssel signierten Build verifizieren. Teste den Wechsel an einer Vorversion mit Testdaten. [F-Droid-Anleitung zur Einreichung und Signatur](https://f-droid.org/en/docs/Submitting_to_F-Droid_Quick_Start_Guide/)
3. Erstelle in `fdroiddata` einen Merge Request mit der App-Metadatendatei und dem Rezept für exakt diesen Quellstand. Alternativ reiche die App über den dort verlinkten Tracker für Packaging-Requests ein. Bearbeite die Prüfrückmeldungen. [F-Droid-FAQ für Entwickler](https://f-droid.org/en/docs/FAQ_-_App_Developers/)
4. Prüfe die veröffentlichte Version aus dem F-Droid-Client. Wenn die App zum offiziellen Kanal gehört, werden neue Versionen über diesen Kanal angeboten. Teste dafür vor der Freigabe den Übergang von der vorherigen F-Droid-Version.

## Windows im Microsoft Store

Für ein Einzelentwicklerkonto ist die Registrierung im neuen Microsoft-Anmeldeverfahren kostenlos. Verwende für den kostenlosen Signaturweg ein MSIX-Paket. Nach erfolgreicher Zertifizierung übernimmt Microsoft die Signatur. Bei einer MSI- oder EXE-Einreichung muss der Herausgeber selbst eine passende Authenticode-Signatur bereitstellen. [Kontoeröffnung](https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-individual-developer) · [Microsoft zu den Signaturkosten](https://learn.microsoft.com/windows/apps/package-and-deploy/code-signing-options)

1. Öffne [Microsofts Einstieg für Store-Entwickler](https://storedeveloper.microsoft.com/), wähle den kostenlosen Einstieg als Einzelentwickler und schließe die Identitätsprüfung ab.
2. Reserviere in Partner Center den Namen und entnimm dort Paketname und Herausgeber. Erstelle mit der Windows-Toolchain ein MSIX mit diesen Werten, korrekter Architektur und den erforderlichen Store- und Taskleistenbildern.
3. Teste eine saubere Installation und ein Versionsupdate. Bei einem Wechsel von einer portablen EXE auf ein Store-Paket ist der Zugriff auf die bestehenden Nutzerdaten gesondert zu prüfen. Falls sich der Datenpfad ändert, übernimm die vorhandenen Daten beim ersten Start in einem nachvollziehbaren Import.
4. Lege im Angebot die App als kostenlos an. Hinterlege Beschreibung, Screenshots sowie die geforderten Datenschutz- und Supportinformationen und lade das MSIX hoch. Reiche den Build zur Zertifizierung ein. Für einen festen Freigabezeitpunkt kannst du die Veröffentlichung in Partner Center zurückstellen. [Microsofts Anleitung für die erste App](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/publish-first-app) · [Zertifizierung und Freigabe](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-certification-process)
5. Teste das Store-Update mit einer höheren Paketversion und derselben Paketidentität. Store-Nutzer erhalten Updates über den Store, abhängig von dessen Einstellungen.
