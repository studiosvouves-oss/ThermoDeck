# Animacao do painel: gasta com o painel em uso, congela com outra janela na frente e volta depois. Administrador, com o ThermoDeck fechado. Uns 40 s.
$td='C:\ThermoDeck'; $o=Join-Path (Split-Path $PSScriptRoot -Parent) 'testes\teste-animacao.txt'; $t=Join-Path $env:TEMP 'ThermoDeck-anima'; $r=@()
if(Get-Process ThermoDeck,VALORANT-Win64-Shipping -ErrorAction SilentlyContinue){ 'programa ou jogo aberto: teste nao iniciado' | Out-File $o -Encoding utf8; return }
New-Item -ItemType Directory -Force "$t\guarda" | Out-Null; $c=$PSScriptRoot; $x="$t\Janela.exe"
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 "/out:$x" /r:System.Management.dll "$c\Lingua.cs" "$c\Consumo.cs" "$c\Maquina.cs" "$c\Amd.cs" "$c\Modos.cs" "$c\Quadros.cs" "$c\Hardware.cs" "$c\TesteFps.cs" | Where-Object { $_ -match 'error' } | ForEach-Object { $r+=$_ }
Add-Type -Namespace W -Name A -MemberDefinition '[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(System.IntPtr h, out int p);'
function Get-Frente{ $q=0; [void][W.A]::GetWindowThreadProcessId([W.A]::GetForegroundWindow(),[ref]$q); (Get-Process -Id $q -ErrorAction SilentlyContinue).Name }
function Mede($n){ $a=$d.TotalProcessorTime.TotalMilliseconds; $f=Get-Frente; Start-Sleep 6; $d.Refresh(); $v=[math]::Round(($d.TotalProcessorTime.TotalMilliseconds-$a)/60,1); $script:r+="$($n.PadRight(28)) $v% de um nucleo | na frente: $f, $(Get-Frente)"; $v }
$hoje=(Get-Date).ToString('yyyy-MM-dd'); foreach($f in "$td\config.txt","$td\registros\medidas-$hoje.csv","$td\registros\avisos-$hoje.txt"){ if(Test-Path $f){ Copy-Item $f "$t\guarda" -Force } }
try{
  Set-Content "$td\config.txt" '0','2300','0','80','60','0','1302','26','1','3959','0','0','985','645','0','pt','0','1','0','1','0','1'
  $d=Start-Process "$td\ThermoDeck.exe" -PassThru; Start-Sleep 9; $u=Mede 'painel em uso'
  $j=Start-Process $x "desenha dx 10 `"$t\j.txt`" 0 frente" -PassThru; Start-Sleep 2; $p=Mede 'outra janela na frente'; [void]$j.WaitForExit(15000); Start-Sleep 1
  Start-Process "$td\ThermoDeck.exe" -Wait; Start-Sleep 2; $v=Mede 'painel de volta'
  $r+="$(if($p -lt $u/3){'ok    '}else{'FALHOU'}) congela fora de uso"; $r+="$(if($v -gt $u/2){'ok    '}else{'FALHOU'}) volta a girar"
  $e=[Threading.EventWaitHandle]::OpenExisting('ThermoDeckSair'); [void]$e.Set(); $e.Dispose(); for($i=0;$i -lt 40 -and (Get-Process ThermoDeck -ErrorAction SilentlyContinue);$i++){ Start-Sleep -Milliseconds 250 }
}catch{ $r+="ERRO $_" }finally{ Get-ChildItem "$t\guarda" -File | ForEach-Object { Copy-Item $_.FullName $(if($_.Name -eq 'config.txt'){$td}else{"$td\registros"}) -Force } }
$r+="aberto no fim: $([bool](Get-Process ThermoDeck -ErrorAction SilentlyContinue)) | erros.txt: $(Test-Path "$td\erros.txt")"; $r | Out-File $o -Encoding utf8
