$ErrorActionPreference = 'Stop'

$startupDirectory = [Environment]::GetFolderPath([Environment+SpecialFolder]::Startup)
$shortcutPath = Join-Path $startupDirectory 'PS3 Eye Virtual Camera.lnk'
if (Test-Path -LiteralPath $shortcutPath) {
    Remove-Item -LiteralPath $shortcutPath
    Write-Output 'Disabled camera startup.'
}
else {
    Write-Output 'Camera startup was not enabled.'
}
