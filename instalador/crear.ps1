param(
    [string]$WiX,
    [string]$Ejecutable,
    [string]$Destino = "$PSScriptRoot\..\dist",
    [switch]$SinValidacionICE
)
$ErrorActionPreference = 'Stop'
$src = (Resolve-Path "$PSScriptRoot\..\src").Path
$obj = Join-Path $src 'obj'
if (!$WiX) {
    $cache = Join-Path $PSScriptRoot 'obj'
    $null = New-Item -ItemType Directory -Path $cache -Force
    $pkg = Join-Path $cache 'wix.3.14.1.nupkg'
    if (!(Test-Path -LiteralPath $pkg)) {
        Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/wix/3.14.1/wix.3.14.1.nupkg' -OutFile $pkg
    }
    if ((Get-FileHash -LiteralPath $pkg -Algorithm SHA256).Hash -ne '15D50463C73DCE31FBEA5440AC33AF47E92D54D4188166D207E9E39577B8FE0F') {
        throw 'El paquete de WiX no coincide con la version esperada.'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $extract = Join-Path $cache ('wix-'+[guid]::NewGuid().ToString('N'))
    [System.IO.Compression.ZipFile]::ExtractToDirectory($pkg,$extract)
    $WiX = Join-Path $extract 'tools'
}
$WiX = (Resolve-Path -LiteralPath $WiX).Path
& "$src\compilar.ps1"
if (!$Ejecutable) { $Ejecutable = Join-Path $src 'bin\Papelitos.exe' }
$Ejecutable = (Resolve-Path -LiteralPath $Ejecutable).Path
if ([System.Diagnostics.FileVersionInfo]::GetVersionInfo($Ejecutable).FileVersion -ne '1.3.0.0') {
    throw 'El instalador corresponde a Papelitos 1.3.0.'
}
& "$obj\IconBuilder.exe" "$obj\Papelitos.ico" $obj
if ($LASTEXITCODE -ne 0) { throw 'Error al crear los recursos del asistente.' }
$null = New-Item -ItemType Directory -Path $Destino -Force
$msi = Join-Path (Resolve-Path -LiteralPath $Destino).Path 'Papelitos-1.3.0.msi'
$ext = @('-ext',"$WiX\WixNetFxExtension.dll",'-ext',"$WiX\WixUIExtension.dll")
& "$WiX\candle.exe" -nologo -arch x86 @ext "-dAppFile=$Ejecutable" "-dAssets=$obj" -out "$obj\Papelitos.wixobj" "$PSScriptRoot\Papelitos.wxs"
if ($LASTEXITCODE -ne 0) { throw 'No se pudo compilar el paquete.' }
$options = @()
if ($SinValidacionICE) { $options += '-sval' }
& "$WiX\light.exe" -nologo -spdb -cultures:es-es @options @ext -out $msi "$obj\Papelitos.wixobj"
if ($LASTEXITCODE -ne 0) { throw 'No se pudo generar el MSI.' }
Get-FileHash -Algorithm SHA256 -LiteralPath $msi | Format-List Path,Hash
