param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'Release'),
    [switch]$Verify,
    [string]$PreviewProjects = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out = [IO.Path]::GetFullPath($OutputDirectory)
[void][IO.Directory]::CreateDirectory($out)
$source = Join-Path $PSScriptRoot 'native'
$icon = Join-Path $PSScriptRoot 'icon.ico'
$temporary = Join-Path ([IO.Path]::GetTempPath()) ('DesignEditor-' + [guid]::NewGuid().ToString('N') + '.json')
$previewArchive = [IO.Path]::ChangeExtension($temporary, '.zip')

Push-Location $PSScriptRoot
try {
    $presets = node -e 'const fs=require("node:fs"); const plain=require("./theme.js"); const blurple=plain.parseTheme(fs.readFileSync("native/blurple-studio.json","utf8")); process.stdout.write(JSON.stringify([blurple,...plain.createPresets()]));'
    if ($LASTEXITCODE -ne 0) { throw 'Die mitgelieferten Themes konnten nicht geladen werden.' }
    [IO.File]::WriteAllText($temporary, $presets, [Text.UTF8Encoding]::new($false))
    $options = @('/nologo', '/optimize+', '/utf8output', '/codepage:65001',
        '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.Web.Extensions.dll', '/r:System.Net.Http.dll',
        '/r:System.IO.Compression.dll',
        "/resource:$temporary,presets.json", "/win32icon:$icon",
        "/resource:$(Join-Path $source 'reference-palettes.json'),reference-palettes.json",
        "/resource:$(Join-Path $PSScriptRoot 'Canva-Themes-Katalog.json'),catalog.json",
        "/resource:$(Join-Path $source 'website-colors.js'),website-colors.js",
        "/resource:$(Join-Path $source 'weltblick-presets-before-unification.json'),weltblick-presets-before-unification.json",
        (Join-Path $source 'ThemeDocument.cs'), (Join-Path $source 'WebsiteImporter.cs'),
        (Join-Path $source 'AppPreview.cs'), (Join-Path $source 'Program.cs'))
    & (Join-Path $PSScriptRoot 'Build-App-Preview.ps1') -Projects $PreviewProjects -Archive $previewArchive
    if ([IO.File]::Exists($previewArchive)) { $options = @("/resource:$previewArchive,app-previews.zip") + $options }
    $application = Join-Path $out 'Design-Editor.exe'
    & $compiler '/target:winexe' "/out:$application" @options
    if ($LASTEXITCODE -ne 0) { throw 'Der Windows-Build ist fehlgeschlagen.' }
    Write-Output $application

    if ($Verify) {
        $runner = Join-Path $out 'Design-Editor-Verify.exe'
        & $compiler '/target:exe' '/main:DesignEditor.Verify' "/out:$runner" @options (Join-Path $source 'Verify.cs')
        if ($LASTEXITCODE -ne 0) { throw 'Der Test-Build ist fehlgeschlagen.' }
        Write-Output $runner
    }
}
finally {
    Pop-Location
    if ([IO.File]::Exists($temporary)) { [IO.File]::Delete($temporary) }
    if ([IO.File]::Exists($previewArchive)) { [IO.File]::Delete($previewArchive) }
}
