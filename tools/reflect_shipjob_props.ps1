$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$s = $a.GetType('RimWorld.ShipJob')
$s.GetProperties([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public) | ForEach-Object { $_.Name }
