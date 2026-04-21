$rw = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed'
$dll = Join-Path $rw 'Assembly-CSharp.dll'
$asm = [Reflection.Assembly]::LoadFrom($dll)

$t = $asm.GetType('RimWorld.ActiveTransporterInfo')
if ($null -eq $t) { Write-Host "MISSING RimWorld.ActiveTransporterInfo"; exit 1 }

Write-Host "=== ActiveTransporterInfo fields ==="
$t.GetFields([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Instance) |
  Sort-Object Name |
  ForEach-Object { "$($_.FieldType.FullName) $($_.Name)" }

Write-Host "=== ActiveTransporterInfo properties ==="
$t.GetProperties([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Instance) |
  Sort-Object Name |
  ForEach-Object { "$($_.PropertyType.FullName) $($_.Name)" }

