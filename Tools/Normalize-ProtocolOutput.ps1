$ErrorActionPreference = 'Stop'
$settingsDirectory = Join-Path $PSScriptRoot 'ProtocolExportTool'
$settings = Get-Content -LiteralPath (Join-Path $settingsDirectory 'ExporterSettings.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$outputDirectories = @(
    $settings.Export.NetworkProtocolServerDirectory.Value,
    $settings.Export.NetworkProtocolClientDirectory.Value
)

foreach ($relativeDirectory in $outputDirectories) {
    $outputDirectory = [IO.Path]::GetFullPath((Join-Path $settingsDirectory $relativeDirectory))
    foreach ($file in Get-ChildItem -LiteralPath $outputDirectory -Filter '*.cs' -File) {
        $source = [IO.File]::ReadAllText($file.FullName)
        $normalized = [regex]::Replace($source, '[ \t]+(?=\r?$)', '', [Text.RegularExpressions.RegexOptions]::Multiline)
        if ($normalized -ne $source) {
            [IO.File]::WriteAllText($file.FullName, $normalized, [Text.UTF8Encoding]::new($false))
        }
    }
}
