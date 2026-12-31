$out = Join-Path (Split-Path $PSScriptRoot -Parent) 'testes\teste-ventoinha.txt'
$log = New-Object System.Collections.Generic.List[string]
function Add-Line($t){ $log.Add($t); [IO.File]::WriteAllLines($out,$log) }
Add-Line ("inicio " + (Get-Date -Format s))
$auto = [uint64]0x410009
$restore = $auto
try {
  $g = Get-CimInstance -Namespace root\wmi -ClassName AcerGamingFunction -ErrorAction Stop | Select-Object -First 1
  function Invoke-Acer($m,$v,$t){ (Invoke-CimMethod -InputObject $g -MethodName $m -Arguments @{gmInput=($v -as $t)} -ErrorAction Stop).gmOutput }
  function Read-Sensor($id){ $r=Invoke-Acer 'GetGamingSysInfo' (1 + $id*256) ([uint32]); '{0} (status {1})' -f [int](($r -shr 8) -band 0xFFFF), ($r -band 0xFF) }
  function Read-All($n){ Add-Line ("{0}: cpu {1} | vent.cpu {2} | temp3 {3} | vent.gpu {4} | gpu {5}" -f $n,(Read-Sensor 1),(Read-Sensor 2),(Read-Sensor 3),(Read-Sensor 6),(Read-Sensor 10)) }
  Add-Line ('sensores suportados: 0x{0:X}' -f (Invoke-Acer 'GetGamingSysInfo' 0 ([uint32])))
  $b = Invoke-Acer 'GetGamingFanBehavior' 9 ([uint32])
  $c = ($b -shr 8) -band 3; $v = ($b -shr 14) -band 3
  Add-Line ('comportamento atual: 0x{0:X} cpu {1} gpu {2}' -f $b,$c,$v)
  Add-Line ('velocidade gravada: cpu 0x{0:X} gpu 0x{1:X}' -f (Invoke-Acer 'GetGamingFanSpeed' 1 ([uint32])),(Invoke-Acer 'GetGamingFanSpeed' 4 ([uint32])))
  if($c -in 1,2 -and $v -in 1,2){ $restore = [uint64](9 + $c*65536 + $v*4194304) }
  Read-All 'antes'
  Add-Line ('maximo -> retorno 0x{0:X}' -f (Invoke-Acer 'SetGamingFanBehavior' 0x820009 ([uint64])))
  Start-Sleep 5; Read-All 'max 5s'
  Start-Sleep 5; Read-All 'max 10s'
  Add-Line ('personalizado -> 0x{0:X}' -f (Invoke-Acer 'SetGamingFanBehavior' 0xC30009 ([uint64])))
  Add-Line ('60% cpu -> 0x{0:X}; gpu -> 0x{1:X}' -f (Invoke-Acer 'SetGamingFanSpeed' (1 + 60*256) ([uint64])),(Invoke-Acer 'SetGamingFanSpeed' (4 + 60*256) ([uint64])))
  Start-Sleep 8; Read-All '60% 8s'
} catch { Add-Line ('ERRO: ' + $_.Exception.Message) }
finally {
  try { Add-Line ('volta ao original 0x{0:X} -> 0x{1:X}' -f $restore,(Invoke-Acer 'SetGamingFanBehavior' $restore ([uint64]))); Start-Sleep 5; Read-All 'depois' } catch { Add-Line ('ERRO na volta: ' + $_.Exception.Message) }
  Add-Line 'fim'
}