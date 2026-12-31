# Teste no notebook de verdade. Rodar como administrador, sem jogo aberto: os coolers aceleram por cerca de 1 minuto.
# -Generico desliga a parte da Acer e da NVIDIA e imita um notebook comum (video integrado Intel). Resultado em testes\generico.
param([switch]$Generico)
$raiz='C:\ThermoDeck'; $saida=Join-Path (Split-Path $PSScriptRoot -Parent) 'testes'; if($Generico){ $saida="$saida\generico"; New-Item -ItemType Directory -Force $saida | Out-Null }; $o="$saida\teste-queda.txt"; $exe="$raiz\ThermoDeck.exe"
if(Get-Process ThermoDeck,VALORANT-Win64-Shipping -ErrorAction SilentlyContinue){ 'programa ou jogo aberto: teste nao iniciado' | Out-File $o -Encoding utf8; return }
function Get-Estado($n){ $g=Get-CimInstance -Namespace root\wmi -ClassName AcerGamingFunction | Select-Object -First 1
 $b=(Invoke-CimMethod -InputObject $g -MethodName GetGamingFanBehavior -Arguments @{gmInput=[uint32]9}).gmOutput
 $t=(powercfg /qh SCHEME_CURRENT SUB_PROCESSOR PERFBOOSTMODE | Select-String '0x')[-2].ToString().Split(':')[-1].Trim()
 $f=(powercfg /qh SCHEME_CURRENT SUB_PROCESSOR PROCFREQMAX | Select-String '0x')[-2].ToString().Split(':')[-1].Trim()
 "$n | ventoinha 0x$('{0:X}' -f $b) | turbo $t | freq $f | estado.txt $(Test-Path "$raiz\estado.txt")" | Out-File $o -Append -Encoding utf8 }
Remove-Item $o -ErrorAction SilentlyContinue
$cfg="$raiz\config.txt"; $guardado=$null; if(Test-Path $cfg){ $guardado=[IO.File]::ReadAllBytes($cfg) }
Get-Estado 'antes de tudo'
$p=Start-Process $exe $(if($Generico){'--teste-generico'}else{'--teste'}) -PassThru; if(-not $p.WaitForExit(100000)){ 'teste travou' | Out-File $o -Append -Encoding utf8; $p.Kill() }
Get-Estado 'depois do teste'
if(-not $Generico){
Set-Content "$raiz\config.txt" '2','4000','2','80','60'
$p=Start-Process $exe -PassThru; for($i=0;$i -lt 40 -and -not (Test-Path "$raiz\estado.txt");$i++){ Start-Sleep -Milliseconds 500 }; Start-Sleep 4; Get-Estado 'aberto com 4,0 GHz e 60%'
$p.Kill(); Start-Sleep 4; Get-Estado 'morto a forca'
}
if($guardado){ [IO.File]::WriteAllBytes($cfg,$guardado) }else{ Remove-Item $cfg -ErrorAction SilentlyContinue }
if(Test-Path "$raiz\testes"){ Get-ChildItem "$raiz\testes" -File | Copy-Item -Destination $saida -Force; Remove-Item "$raiz\testes" -Recurse -Force }
'fim' | Out-File $o -Append -Encoding utf8