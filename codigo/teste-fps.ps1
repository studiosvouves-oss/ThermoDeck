# Prova do FPS. Rodar como administrador, com o ThermoDeck fechado. Leva uns 35 segundos.
# 1) cinco janelas com ritmo conhecido (DirectX e OpenGL) contra o medidor; 2) o programa inteiro medindo uma janela a 144 e gravando no registro.
# -SoPrograma pula a parte 1. O teste anota qual programa estava na frente: o ThermoDeck mede o da frente.
param([switch]$SoPrograma)
$raiz='C:\ThermoDeck'; $saida=Join-Path (Split-Path $PSScriptRoot -Parent) 'testes\teste-fps.txt'; $t=Join-Path $env:TEMP 'ThermoDeck-fps'
if(Get-Process ThermoDeck,VALORANT-Win64-Shipping -ErrorAction SilentlyContinue){ 'programa ou jogo aberto: teste nao iniciado' | Out-File $saida -Encoding utf8; return }
New-Item -ItemType Directory -Force $t | Out-Null; Get-ChildItem $t -Filter *.txt | Remove-Item
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 "/out:$t\TesteFps.exe" /r:System.Management.dll "$PSScriptRoot\Consumo.cs" "$PSScriptRoot\Maquina.cs" "$PSScriptRoot\Amd.cs" "$PSScriptRoot\Modos.cs" "$PSScriptRoot\Quadros.cs" "$PSScriptRoot\Hardware.cs" "$PSScriptRoot\TesteFps.cs"
$r=@(); if(-not $SoPrograma){
$p=Start-Process "$t\TesteFps.exe" 'mede' -PassThru -WindowStyle Hidden; if(-not $p.WaitForExit(40000)){ $p.Kill() }; $r=@(Get-Content "$t\saida.txt" -Encoding UTF8) }
Add-Type -Namespace W -Name F -MemberDefinition '[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(System.IntPtr h, out int p);'
function Get-Frente{ $q=0; [void][W.F]::GetWindowThreadProcessId([W.F]::GetForegroundWindow(),[ref]$q); (Get-Process -Id $q -ErrorAction SilentlyContinue).Name }
$cfg="$raiz\config.txt"; $antes=$null; if(Test-Path $cfg){ $antes=[IO.File]::ReadAllBytes($cfg) }
Set-Content $cfg '0','2300','0','80','60','2','200','200','2','8191','1','1','985','645'
$m=Get-Date; $td=Start-Process "$raiz\ThermoDeck.exe" -PassThru; for($i=0;$i -lt 60 -and -not $td.MainWindowHandle.ToInt64();$i++){ Start-Sleep -Milliseconds 250; $td.Refresh() }; Start-Sleep 2
$j=Start-Process "$t\TesteFps.exe" "desenha dx 144 `"$t\real-programa.txt`" 1 frente" -PassThru; Start-Sleep 5; $f1=Get-Frente; Start-Sleep 4; $f2=Get-Frente; Start-Sleep 4
$csv=Import-Csv "$raiz\registros\medidas-$($m.ToString('yyyy-MM-dd')).csv" -Delimiter ';' -Encoding UTF8 | Where-Object { $_.hora -ge $m.ToString('HH:mm:ss') }
$r+="programa inteiro, janela a 144 (na frente: $f1, $f2):"; foreach($x in $csv){ $r+="  $($x.hora) fps '$($x.fps)' 1% baixo '$($x.'fps 1% baixo')' programa '$($x.programa)' memoria da placa $($x.'memória da placa GB')" }; $r+="real: $(Get-Content "$t\real-programa.txt" -ErrorAction SilentlyContinue)"
$td.Kill(); Start-Sleep 3; $r+="sessao de fps esquecida depois de encerrar a forca: $([bool](logman query -ets | Select-String ThermoDeck))"; $r+="estado.txt: $(Test-Path "$raiz\estado.txt")"
if($antes){ [IO.File]::WriteAllBytes($cfg,$antes) }else{ Remove-Item $cfg }
$r | Out-File $saida -Encoding utf8
