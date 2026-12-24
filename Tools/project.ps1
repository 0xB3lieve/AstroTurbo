# The project's name, page and version, read from Source\launcher\Project.cs (the only place to change them).
function Read-ProjectConstant([string]$Name) {
    $file = Join-Path (Split-Path -Parent $PSScriptRoot) 'Source\launcher\Project.cs'
    $found = Select-String -Path $file -Pattern "const string $Name = `"([^`"]+)`"" | Select-Object -First 1
    if (-not $found) { throw "Source\launcher\Project.cs has no $Name" }
    $found.Matches[0].Groups[1].Value
}
$ProjectName = Read-ProjectConstant 'Name'
$ProjectVersion = Read-ProjectConstant 'Version'
$ProjectPage = 'https://github.com/' + (Read-ProjectConstant 'Repository')
