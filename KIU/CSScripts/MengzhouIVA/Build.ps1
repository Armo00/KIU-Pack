param(
 [string]$GameRoot='D:/KSP/KSP_Clean',
 [string]$OutputDirectory=(Join-Path $PSScriptRoot '../../KIU_Chinese_Human_Spaceflight_pack/Mengzhou/Plugins')
)
$ErrorActionPreference='Stop'
$managed=Join-Path $GameRoot 'KSP_x64_Data/Managed'
$source=Join-Path $PSScriptRoot 'ModuleMengzhouCabin.cs'
$refs=@('/reference:'+(Join-Path $managed 'Assembly-CSharp.dll'))
$refs+=Get-ChildItem -LiteralPath $managed -Filter 'UnityEngine*.dll' | ForEach-Object {'/reference:'+$_.FullName}
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$dest=Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) 'KIUMengzhouCabin.dll'
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /codepage:65001 /target:library /langversion:5 /optimize+ /debug- @refs ('/out:'+$dest) $source
if($LASTEXITCODE){throw 'Mengzhou cabin switch failed to compile.'}
Get-FileHash -LiteralPath $dest | Select-Object Hash,Path | Format-List
