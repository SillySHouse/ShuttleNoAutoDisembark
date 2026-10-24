$ErrorActionPreference = 'Stop'
$p = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
if (-not (Test-Path $p)) { throw "missing dll: $p" }
$a = [Reflection.Assembly]::LoadFrom($p)
$t = $a.GetType('RimWorld.ShipJob_Unload', $false, $false)
if ($null -eq $t) { $t = $a.GetType('Verse.ShipJob_Unload', $false, $false) }
Write-Output "Type: $t"
$flags = [Reflection.BindingFlags]'NonPublic,Public,Instance,DeclaredOnly'
$methods = $t.GetMethods($flags) | Where-Object { $_.Name -match 'Tick|Drop|GetDropPriority|Update|Try|Start|End' }
$methods | Sort-Object Name | ForEach-Object { Write-Output ($_.Name + ' :: ' + $_.ToString()) }

Write-Output '--- TickInterval params ---'
$tick = $t.GetMethod('TickInterval', $flags)
if ($null -ne $tick) {
  $tick.GetParameters() | ForEach-Object { Write-Output ($_.Name + ' : ' + $_.ParameterType.FullName) }
} else {
  Write-Output 'TickInterval not found'
}
