# Modo leve: jogo imitado em tela cheia, engasgos, dados na tela, planilha, clock e atalho. Administrador, com o ThermoDeck fechado. Uns 75 s.
$td='C:\ThermoDeck'; $o=Join-Path (Split-Path $PSScriptRoot -Parent) 'testes\teste-leve.txt'; $t=Join-Path $env:TEMP 'ThermoDeck-leve'; $x="$t\Peso.exe"; $r=@()
if(Get-Process ThermoDeck,VALORANT-Win64-Shipping -ErrorAction SilentlyContinue){ 'programa ou jogo aberto: teste nao iniciado' | Out-File $o -Encoding utf8; return }
New-Item -ItemType Directory -Force "$t\guarda" | Out-Null; $c=$PSScriptRoot
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /optimize "/out:$x" /r:System.Management.dll "$c\Lingua.cs" "$c\Consumo.cs" "$c\Maquina.cs" "$c\Amd.cs" "$c\Modos.cs" "$c\Quadros.cs" "$c\Hardware.cs" "$c\TestePeso.cs" | Where-Object { $_ -match 'error' } | ForEach-Object { $r+=$_ }
Add-Type -Namespace W -Name J -MemberDefinition '
public delegate bool C(System.IntPtr h, System.IntPtr l); [DllImport("user32.dll")] public static extern bool EnumWindows(C c, System.IntPtr l); [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(System.IntPtr h, out int p);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(System.IntPtr h); [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowTextW(System.IntPtr h, System.Text.StringBuilder s, int n); [DllImport("user32.dll")] public static extern bool PostMessageW(System.IntPtr h, uint m, System.IntPtr w, System.IntPtr l);
public static int Varre(int pid, bool atalho) { int v = 0; EnumWindows(delegate(System.IntPtr h, System.IntPtr l) { int p; GetWindowThreadProcessId(h, out p); if (p == pid) { var s = new System.Text.StringBuilder(64); GetWindowTextW(h, s, 64); if (s.ToString() == "ThermoDeck") { if (IsWindowVisible(h)) v++; if (atalho) PostMessageW(h, 0x312, (System.IntPtr)7, System.IntPtr.Zero); } } return true; }, System.IntPtr.Zero); return v; }'
$hoje=(Get-Date).ToString('yyyy-MM-dd'); $csv="$td\registros\medidas-$hoje.csv"; $av="$td\registros\avisos-$hoje.txt"
foreach($f in "$td\config.txt",$csv,$av){ if(Test-Path $f){ Copy-Item $f "$t\guarda" -Force } }
function Get-Linhas{ if(Test-Path $csv){ @(Get-Content $csv).Count }else{ 0 } }
function Get-Clock{ (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes\381b4222-f694-41f0-9685-ff5bb260df2e\54533251-82be-4824-96c1-47b60b740d00\75b0ae3f-bce0-45a7-8c89-c9611c25e100' -ErrorAction SilentlyContinue).ACSettingIndex }
function Confere($n,$ok){ $script:r+="$(if($ok){'ok    '}else{'FALHOU'}) $n" }
function Start-Jogo($s){ Start-Process $x "jogo `"$t\jogo.txt`" $s" -PassThru }
function Open-Deck($leve){ Set-Content "$td\config.txt" '1','3200','0','80','60','1','1302','26','1','3959','0','0','985','645','0','pt','1','1','0','1','0',$leve; $p=Start-Process "$td\ThermoDeck.exe" '--inicio' -PassThru; Start-Sleep 7; $p }
function Close-Deck{ $e=[Threading.EventWaitHandle]::OpenExisting('ThermoDeckSair'); [void]$e.Set(); $e.Dispose(); for($i=0;$i -lt 40 -and (Get-Process ThermoDeck -ErrorAction SilentlyContinue);$i++){ Start-Sleep -Milliseconds 250 } }
try{
  $j=Start-Jogo 10; [void]$j.WaitForExit(20000); $r+="fechado:          $(Get-Content "$t\jogo.txt" -Encoding UTF8)"
  $d=Open-Deck 1; Confere 'dados na tela antes do jogo' ([W.J]::Varre($d.Id,$false) -eq 1)
  $j=Start-Jogo 15; Start-Sleep 5; Confere 'dados somem no jogo' ([W.J]::Varre($d.Id,$false) -eq 0); $a=Get-Linhas; $cpu=$d.TotalProcessorTime.TotalMilliseconds; Start-Sleep 9; $d.Refresh()
  Confere 'planilha pausada no jogo' ((Get-Linhas) -eq $a); Confere "clock do modo continua valendo ($(Get-Clock))" ((Get-Clock) -eq 3200); $r+="       processador gasto pelo programa em 9 s: $([int]($d.TotalProcessorTime.TotalMilliseconds-$cpu)) ms"
  [void]$j.WaitForExit(20000); $r+="modo leve:        $(Get-Content "$t\jogo.txt" -Encoding UTF8)"; Start-Sleep 3; Confere 'dados voltam depois do jogo' ([W.J]::Varre($d.Id,$false) -eq 1); Confere 'aviso do modo leve anotado' ([bool](Get-Content $av -Encoding UTF8 -Tail 3 | Select-String 'modo leve ligado'))
  $j=Start-Jogo 13; Start-Sleep 4; $a=Get-Linhas; [void][W.J]::Varre($d.Id,$true); Start-Sleep 7; Confere 'atalho mostra os dados no jogo' ([W.J]::Varre($d.Id,$false) -eq 1); Confere 'FPS medido depois do atalho' ([bool](Get-Content $csv -Encoding UTF8 -Tail 1 | Select-String ';Peso;')); [void][W.J]::Varre($d.Id,$true); Start-Sleep 1; Confere 'atalho esconde de novo' ([W.J]::Varre($d.Id,$false) -eq 0); [void]$j.WaitForExit(20000); Close-Deck
  $d=Open-Deck 0; $j=Start-Jogo 12; Start-Sleep 5; Confere 'com o modo leve desligado os dados ficam' ([W.J]::Varre($d.Id,$false) -eq 1); [void]$j.WaitForExit(20000); $r+="leve desligado:   $(Get-Content "$t\jogo.txt" -Encoding UTF8)"; Close-Deck
}catch{ $r+="ERRO $_" }finally{ Get-ChildItem "$t\guarda" -File | ForEach-Object { Copy-Item $_.FullName $(if($_.Name -eq 'config.txt'){$td}else{"$td\registros"}) -Force } }
Confere 'nada aberto no fim' (-not (Get-Process ThermoDeck -ErrorAction SilentlyContinue)); $r+="clock no fim: $(Get-Clock) | erros.txt: $(Test-Path "$td\erros.txt")"; $r | Out-File $o -Encoding utf8
