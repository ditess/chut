# Fabrique le paquet du Microsoft Store : Chut-Store.msix. Il n'a pas besoin de certificat, le Store le signe lui-même.
param([Parameter(Mandatory)][string]$Sortie)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$projet = Split-Path $PSScriptRoot; $src = "$projet\Chut\src"
$net = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319"; $csc = "$net\csc.exe"
$kit = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object { [Version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $kit) { throw 'Le SDK de Windows est introuvable.' }
$kit = $kit.DirectoryName
function Lancer { $outil, $reste = $args; $dit = & $outil @reste; if ($LASTEXITCODE) { $dit | Out-Host; throw "$(Split-Path $outil -Leaf) a échoué" } }

$paquet = "$Sortie\paquet"; if (Test-Path $paquet) { Remove-Item $paquet -Recurse -Force }
[void](New-Item -ItemType Directory -Force "$paquet\Icones", "$Sortie\fiche")
$biblio = @("-lib:$net\WPF") + ('UIAutomationClient', 'UIAutomationTypes', 'WindowsBase', 'PresentationCore', 'PresentationFramework', 'System.Xaml' | ForEach-Object { "-r:$_.dll" })
# Sans l'installateur ni les mises à jour : Store.cs les remplace.
$fichiers = @(Get-ChildItem "$src\*.cs" | Where-Object { $_.Name -notin 'MiseAJour.cs', 'Installation.cs', 'FenetreInstallation.cs' } | ForEach-Object FullName) + "$PSScriptRoot\Store.cs"
Lancer $csc -nologo '-codepage:65001' '-optimize+' '-define:STORE' '-target:winexe' $biblio "-win32icon:$src\chut.ico" "-win32manifest:$src\chut.manifest" "-resource:$src\polices.resources,Chut.g.resources" "-out:$paquet\Chut.exe" $fichiers
Lancer $csc -nologo '-codepage:65001' '-optimize+' '-target:winexe' "-win32icon:$src\chut.ico" "-win32manifest:$src\chut.manifest" "-out:$paquet\Demarrage.exe" "$PSScriptRoot\Demarrage.cs"
Lancer $csc -nologo '-codepage:65001' '-define:STORE' '-main:Chut.FabriqueStore' $biblio "-resource:$src\polices.resources,FabriqueStore.g.resources" "-out:$Sortie\FabriqueStore.exe" $fichiers "$PSScriptRoot\FabriqueStore.cs"
Lancer "$Sortie\FabriqueStore.exe" "$paquet\Icones" "$Sortie\fiche"
Remove-Item "$Sortie\FabriqueStore.exe"
Copy-Item "$projet\Chut\LICENCE.txt", "$src\OFL-Montserrat.txt" $paquet

$identite = @{}
$fiche = if (Test-Path "$PSScriptRoot\identite.local.txt") { "$PSScriptRoot\identite.local.txt" } else { "$PSScriptRoot\identite.txt" } # la vraie reste sur le PC de l'auteur
foreach ($l in [IO.File]::ReadAllLines($fiche)) { if ($l -match '^(\w+)=(.+)$') { $identite[$Matches[1]] = [Security.SecurityElement]::Escape($Matches[2].Trim()) } }
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo("$paquet\Chut.exe").FileVersion
$manifeste = [IO.File]::ReadAllText("$PSScriptRoot\AppxManifest.modele.xml").Replace('{NOM}', $identite.nom).Replace('{EDITEUR}', $identite.editeur).Replace('{EDITEUR_AFFICHE}', $identite.editeur_affiche).Replace('{TITRE}', $identite.titre).Replace('{VERSION}', $version)
[IO.File]::WriteAllText("$paquet\AppxManifest.xml", $manifeste, (New-Object Text.UTF8Encoding $false))

Lancer "$kit\makepri.exe" createconfig /cf "$Sortie\priconfig.xml" /dq fr-FR /o
# Un seul fichier de ressources : sinon les icônes par échelle attendraient des paquets séparés.
$config = [xml](Get-Content "$Sortie\priconfig.xml" -Raw); $a = $config.resources.SelectSingleNode('packaging'); if ($a) { [void]$config.resources.RemoveChild($a) }; $config.Save("$Sortie\priconfig.xml")
Lancer "$kit\makepri.exe" new /pr $paquet /cf "$Sortie\priconfig.xml" /of "$paquet\resources.pri" /mn "$paquet\AppxManifest.xml" /o
Remove-Item "$Sortie\priconfig.xml"
Lancer "$kit\makeappx.exe" pack /d $paquet /p "$Sortie\Chut-Store.msix" /o
Write-Output "Chut-Store.msix, version $version"
if ($identite.editeur -match '0{8}-') { Write-Output "Attention : identité d'essai. Remplis identite.txt avant de l'envoyer au Store." }
