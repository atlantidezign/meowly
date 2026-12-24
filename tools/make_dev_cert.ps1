<#
Meowly - crea un certificato di firma codice AUTOFIRMATO per lo sviluppo.

Uso (PowerShell, dalla cartella del progetto):
  powershell -ExecutionPolicy Bypass -File tools\make_dev_cert.ps1
  powershell -ExecutionPolicy Bypass -File tools\make_dev_cert.ps1 -Save    # scrive anche tools\sign.local.txt
  (come amministratore)  ... -Trust                                         # lo rende attendibile su questo PC

Cosa fa:
  - crea (o riusa, se esiste gia') il certificato "CN=Meowly Dev" in CurrentUser\My, valido 3 anni;
  - stampa l'impronta (thumbprint);
  - con -Save la scrive in tools\sign.local.txt (file ignorato da git), letto da "publish.cmd sign";
    in alternativa imposta la variabile d'ambiente:  setx MEOWLY_SIGN_THUMBPRINT <impronta>
  - con -Trust (richiede amministratore) lo importa in "Autorita' di certificazione radice attendibili"
    e "Editori attendibili" del computer.

Rendere attendibile a mano (se non usi -Trust), come amministratore:
  1. certmgr.msc  ->  Personale -> Certificati  ->  "Meowly Dev"  ->  tasto destro -> Tutte le attivita' -> Esporta
     (senza chiave privata, formato .cer)
  2. apri certlm.msc (come amministratore)
  3. importa il .cer in  "Autorita' di certificazione radice attendibili"  E in  "Editori attendibili"
Il certificato autofirmato vale solo sui PC dove lo si rende attendibile: su altri PC (e per SmartScreen)
l'exe risulta comunque "editore sconosciuto". Per la distribuzione serve un certificato vero (vedi docs/TODO.md).
#>
param(
  [switch]$Save,
  [switch]$Trust
)

$ErrorActionPreference = 'Stop'
$subject = 'CN=Meowly Dev'

$cert = Get-ChildItem Cert:\CurrentUser\My |
  Where-Object { $_.Subject -eq $subject -and $_.NotAfter -gt (Get-Date) -and $_.HasPrivateKey } |
  Sort-Object NotAfter -Descending | Select-Object -First 1

if ($cert) {
  Write-Host "Certificato esistente riusato: $($cert.Subject), scade il $($cert.NotAfter.ToString('dd/MM/yyyy'))"
} else {
  $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subject `
    -KeyAlgorithm RSA -KeyLength 3072 -HashAlgorithm SHA256 -KeyUsage DigitalSignature `
    -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(3)
  Write-Host "Certificato creato: $($cert.Subject), scade il $($cert.NotAfter.ToString('dd/MM/yyyy'))"
}

$thumb = $cert.Thumbprint
Write-Host ""
Write-Host "Impronta (thumbprint):  $thumb"
Write-Host ""

if ($Save) {
  $file = Join-Path $PSScriptRoot 'sign.local.txt'
  Set-Content -Path $file -Value $thumb -Encoding ASCII
  Write-Host "Scritta in $file (ignorato da git)."
} else {
  Write-Host "Per usarla con publish.cmd:"
  Write-Host "  setx MEOWLY_SIGN_THUMBPRINT $thumb      (poi riapri il terminale)"
  Write-Host "oppure rilancia questo script con -Save."
}

if ($Trust) {
  $admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)
  if (-not $admin) {
    Write-Warning "-Trust richiede un PowerShell avviato come amministratore: certificato NON reso attendibile."
  } else {
    $cer = Join-Path $env:TEMP 'meowly_dev.cer'
    Export-Certificate -Cert $cert -FilePath $cer | Out-Null
    Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
    Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\TrustedPublisher | Out-Null
    Remove-Item $cer -ErrorAction SilentlyContinue
    Write-Host "Reso attendibile su questo PC (Radice attendibile + Editori attendibili)."
  }
} else {
  Write-Host ""
  Write-Host "Perche' la firma risulti valida su questo PC il certificato va reso attendibile:"
  Write-Host "  - come amministratore rilancia con -Trust, oppure"
  Write-Host "  - a mano con certmgr/certlm (istruzioni nell'intestazione di questo file)."
}
