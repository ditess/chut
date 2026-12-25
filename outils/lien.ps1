# Change le lien Discord de tous les Chut installés (4.4.1 et plus), sans nouvelle version. N'envoie rien : il reste à pousser version.txt.
param([Parameter(Mandatory)][ValidatePattern('^https://discord\.gg/[A-Za-z0-9-]{2,64}$')][string]$Lien, [string]$Projet = (Split-Path $PSScriptRoot))
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\annonce.ps1"
$fichier = Join-Path $Projet 'version.txt'; $accueil = Join-Path $Projet 'Chut\src\Accueil.cs'; $utf8 = New-Object Text.UTF8Encoding $false
$texte = [IO.File]::ReadAllText($fichier) -replace "`r", ''
$texte = $texte.Substring(0, $texte.LastIndexOf("`nsignature=") + 1)
if ($texte -notmatch '(?m)^discord=') { throw "version.txt n'a pas de ligne discord= : publie d'abord la 4.4.1." }
Signer-Annonce ($texte -replace '(?m)^discord=.*$', "discord=$Lien") (Join-Path $Projet 'Chut\src\MiseAJour.cs') $fichier
# Et dans les sources, pour la prochaine version.
[IO.File]::WriteAllText($accueil, ([IO.File]::ReadAllText($accueil) -replace '(Invitation = ")https://discord\.gg/[A-Za-z0-9-]+', "`${1}$Lien"), $utf8)
Write-Output "Lien changé : $Lien. Reste à envoyer version.txt sur GitHub."
