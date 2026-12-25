# Fabrique le zip et l'annonce signée d'une version, dans le dossier demandé. Ne publie rien.
param([Parameter(Mandatory)][string]$Projet, [Parameter(Mandatory)][string]$Sortie)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security, System.IO.Compression
$sources = Join-Path $Projet 'Chut'
$version = [regex]::Match([IO.File]::ReadAllText("$sources\src\Programme.cs"), 'AssemblyVersion\("(\d+\.\d+\.\d+)').Groups[1].Value
if (-not $version) { throw 'Version introuvable dans Programme.cs' }
[void](New-Item -ItemType Directory -Force "$Sortie\versions")

# Des barres / dans les noms : Compress-Archive met des \, que d'autres outils lisent mal.
$zip = "$Sortie\versions\Chut-$version.zip"
$flux = [IO.File]::Create($zip); $archive = New-Object IO.Compression.ZipArchive $flux, 'Create'
$fichiers = @('Installer.cmd', 'Desinstaller.cmd', 'LISEZ-MOI.txt', 'LICENCE.txt') + (Get-ChildItem "$sources\src" -File | Sort-Object Name | ForEach-Object { "src\$($_.Name)" })
foreach ($f in $fichiers) {
  $e = $archive.CreateEntry('Chut/' + $f.Replace('\', '/'), 'Optimal').Open(); $o = [IO.File]::ReadAllBytes("$sources\$f"); $e.Write($o, 0, $o.Length); $e.Dispose()
}
$archive.Dispose(); $flux.Dispose()

# NOUVEAUTES.txt : une ligne par nouveauté, la version la plus récente en haut, séparées par une ligne vide.
$notes = @(); $lignes = [IO.File]::ReadAllLines("$Projet\NOUVEAUTES.txt")
if ($lignes[0].Trim() -ne $version) { throw "NOUVEAUTES.txt doit commencer par $version" }
foreach ($l in $lignes[1..($lignes.Length - 1)]) { if (-not $l.Trim()) { break }; $notes += "note=$($l.Trim())" }
$empreinte = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower()
$lien = [regex]::Match([IO.File]::ReadAllText("$sources\src\Accueil.cs"), 'Invitation = "(https://discord\.gg/[A-Za-z0-9-]+)"').Groups[1].Value
if (-not $lien) { throw 'Lien Discord introuvable dans Accueil.cs' }
$texte = (@("version=$version", "sha256=$empreinte", "discord=$lien") + $notes -join "`n") + "`n"

. "$PSScriptRoot\annonce.ps1"
Signer-Annonce $texte "$sources\src\MiseAJour.cs" "$Sortie\version.txt"
Copy-Item $zip "$Sortie\Chut.zip" -Force

# L'installateur : le même programme, renommé. C'est ce nom qui lui dit de s'installer.
$net = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"; $s = "$sources\src"
& "$net\csc.exe" -nologo -codepage:65001 -optimize+ -target:winexe "-lib:$net\WPF" -r:UIAutomationClient.dll -r:UIAutomationTypes.dll -r:WindowsBase.dll -r:PresentationCore.dll -r:PresentationFramework.dll -r:System.Xaml.dll -r:System.IO.Compression.dll "-resource:$s\polices.resources,Chut.g.resources" "-win32icon:$s\chut.ico" "-win32manifest:$s\chut.manifest" "-out:$Sortie\Chut.exe" "$s\*.cs" | Out-Host
if ($LASTEXITCODE) { throw "L'installateur ne se fabrique pas." }
Move-Item "$Sortie\Chut.exe" "$Sortie\Installer-Chut.exe" -Force
Write-Output $version
