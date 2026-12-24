# Crée la clé qui signe les mises à jour, une seule fois. Elle est chiffrée par Windows : seul ce compte, sur ce PC, peut la lire.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security
$dossier = Join-Path $env:USERPROFILE '.chut'; $fichier = Join-Path $dossier 'cle-publication.bin'
if (Test-Path $fichier) { Write-Output "Une clé existe déjà : rien n'est changé." }
else {
  [void](New-Item -ItemType Directory -Force $dossier)
  $rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider 3072; $rsa.PersistKeyInCsp = $false
  $brut = [Text.Encoding]::UTF8.GetBytes($rsa.ToXmlString($true))
  [IO.File]::WriteAllBytes($fichier, [Security.Cryptography.ProtectedData]::Protect($brut, $null, 'CurrentUser'))
  [IO.File]::WriteAllText((Join-Path $dossier 'cle-publique.xml'), $rsa.ToXmlString($false))
  Write-Output 'Clé créée.'
}
