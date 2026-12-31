# Opcoes: minimizado, segundo clique, fechar no X, idioma e iniciar com o Windows. Administrador, com o ThermoDeck fechado. Uns 60 s.
$projeto=Split-Path $PSScriptRoot -Parent; $o="$projeto\testes\teste-opcoes.txt"; $raiz='C:\ThermoDeck'; $exe="$raiz\ThermoDeck.exe"; $cfg="$raiz\config.txt"; $script:r=@()
if((Get-Process ThermoDeck -ErrorAction SilentlyContinue)){ 'programa aberto: teste nao iniciado' | Out-File $o -Encoding utf8; return }
$tarefa=try{ Export-ScheduledTask ThermoDeck -ErrorAction Stop }catch{} # se o usuario ja inicia com o Windows, a tarefa dele nao e tocada: pula essa parte e confere que ficou igual
function Confere($t,$b){ $script:r+="$(if($b){'ok    '}else{'FALHOU'}) $t" }
function Get-Plano{ (powercfg /qh SCHEME_CURRENT SUB_PROCESSOR PROCFREQMAX | Select-String '0x')[-2].ToString().Split(':')[-1].Trim() }
function Get-Painel{ ,@(Get-CimInstance Win32_Process -Filter "Name='ThermoDeck.exe'" | Where-Object { $_.CommandLine -notlike '*--guarda*' }) }
function Get-Janela{ $p=Get-Painel; if($p.Count){ (Get-Process -Id $p[0].ProcessId).MainWindowHandle -ne 0 }else{ $false } }
function Set-Config($idioma,$min,$band){ Set-Content $cfg (@('1','3000','0','80','60','0','200','200','2','3703','2','1','985','645','0')+@($idioma,$min,$band,'0','1','0')) }
function Fechar{ $e=$null; if([Threading.EventWaitHandle]::TryOpenExisting('ThermoDeckSair',[ref]$e)){ [void]$e.Set(); $e.Dispose() }; for($i=0;$i -lt 40 -and (Get-Process ThermoDeck -ErrorAction SilentlyContinue);$i++){ Start-Sleep -Milliseconds 250 } }
$guardado=if(Test-Path $cfg){ [IO.File]::ReadAllBytes($cfg) }; $antes=Get-Plano
$copia=Join-Path $env:TEMP 'ThermoDeck-registros'; if(Test-Path $copia){ Remove-Item $copia -Recurse -Force }; if(Test-Path "$raiz\registros"){ Copy-Item "$raiz\registros" $copia -Recurse }
try {
  Set-Config 'en' '1' '1'; Start-Process $exe; Start-Sleep 7
  Confere 'abriu minimizado, sem janela' ((Get-Painel).Count -eq 1 -and -not (Get-Janela)); Confere "aplicou o clock mesmo minimizado: $(Get-Plano)" ((Get-Plano) -eq '0x00000bb8')
  Start-Process $exe; Start-Sleep 3; Confere 'abrir de novo mostra o painel, sem duplicar' ((Get-Painel).Count -eq 1 -and (Get-Janela))
  [void](Get-Process -Id (Get-Painel)[0].ProcessId).CloseMainWindow(); Start-Sleep 2; Confere 'X deixa ligado ao lado do relogio' ((Get-Painel).Count -eq 1 -and -not (Get-Janela))
  $c=Get-Content (Get-ChildItem "$raiz\registros\medidas-*.csv" | Sort-Object LastWriteTime | Select-Object -Last 1).FullName -Encoding UTF8 -TotalCount 1; Confere 'planilha em ingles' ($c -like 'time;mode;*')
  Fechar; Confere 'saiu e devolveu o clock' ((Get-Painel).Count -eq 0 -and (Get-Plano) -eq $antes)
  Set-Config 'pt' '0' '0'; Start-Process $exe; Start-Sleep 6; Confere 'abriu com janela' (Get-Janela)
  [void](Get-Process -Id (Get-Painel)[0].ProcessId).CloseMainWindow(); Start-Sleep 4; Confere 'X fecha de verdade quando escolhido' (-not (Get-Process ThermoDeck -ErrorAction SilentlyContinue) -and (Get-Plano) -eq $antes)
  if(-not $tarefa){ Set-Config 'pt' '1' '1'; Start-Process $exe '--ligar-inicio' -Wait; $t=Get-ScheduledTask ThermoDeck -ErrorAction SilentlyContinue
  Confere "tarefa criada: $($t.Principal.RunLevel), bateria $(-not $t.Settings.DisallowStartIfOnBatteries), prazo $($t.Settings.ExecutionTimeLimit), $($t.Actions[0].Execute) $($t.Actions[0].Arguments)" ($t -and $t.Actions[0].Execute -eq $exe)
  Start-ScheduledTask ThermoDeck; Start-Sleep 8; Confere "a tarefa abriu o programa minimizado, clock $(Get-Plano)" ((Get-Painel).Count -eq 1 -and -not (Get-Janela) -and (Get-Plano) -eq '0x00000bb8')
  Fechar; Start-Process $exe '--desligar-inicio' -Wait; Confere 'tarefa removida' (-not (Get-ScheduledTask ThermoDeck -ErrorAction SilentlyContinue)); Confere 'clock como antes' ((Get-Plano) -eq $antes) }
} catch { $script:r+="ERRO $_" }
# os registros do usuario voltam como estavam
if((Test-Path $copia) -and -not (Get-Process ThermoDeck -ErrorAction SilentlyContinue)){ Remove-Item "$raiz\registros\*" -Force; Copy-Item "$copia\*" "$raiz\registros"; Remove-Item $copia -Recurse -Force }
if($guardado){ [IO.File]::WriteAllBytes($cfg,$guardado) }
if($tarefa){ Confere 'tarefa do usuario intacta (parte do inicio com o Windows pulada)' ((Export-ScheduledTask ThermoDeck) -eq $tarefa) }
$script:r | Out-File $o -Encoding utf8
