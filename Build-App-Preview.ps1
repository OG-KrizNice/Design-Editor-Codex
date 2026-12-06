param([string]$Projects, [string]$Archive)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$radwetter = Join-Path $Projects 'Radwetter/dist'
$weltblick = Join-Path $Projects 'Weltblick-Codex/public'
if (!(Test-Path -LiteralPath (Join-Path $radwetter 'theme-settings.js')) -or
    !(Test-Path -LiteralPath (Join-Path $weltblick 'app-theme.mjs'))) { return }

$zip = [IO.Compression.ZipFile]::Open($Archive, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($app in @{Id='radwetter'; Path=$radwetter}, @{Id='weltblick'; Path=$weltblick}) {
        foreach ($file in Get-ChildItem -LiteralPath $app.Path -File) {
            if ($file.Extension -notin @('.html','.js','.mjs','.css','.json','.png','.svg','.webp','.ico','.webmanifest')) { continue }
            $entry = "$($app.Id)/$($file.Name)"
            if ($app.Id -eq 'radwetter' -and $file.Name -eq 'index.html') {
                $html = [IO.File]::ReadAllText($file.FullName)
                $seed = '<script>localStorage.setItem("rw-places",JSON.stringify([{name:"Freiburg im Breisgau",region:"Baden-Württemberg",country:"Deutschland",lat:47.996,lon:7.85,tz:"Europe/Berlin"}]));</script>'
                $writer = [IO.StreamWriter]::new($zip.CreateEntry($entry).Open(), [Text.UTF8Encoding]::new($false))
                try { $writer.Write($html.Replace('</head>', "$seed</head>")) } finally { $writer.Dispose() }
                continue
            }
            if ($file.Name -notin @('theme-settings.js','app-theme.mjs')) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $entry)
                continue
            }
            $code = [IO.File]::ReadAllText($file.FullName)
            if ($app.Id -eq 'radwetter') {
                $anchor = 'function apply() {'
                $changed = $code.Replace($anchor, 'function apply() { const live = window.designEditorTheme;').
                    Replace("const resolved = state.modes", "const resolved = live?.mode || (state.modes").
                    Replace(": state.modes;", ": state.modes);").
                    Replace('const design = active?.theme', 'const design = live || active?.theme').
                    Replace('Boolean(active)', 'Boolean(live || active)').
                    Replace('active ? colors.text', '(live || active) ? colors.text')
                $register = $changed.LastIndexOf('  render();', [StringComparison]::Ordinal)
                if (!$changed.Contains('const design = live ||') -or !$changed.Contains('const resolved = live?.mode ||')) {
                    throw "Die Radwetter-Vorschau konnte ihre Palette nicht mit der aktuellen App verbinden."
                }
            } else {
                $anchor = 'effectiveTheme(current(),state.override,darkQuery.matches)'
                $changed = $code.Replace($anchor, 'effectiveTheme(window.designEditorTheme || current(),window.designEditorTheme ? null : state.override,darkQuery.matches)')
                $register = $changed.LastIndexOf(' apply();', [StringComparison]::Ordinal)
            }
            if (!$code.Contains($anchor) -or $changed -eq $code -or $register -lt 0) { throw "Vorschauanschluss fehlt für $entry." }
            $hook = " window.designEditorRefresh = apply;`n"
            $changed = $changed.Insert($register, $hook)
            $writer = [IO.StreamWriter]::new($zip.CreateEntry($entry).Open(), [Text.UTF8Encoding]::new($false))
            try { $writer.Write($changed) } finally { $writer.Dispose() }
        }
    }
    $archive = Join-Path $Projects 'Mein-Kartenarchiv-Codex/.release-work/dist'
    $index = Join-Path $archive 'index.html'
    if (Test-Path -LiteralPath $index) {
        foreach ($file in Get-ChildItem -LiteralPath $archive -File -Recurse) {
            $relative = $file.FullName.Substring($archive.Length + 1).Replace('\', '/')
            if ($relative -in @('index.html','sw.js') -or $relative.StartsWith('workbox-')) { continue }
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, "kartenarchiv/$relative")
        }
        $html = [IO.File]::ReadAllText($index)
        $bridge = @'
<script>
window.designEditorRefresh = () => {
    const app = document.querySelector(".app");
    const theme = window.designEditorTheme;
    if (!app || !theme) return;
    app.dataset.theme = "custom";
    app.style.colorScheme = theme.mode;
    const palette = theme.palettes[theme.mode];
    for (const [name,color] of Object.entries(palette)) app.style.setProperty("--" + name, color);
    app.style.setProperty("--border", palette.line);
    const gradient = theme.gradients[theme.mode];
    if (gradient) app.style.setProperty("--header-gradient", "linear-gradient(" + gradient.angle + "deg," +
        gradient.stops.map(stop => stop.color + " " + stop.at + "%").join(",") + ")");
    else app.style.removeProperty("--header-gradient");
};
</script>
'@
        $writer = [IO.StreamWriter]::new($zip.CreateEntry('kartenarchiv/index.html').Open(), [Text.UTF8Encoding]::new($false))
        try { $writer.Write($html.Replace('</body>', "$bridge`n</body>")) } finally { $writer.Dispose() }
    }
}
finally { $zip.Dispose() }
