$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$j = $a.GetType('RimWorld.ShipJob_Unload')
$p = $j.GetProperty('ShipThing', [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::NonPublic)
if ($null -eq $p) { 'no property'; exit }
"$($p.DeclaringType.Name)::$($p.Name) public=$($p.GetMethod.IsPublic)"
