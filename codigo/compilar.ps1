# Faz tudo: tela, teste de logica, icone, logo, previa e o programa final em C:\ThermoDeck.
# -SoPrevia nao grava o programa. Compila numa pasta temporaria porque o Dropbox prende os arquivos enquanto sincroniza.
param([switch]$SoPrevia, [string]$Destino = 'C:\ThermoDeck')
$ErrorActionPreference = 'Stop'
$codigo = $PSScriptRoot; $projeto = Split-Path $codigo -Parent; $t = Join-Path $env:TEMP 'ThermoDeck-compilacao'; $c = "$t\codigo"
if (-not $SoPrevia -and (Get-Process ThermoDeck -ErrorAction SilentlyContinue)) { throw 'O ThermoDeck esta aberto. Clique em Sair no painel e rode de novo.' }
if (Test-Path $t) { Remove-Item $t -Recurse -Force }
New-Item -ItemType Directory -Force $c, "$t\logo", "$t\testes" | Out-Null
Copy-Item "$codigo\*" $c
function Copy-ComPaciencia($de, $para) { for ($i = 1; ; $i++) { try { Copy-Item $de $para -Force; return } catch { if ($i -ge 20) { throw }; Start-Sleep -Milliseconds 500 } } }
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $csc = "$fw\csc.exe"
$refs = '/r:System.dll','/r:System.Xml.dll','/r:Microsoft.CSharp.dll','/r:System.Runtime.Serialization.dll','/r:System.Core.dll','/r:System.Management.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xaml.dll',"/r:$fw\WPF\WindowsBase.dll","/r:$fw\WPF\PresentationCore.dll","/r:$fw\WPF\PresentationFramework.dll"
Push-Location $c; try { python gera_xaml.py; if ($LASTEXITCODE) { throw 'tela com erro' } } finally { Pop-Location }
& $csc /nologo /codepage:65001 /platform:x64 /optimize /target:exe "/out:$t\TesteLogica.exe" /r:System.Management.dll /r:System.Runtime.Serialization.dll "$c\Atualiza.cs" "$c\Lingua.cs" "$c\Opcoes.cs" "$c\Consumo.cs" "$c\Maquina.cs" "$c\Modos.cs" "$c\Hardware.cs" "$c\Quadros.cs" "$c\Extras.cs" "$c\TesteLogica.cs"
if ($LASTEXITCODE) { throw 'teste nao compilou' }
& "$t\TesteLogica.exe"; if ($LASTEXITCODE) { throw 'logica com falha' }
& $csc /nologo /codepage:65001 /platform:x64 /target:exe "/out:$t\GeraIcone.exe" $refs "$c\Marca.cs" "$c\GeraIcone.cs"
if ($LASTEXITCODE) { throw 'gerador do icone nao compilou' }
& "$t\GeraIcone.exe" "$c\ThermoDeck.ico" "$t\logo" "$t\testes\icones.png"; if ($LASTEXITCODE) { throw 'icone falhou' }
$fontes = 'Lingua','LinguaTela','Opcoes','Inicio','Consumo','Maquina','Modos','Quadros','Hardware','Sistema','Extras','Arte','Marca','Tela','Atualiza','Sobre','Programa' | ForEach-Object { "$c\$_.cs" }
$dentro = "/resource:$c\Janela.xaml,Janela.xaml","/resource:$c\Recursos.xaml,Recursos.xaml","/resource:$c\Sistema.xaml,Sistema.xaml","/resource:$c\Opcoes.xaml,Opcoes.xaml","/resource:$c\Sobre.xaml,Sobre.xaml","/resource:$c\ThermoDeck.ico,ThermoDeck.ico","/win32icon:$c\ThermoDeck.ico"
& $csc /nologo /codepage:65001 /platform:x64 /optimize /target:winexe "/out:$t\Previa.exe" $dentro $refs $fontes
if ($LASTEXITCODE) { throw 'previa nao compilou' }
# previas nos dois idiomas ao mesmo tempo
New-Item -ItemType Directory -Force "$t\testes\ingles" | Out-Null
$ps = @(Start-Process "$t\Previa.exe" -PassThru -ArgumentList "--previa `"$t\testes`" pt"; Start-Process "$t\Previa.exe" -PassThru -ArgumentList "--previa `"$t\testes\ingles`" en")
foreach ($p in $ps) { if (-not $p.WaitForExit(60000)) { $p.Kill(); throw 'previa travou' } }
foreach ($d in "$t\testes","$t\testes\ingles") { if (-not (Test-Path "$d\previa-sem-traducao.txt")) { throw "previa nao terminou em $d" } }
$falta = Get-Content "$t\testes\ingles\previa-sem-traducao.txt" -Encoding UTF8 | Where-Object { $_ -cmatch '[a-z\u00e0-\u00ff]{3}' -and $_ -notin 'Português','English','ThermoDeck','Windows','Ctrl + Shift + F10','Ctrl + Shift + F9' }
if ($falta) { "sem traducao: $($falta -join ' | ')" }
if (-not $SoPrevia) {
  & $csc /nologo /codepage:65001 /platform:x64 /optimize /target:winexe "/out:$t\ThermoDeck.exe" "/win32manifest:$c\app.manifest" $dentro $refs $fontes
  if ($LASTEXITCODE) { throw 'programa nao compilou' }
  New-Item -ItemType Directory -Force $Destino | Out-Null; Copy-ComPaciencia "$t\ThermoDeck.exe" $Destino
}
# Instalador: um arquivo so, com o programa dentro. Precisa do ThermoDeck.exe final, por isso so sai sem -SoPrevia.
if (-not $SoPrevia) {
  $v = [Diagnostics.FileVersionInfo]::GetVersionInfo("$t\ThermoDeck.exe").FileVersion -replace '\.0$','' -replace '^(\d+\.\d+)\.0$','$1'
  $ri = "/resource:$t\ThermoDeck.exe,ThermoDeck.exe","/resource:$c\Instalador.xaml,Instalador.xaml","/resource:$c\ThermoDeck.ico,ThermoDeck.ico","/resource:$c\logo.png,logo.png","/win32icon:$c\ThermoDeck.ico"
  Copy-Item "$t\logo\ThermoDeck - transparente 1024.png" "$c\logo.png"
  $nome = "ThermoDeck-Instalador-$v.exe"
  & $csc /nologo /codepage:65001 /platform:anycpu /optimize /target:winexe "/out:$t\$nome" "/win32manifest:$c\app.manifest" $ri $refs "$c\Instalador.cs" "$c\Lingua.cs" "$c\LinguaTela.cs" "$c\Inicio.cs"; if ($LASTEXITCODE) { throw 'instalador nao compilou' }
  & $csc /nologo /codepage:65001 /platform:anycpu /target:winexe "/out:$t\PreviaInst.exe" $ri $refs "$c\Instalador.cs" "$c\Lingua.cs" "$c\LinguaTela.cs" "$c\Inicio.cs"; if ($LASTEXITCODE) { throw 'previa do instalador nao compilou' }
  $p = Start-Process "$t\PreviaInst.exe" -PassThru -ArgumentList "/idioma=pt /previa=`"$t\testes`""; $q = Start-Process "$t\PreviaInst.exe" -PassThru -ArgumentList "/idioma=en /previa=`"$t\testes\ingles`""; foreach ($z in $p, $q) { if (-not $z.WaitForExit(20000)) { $z.Kill(); throw 'previa do instalador travou' } }
  New-Item -ItemType Directory -Force "$projeto\instalador" | Out-Null; Copy-ComPaciencia "$t\$nome" "$projeto\instalador"
}
New-Item -ItemType Directory -Force "$projeto\logo", "$projeto\testes\ingles" | Out-Null
foreach ($f in Get-ChildItem "$t\testes" -File) { Copy-ComPaciencia $f.FullName "$projeto\testes" }
foreach ($f in Get-ChildItem "$t\testes\ingles" -File) { Copy-ComPaciencia $f.FullName "$projeto\testes\ingles" }
foreach ($f in Get-ChildItem "$t\logo" -File) { Copy-ComPaciencia $f.FullName "$projeto\logo" }
foreach ($x in 'Janela','Recursos','Sistema','Opcoes','Sobre','Instalador') { Copy-ComPaciencia "$c\$x.xaml" $codigo }; Copy-ComPaciencia "$c\ThermoDeck.ico" $codigo
Remove-Item $t -Recurse -Force
if ($SoPrevia) { 'previa pronta em testes' } else { "compilado em $Destino" }
