# Instala numa pasta de teste, abre, atualiza com o programa aberto, remove e confere que nada sobrou. Administrador, com o ThermoDeck fechado. Uns 40 s.
$projeto=Split-Path $PSScriptRoot -Parent; $o="$projeto\testes\teste-instalador.txt"; $r=@()
$inst=(Get-ChildItem "$projeto\instalador\ThermoDeck-Instalador-*.exe" | Sort-Object LastWriteTime | Select-Object -Last 1).FullName
$d="$env:ProgramFiles\ThermoDeck"; $k='HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ThermoDeck'; $mesa="$env:PUBLIC\Desktop\ThermoDeck.lnk"; $menu="$env:ProgramData\Microsoft\Windows\Start Menu\Programs\ThermoDeck.lnk"
if((Get-Process ThermoDeck -ErrorAction SilentlyContinue) -or (Test-Path $d) -or (Test-Path $k)){ 'programa aberto ou ja instalado: teste nao iniciado' | Out-File $o -Encoding utf8; return }
$tarefa=try{ Export-ScheduledTask ThermoDeck -ErrorAction Stop }catch{} # se o usuario ja inicia com o Windows, a tarefa dele nao e tocada: pula essa parte e confere que ficou igual
function Get-Plano{ $n=@(); foreach($x in 'PERFBOOSTMODE','PROCFREQMAX','PROCFREQMAX1'){ $l=powercfg /qh SCHEME_CURRENT SUB_PROCESSOR $x | Select-String '0x'; if($l){ $n+="$x "+$l[-2].ToString().Split(':')[-1].Trim() } }; $n -join ', ' }
function Confere($t,$b){ $script:r+="$(if($b){'ok    '}else{'FALHOU'}) $t" }
$antes=Get-Plano; $r+="plano antes: $antes"
$p=Start-Process $inst '/silencioso' -PassThru -Wait; Confere "instalou (codigo $($p.ExitCode))" ($p.ExitCode -eq 0)
Confere 'arquivos na pasta' ((Test-Path "$d\ThermoDeck.exe") -and (Test-Path "$d\Desinstalar.exe")); Confere 'atalhos' ((Test-Path $mesa) -and (Test-Path $menu)); $q=Get-ItemProperty $k; Confere "aparece em Aplicativos: $($q.DisplayName) $($q.DisplayVersion)" ($q.UninstallString -like '*Desinstalar.exe*')
Start-Process "$d\ThermoDeck.exe"; Start-Sleep 7; $n=@(Get-Process ThermoDeck).Count; Confere "abriu ($n processos)" ($n -eq 2); $dur=Get-Plano; $r+="plano com ele aberto: $dur"; Confere 'clock limitado no primeiro uso' ($dur -ne $antes)
$cfg=Get-Content "$d\config.txt" -Raw
$p=Start-Process $inst '/silencioso' -PassThru -Wait; Confere "atualizou com ele aberto (codigo $($p.ExitCode))" ($p.ExitCode -eq 0); Confere 'fechou sozinho antes' (-not (Get-Process ThermoDeck -ErrorAction SilentlyContinue)); Confere 'devolveu o clock' ((Get-Plano) -eq $antes); Confere 'manteve a configuracao' ($cfg -and (Get-Content "$d\config.txt" -Raw) -eq $cfg)
Start-Process "$d\ThermoDeck.exe"; Start-Sleep 6
if(-not $tarefa){ Start-Process "$d\ThermoDeck.exe" '--ligar-inicio' -Wait; Confere 'inicia com o Windows ligado' ([bool](Get-ScheduledTask ThermoDeck -ErrorAction SilentlyContinue)) }
$p=Start-Process "$d\Desinstalar.exe" '/desinstalar /silencioso /tudo' -PassThru -Wait; Start-Sleep 5; Confere "removeu com ele aberto (codigo $($p.ExitCode))" ($p.ExitCode -eq 0)
if(-not $tarefa){ Confere 'tarefa do Windows sumiu' (-not (Get-ScheduledTask ThermoDeck -ErrorAction SilentlyContinue)) }; Confere 'pasta sumiu' (-not (Test-Path $d)); if(Test-Path $d){ $r+=(Get-ChildItem $d -Recurse).FullName }; Confere 'atalhos sumiram' (-not (Test-Path $mesa) -and -not (Test-Path $menu)); Confere 'saiu de Aplicativos' (-not (Test-Path $k)); Confere 'clock como antes' ((Get-Plano) -eq $antes); Confere 'nada aberto' (-not (Get-Process ThermoDeck -ErrorAction SilentlyContinue))
# sinal de sair esquecido aceso por outro programa: a abertura seguinte tem que resistir, e um sinal novo tem que fechar
$e=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset,'ThermoDeckSair'); [void]$e.Set(); $guarda=[IO.File]::ReadAllBytes('C:\ThermoDeck\config.txt')
$p=Start-Process 'C:\ThermoDeck\ThermoDeck.exe' -PassThru; Confere 'ignora sinal de sair antigo' (-not $p.WaitForExit(9000)); [void]$e.Set(); Confere 'obedece sinal de sair novo' ($p.WaitForExit(9000)); $e.Dispose(); [IO.File]::WriteAllBytes('C:\ThermoDeck\config.txt',$guarda); Start-Sleep 2
if($tarefa){ Confere 'tarefa do usuario intacta (parte do inicio com o Windows pulada)' ((Export-ScheduledTask ThermoDeck) -eq $tarefa) }
$r | Out-File $o -Encoding utf8
