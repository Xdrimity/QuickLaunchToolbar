# QuickLaunch Toolbar

Eine moderne WPF-Schnellstartleiste für Windows mit Kategorien und jeweils
zehn frei belegbaren Schaltflächen.

## Funktionen

- sitzt zentriert am oberen Bildschirmrand und bleibt im Vordergrund
- lässt sich auf eine schmale Lasche ein- und wieder ausklappen
- frei anlegbare Kategorien als Registerkarten
- jede Kategorie besitzt zehn eigene Schaltflächen
- Kategorien per Rechtsklick umbenennen oder löschen
- merkt sich die zuletzt ausgewählte Kategorie
- verteilt alle Registerkarten ohne Scrollleiste auf die verfügbare Breite
- öffnet Programme, Dateien, Ordner und HTTP/HTTPS-Webseiten
- führt VBS-, PowerShell-, BAT- und CMD-Skripte aus
- Linksklick auf eine leere Taste öffnet den Editor
- Rechtsklick auf eine Taste ermöglicht Bearbeiten oder Löschen
- vorhandene Einstellungen der ersten Version werden automatisch übernommen
- speichert die Konfiguration dauerhaft unter
  `%LOCALAPPDATA%\QuickLaunchToolbar\buttons.json`

## Voraussetzungen

- Windows 10 oder Windows 11
- Visual Studio 2022 mit der Workload **.NET-Desktopentwicklung**
- .NET 8 SDK

## Starten

1. `QuickLaunchToolbar.csproj` in Visual Studio öffnen.
2. Abhängigkeiten wiederherstellen lassen.
3. Mit `F5` starten.

Alternativ in einer Developer PowerShell:

```powershell
dotnet run --project .\QuickLaunchToolbar.csproj
```

## Veröffentlichen

Eine eigenständige 64-Bit-EXE lässt sich so erzeugen:

```powershell
dotnet publish .\QuickLaunchToolbar.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -p:PublishSingleFile=true
```

Die Ausgabe liegt anschließend unter
`bin\Release\net8.0-windows\win-x64\publish`.

## Bedienung

- **Linksklick:** Eintrag starten; eine leere Taste einrichten
- **Rechtsklick auf eine Taste:** Eintrag bearbeiten oder löschen
- **+ neben den Registerkarten:** Neue Kategorie erstellen
- **Rechtsklick auf eine Kategorie:** Kategorie umbenennen oder löschen
- **Pfeillasche:** Toolbar ein- oder ausklappen
- **×:** Anwendung schließen

PowerShell-Skripte werden ohne Profil gestartet. Die Toolbar umgeht nicht die
lokal eingestellte PowerShell-Ausführungsrichtlinie.
