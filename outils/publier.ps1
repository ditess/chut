# Publie la version écrite dans Programme.cs : vérifie, fabrique, signe, puis envoie. Tous les Chut installés la prendront seuls.
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$projet = Split-Path $PSScriptRoot; Set-Location $projet
$src = "$projet\Chut\src"; $net = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"
function Git-Sur { & git @args; if ($LASTEXITCODE) { throw "git $($args[0]) a échoué" } }

$version = [Version][regex]::Match([IO.File]::ReadAllText("$src\Programme.cs"), 'AssemblyVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
if (Test-Path version.txt) {
  $publiee = [Version]([IO.File]::ReadAllLines("$projet\version.txt")[0] -replace 'version=', '')
  if ($version -le $publiee) { throw "La version $publiee est déjà publiée : monte le numéro dans Programme.cs et ajoute-la en haut de NOUVEAUTES.txt." }
}

# Une version qui ne se fabrique pas ici ne se fabriquera chez personne.
$essai = Join-Path $env:TEMP "chut-$version.exe"
& "$net\csc.exe" -nologo -codepage:65001 -optimize+ -target:winexe "-lib:$net\WPF" -r:UIAutomationClient.dll -r:UIAutomationTypes.dll -r:WindowsBase.dll -r:PresentationCore.dll -r:PresentationFramework.dll -r:System.Xaml.dll -r:System.IO.Compression.dll "-resource:$src\polices.resources,Chut.g.resources" "-out:$essai" "$src\*.cs"
if ($LASTEXITCODE) { throw 'Chut ne se fabrique pas : rien n''est publié.' }
Remove-Item $essai

[void](& "$PSScriptRoot\signer.ps1" -Projet $projet -Sortie $projet)
Git-Sur add -A
Git-Sur commit -q -m "Chut $version"
Git-Sur push -q origin HEAD:main
Write-Host "Chut $version est en ligne. Les Chut installés la prendront dans les prochaines heures."
