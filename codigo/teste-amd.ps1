# Biblioteca da AMD de mentira (mesmas funcoes e formato), so na pasta de testes: confere as chamadas sem ter a placa. Uns 5 s, sem administrador.
$c = $PSScriptRoot; $t = Join-Path $env:TEMP 'ThermoDeck-teste-amd'; $n = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"; New-Item -ItemType Directory -Force $t | Out-Null
$cab = @'
.assembly extern mscorlib { .publickeytoken = (B7 7A 5C 56 19 34 E0 89) .ver 4:0:0:0 }
.assembly atiadlxx {}
.module atiadlxx.dll
.corflags 0x00000000
'@
function Metodo($i, $nome, $args1, $corpo) { ".method public static int32 modopt([mscorlib]System.Runtime.CompilerServices.CallConvCdecl) $nome($args1) cil managed { .vtentry 1 : $i .export [$i] as $nome .maxstack 8`r`n$corpo`r`nldc.i4.0`r`nret }" }
function Grava($arg, $des, $val) { "ldarg.$arg`r`nldc.i4 $des`r`nadd`r`nldc.i4 $val`r`nstind.i4" }
function Texto($arg, $des, $s) { $o = $des; $r = foreach ($ch in $s.ToCharArray()) { "ldarg.$arg`r`nldc.i4 $o`r`nadd`r`nldc.i4 $([int]$ch)`r`nstind.i1"; $o++ }; $r -join "`r`n" }
function Falsa($pasta, $nova) {
  New-Item -ItemType Directory -Force $pasta | Out-Null
  $info = @((Grava 1 4 3), (Grava 1 276 1002), (Texto 1 280 'AMD Radeon(TM) Graphics'), (Grava 1 1576 7), (Grava 1 1848 1002), (Texto 1 1852 'AMD Radeon RX 6600')) -join "`r`n"
  # so responde certo para a placa 7
  $guarda = "ldarg.1`r`nldc.i4.7`r`nbeq.s certo`r`nldc.i4.m1`r`nret`r`ncerto:"
  $sens = if ($nova) { @($guarda, (Grava 2 12 1), (Grava 2 16 2491), (Grava 2 68 1), (Grava 2 72 63), (Grava 2 188 1), (Grava 2 192 101)) -join "`r`n" } else { "ldc.i4.m1`r`nret" }
  $m = @((Metodo 1 'ADL2_Main_Control_Create' 'native int a, int32 b, native int c' "ldarg.2`r`nldc.i4 4660`r`nconv.i`r`nstind.i"), (Metodo 2 'ADL2_Adapter_NumberOfAdapters_Get' 'native int a, native int b' (Grava 1 0 2)),
    (Metodo 3 'ADL2_Adapter_AdapterInfo_Get' 'native int a, native int b, int32 c' $info), (Metodo 4 'ADL2_New_QueryPMLogData_Get' 'native int a, int32 b, native int c' $sens),
    (Metodo 5 'ADL2_Overdrive6_CurrentPower_Get' 'native int a, int32 b, int32 c, native int d' ("$guarda`r`n" + (Grava 3 0 (88 * 256))))) -join "`r`n"
  Set-Content "$pasta\f.il" ($cab + "`r`n.vtfixup [5] int64 fromunmanaged at VT`r`n.data VT = int64[5]`r`n" + $m) -Encoding ascii
  $r = & "$n\ilasm.exe" /nologo /quiet /dll /x64 /pe64 "/output:$pasta\atiadlxx.dll" "$pasta\f.il"; if ($LASTEXITCODE) { $r; throw 'a biblioteca de mentira nao compilou' }
}
Set-Content "$t\T.cs" 'using System; using ThermoDeck; class T { static void Main(string[] a) { var m = Amd.Abrir(a[0]); if (m == null) { Console.Write("nada"); return; } var l = new Leitura(); if (a.Length > 1) { l.GpuTemp = 50; l.GpuMhz = 210; } for (int i = 0; i < 2000; i++) m.Ler(l); Console.Write(l.GpuWatts + " W " + l.GpuTemp + " C " + l.GpuMhz + " MHz"); } }' -Encoding utf8
$fontes = 'Lingua','Opcoes','Consumo','Maquina','Amd','Modos','Hardware','Quadros','Extras' | ForEach-Object { "$c\$_.cs" }
$ruim = 0; function Confere($nome, $veio, $quer) { if ("$veio" -eq $quer) { "ok     ${nome}: $veio" } else { "FALHOU ${nome}: veio '$veio', queria '$quer'"; $script:ruim++ } }
foreach ($x in @('nova', $true), @('antiga', $false)) {
  Falsa "$t\$($x[0])" $x[1]; & "$n\csc.exe" /nologo /codepage:65001 /platform:x64 "/out:$t\$($x[0])\T.exe" /r:System.Management.dll /r:System.Runtime.Serialization.dll "$t\T.cs" $fontes; if ($LASTEXITCODE) { throw 'teste nao compilou' } }
Confere 'placa nova' (& "$t\nova\T.exe" 'AMD Radeon RX 6600') '101 W 63 C 2491 MHz'
Confere 'o Windows vale primeiro' (& "$t\nova\T.exe" 'AMD Radeon RX 6600' x) '101 W 50 C 210 MHz'
Confere 'na duvida nao le' (& "$t\nova\T.exe" 'Outra placa') 'nada'
Confere 'placa antiga' (& "$t\antiga\T.exe" 'AMD Radeon RX 6600' x) '88 W 50 C 210 MHz'
Remove-Item "$t\nova\atiadlxx.dll"; Confere 'sem o driver' (& "$t\nova\T.exe" 'AMD Radeon RX 6600') 'nada'
Remove-Item -Recurse -Force $t; if ($ruim) { "$ruim falhas" } else { 'tudo certo' }
