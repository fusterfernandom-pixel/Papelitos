param([string]$Destino = "$PSScriptRoot\bin",[switch]$Pruebas)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$sdk = (dotnet --list-sdks | Select-Object -Last 1)
if ($sdk -notmatch '^([\w.\-]+) \[(.+)\]') { throw 'Se necesita el SDK de .NET moderno para compilar.' }
$csc = Join-Path $Matches[2] ($Matches[1] + '\Roslyn\bincore\csc.dll')
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path $fx)) { $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
$refs = foreach ($lib in 'mscorlib','System','System.Core','System.Windows.Forms','System.Drawing','System.Xml','System.Xml.Linq','Microsoft.CSharp') { "/r:$fx\$lib.dll" }
$null = New-Item -ItemType Directory -Path $Destino -Force
$Destino = (Resolve-Path $Destino).Path
$opts = @('/nologo','/noconfig','/nostdlib+','/langversion:10','/platform:anycpu','/optimize+','/utf8output','/codepage:65001',"/win32manifest:$PSScriptRoot\app.manifest")
$fuentes = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs').FullName
function Compilar-Papelitos {
    & dotnet $csc @opts @refs @args
    if ($LASTEXITCODE -ne 0) { throw 'Error al compilar Papelitos.' }
}
$obj = Join-Path $PSScriptRoot 'obj'
$null = New-Item -ItemType Directory -Path $obj -Force
Compilar-Papelitos /target:exe /main:Papelitos.IconBuilder "/out:$obj\IconBuilder.exe" "$PSScriptRoot\Art.cs" "$PSScriptRoot\build\IconBuilder.cs"
& "$obj\IconBuilder.exe" "$obj\Papelitos.ico"
if ($LASTEXITCODE -ne 0) { throw 'No se pudo crear el icono.' }
Compilar-Papelitos /target:winexe /main:Papelitos.Program "/win32icon:$obj\Papelitos.ico" "/out:$Destino\Papelitos.exe" @fuentes
if ($Pruebas) {
    Compilar-Papelitos /target:exe /main:Papelitos.Tests "/win32icon:$obj\Papelitos.ico" "/out:$Destino\Pruebas.exe" @fuentes "$PSScriptRoot\test\Tests.cs"
}
