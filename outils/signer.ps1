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
$texte = (@("version=$version", "sha256=$empreinte") + $notes -join "`n") + "`n"

$utf8 = New-Object Text.UTF8Encoding $false
$cle = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes("$env:USERPROFILE\.chut\cle-publication.bin"), $null, 'CurrentUser')
$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider; $rsa.PersistKeyInCsp = $false; $rsa.FromXmlString([Text.Encoding]::UTF8.GetString($cle))
if (-not [IO.File]::ReadAllText("$sources\src\MiseAJour.cs").Contains($rsa.ToXmlString($false))) { throw 'La clé publique inscrite dans Chut ne correspond pas à la clé de signature.' }
$signature = [Convert]::ToBase64String($rsa.SignData($utf8.GetBytes($texte), 'SHA256'))
[IO.File]::WriteAllText("$Sortie\version.txt", $texte + "signature=$signature`n", $utf8)
Copy-Item $zip "$Sortie\Chut.zip" -Force
Write-Output $version
