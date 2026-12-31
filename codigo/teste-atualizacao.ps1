# Atualizacao de ponta a ponta com um GitHub de mentira neste PC: recusa arquivo adulterado, aceita o certo, reabre e depois remove tudo. Administrador, ThermoDeck fechado. Uns 100 s.
$projeto=Split-Path $PSScriptRoot -Parent; $c=$PSScriptRoot; $o="$projeto\testes\teste-atualizacao.txt"; $r=@(); $d="$env:ProgramFiles\ThermoDeck"; $k='HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ThermoDeck'; $t=Join-Path $env:TEMP 'ThermoDeck-atualiza'
if((Get-Process ThermoDeck -ErrorAction SilentlyContinue) -or (Test-Path $d) -or (Test-Path $k)){ 'programa aberto ou ja instalado: teste nao iniciado' | Out-File $o -Encoding utf8; return }
function Confere($n,$b){ $script:r+="$(if($b){'ok    '}else{'FALHOU'}) $n" }
function Espera($s,[scriptblock]$q){ for($i=0;$i -lt $s*2;$i++){ if(& $q){ return $true }; Start-Sleep -Milliseconds 500 }; return $false }
function Sair{ $e=[Threading.EventWaitHandle]::OpenExisting('ThermoDeckSair'); [void]$e.Set(); $e.Dispose(); [void](Espera 12 { -not (Get-Process ThermoDeck -ErrorAction SilentlyContinue) }) }
$inst=Get-ChildItem "$projeto\instalador\ThermoDeck-Instalador-*.exe" | Sort-Object LastWriteTime | Select-Object -Last 1; $v=$inst.BaseName -replace '.*-',''
New-Item -ItemType Directory -Force "$t\web",$d | Out-Null; Remove-Item "$t\web\*"; Copy-Item $inst.FullName "$t\web"
$tarefa=try{ Export-ScheduledTask ThermoDeck -ErrorAction Stop }catch{}
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $refs='/r:System.Runtime.Serialization.dll','/r:Microsoft.CSharp.dll','/r:System.Core.dll','/r:System.Management.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xaml.dll',"/r:$fw\WPF\WindowsBase.dll","/r:$fw\WPF\PresentationCore.dll","/r:$fw\WPF\PresentationFramework.dll"
$fontes='Lingua','LinguaTela','Opcoes','Inicio','Consumo','Maquina','Modos','Quadros','Hardware','Sistema','Extras','Arte','Marca','Tela','Atualiza','Sobre','Programa' | ForEach-Object { "$c\$_.cs" }
$dentro='Janela.xaml','Recursos.xaml','Sistema.xaml','Opcoes.xaml','Sobre.xaml','ThermoDeck.ico' | ForEach-Object { "/resource:$c\$_,$_" }
$r+=@(& "$fw\csc.exe" /nologo /codepage:65001 /platform:x64 /optimize /define:TESTE /target:winexe "/out:$d\ThermoDeck.exe" "/win32manifest:$c\app.manifest" $dentro $refs $fontes | Where-Object { $_ -match 'error' })
$hash=(Get-FileHash $inst.FullName -Algorithm SHA256).Hash.ToLower()
function Publica($h){ [IO.File]::WriteAllText("$t\web\latest",'{"tag_name":"v'+$v+'","draft":false,"prerelease":false,"assets":[{"name":"'+$inst.Name+'","browser_download_url":"http://127.0.0.1:8765/'+$inst.Name+'","digest":"sha256:'+$h+'"}]}') }
$web=Start-Process python "-m http.server 8765 --bind 127.0.0.1 --directory `"$t\web`"" -PassThru -WindowStyle Hidden -RedirectStandardError "$t\web.log"
try{
  $linhas='1','3200','0','80','60','0','1302','26','1','3959','0','0','985','645','0','pt','1','1','0','1','0','1','1'; Set-Content "$d\config.txt" $linhas
  Publica ('0'*64); Start-Process "$d\ThermoDeck.exe" '--inicio'
  Confere 'procurou sozinho e baixou' (Espera 45 { (Get-Content "$t\web.log" -Raw) -match 'GET /ThermoDeck-Inst' }); Start-Sleep 4
  Confere 'recusou o arquivo adulterado' ((Test-Path "$d\erros.txt") -and (Get-Content "$d\erros.txt" -Raw) -match 'diferente do publicado'); Confere 'apagou o arquivo recusado' (-not (Test-Path "$d\ThermoDeck-Atualizacao.exe"))
  Confere 'continuou aberto na versao antiga' ((Get-Process ThermoDeck -ErrorAction SilentlyContinue) -and [Diagnostics.FileVersionInfo]::GetVersionInfo("$d\ThermoDeck.exe").Length -ne 0 -and -not (Test-Path "$d\Desinstalar.exe"))
  Start-Sleep 21; Confere 'nao insistiu na versao que falhou' (@(Select-String 'GET /ThermoDeck-Inst' "$t\web.log").Count -eq 1); Sair
  Remove-Item "$d\erros.txt","$d\atualizacao.txt" -ErrorAction SilentlyContinue; Publica $hash; $cfg=Get-Content "$d\config.txt" -Raw; Start-Process "$d\ThermoDeck.exe" '--inicio'
  Confere 'instalou sozinho' (Espera 50 { Test-Path $k }); Confere "aparece em Aplicativos: $((Get-ItemProperty $k -ErrorAction SilentlyContinue).DisplayVersion)" ((Get-ItemProperty $k -ErrorAction SilentlyContinue).DisplayVersion -eq $v)
  Confere 'abriu de novo' (Espera 15 { @(Get-Process ThermoDeck -ErrorAction SilentlyContinue).Count -eq 2 }); Confere 'voltou escondido, como estava' (-not (Get-Process ThermoDeck -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 }))
  Confere 'manteve a configuracao' ((Get-Content "$d\config.txt" -Raw) -eq $cfg); Confere 'nao criou atalho na area de trabalho' (-not (Test-Path "$env:PUBLIC\Desktop\ThermoDeck.lnk"))
  $n=@(Select-String 'GET /latest' "$t\web.log").Count; Start-Sleep 26; Confere 'versao final nao usa o endereco de teste' (@(Select-String 'GET /latest' "$t\web.log").Count -eq $n); Confere 'limpou o arquivo baixado' (-not (Test-Path "$d\ThermoDeck-Atualizacao.exe")); Confere 'sem erros com o GitHub de verdade' (-not (Test-Path "$d\erros.txt")); if(Test-Path "$d\erros.txt"){ $r+=Get-Content "$d\erros.txt" -TotalCount 3 }
}catch{ $r+="FALHOU $_" }finally{
  Stop-Process -Id $web.Id -Force -Confirm:$false -ErrorAction SilentlyContinue; if(Get-Process ThermoDeck -ErrorAction SilentlyContinue){ try{ Sair }catch{} }
  if(Test-Path "$d\Desinstalar.exe"){ Start-Process "$d\Desinstalar.exe" '/desinstalar /silencioso /tudo' -Wait; Start-Sleep 5 }else{ 'ThermoDeck.exe','config.txt','erros.txt','atualizacao.txt','ThermoDeck-Atualizacao.exe' | ForEach-Object { if(Test-Path "$d\$_"){ Remove-Item "$d\$_" } } }
}
Confere 'removeu tudo' (-not (Test-Path $k) -and -not (Get-ChildItem $d -Recurse -File -ErrorAction SilentlyContinue)); if(Test-Path $d){ $r+=(Get-ChildItem $d -Recurse).FullName }
if($tarefa){ Confere 'tarefa do usuario intacta' ((Export-ScheduledTask ThermoDeck) -eq $tarefa) }
$r | Out-File $o -Encoding utf8
