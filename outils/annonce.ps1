# Signe le texte d'une annonce et l'écrit. Partagé par signer.ps1 et lien.ps1.
function Signer-Annonce([string]$Texte, [string]$SourceCle, [string]$Fichier) {
  Add-Type -AssemblyName System.Security
  $utf8 = New-Object Text.UTF8Encoding $false
  $cle = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes("$env:USERPROFILE\.chut\cle-publication.bin"), $null, 'CurrentUser')
  $rsa = New-Object Security.Cryptography.RSACryptoServiceProvider; $rsa.PersistKeyInCsp = $false; $rsa.FromXmlString([Text.Encoding]::UTF8.GetString($cle))
  if (-not [IO.File]::ReadAllText($SourceCle).Contains($rsa.ToXmlString($false))) { throw 'La clé publique inscrite dans Chut ne correspond pas à la clé de signature.' }
  $signature = [Convert]::ToBase64String($rsa.SignData($utf8.GetBytes($Texte), 'SHA256'))
  [IO.File]::WriteAllText($Fichier, $Texte + "signature=$signature`n", $utf8)
}
