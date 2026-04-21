$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$m = $a.GetType('RimWorld.ShipJob_Unload').GetMethod('TryStart', [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Instance)
$m.ToString()
$m.GetParameters() | ForEach-Object { $_.ParameterType.FullName + ' ' + $_.Name }
