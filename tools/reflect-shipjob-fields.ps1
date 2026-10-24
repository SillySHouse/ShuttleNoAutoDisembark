$ErrorActionPreference = 'Stop'
$p = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($p)
$t = $a.GetType('RimWorld.ShipJob_Unload', $false, $false)
if ($null -eq $t) { $t = $a.GetType('Verse.ShipJob_Unload', $false, $false) }
Write-Output ('Type: ' + $t)
$fields = $t.GetFields([Reflection.BindingFlags]'NonPublic,Instance,DeclaredOnly')
foreach ($f in $fields) { Write-Output ($f.Name + ' : ' + $f.FieldType.FullName) }

