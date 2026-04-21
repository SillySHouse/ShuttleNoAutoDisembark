$ErrorActionPreference = 'Stop'
$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
[enum]::GetNames($a.GetType('RimWorld.TransportShipDropMode')) | ForEach-Object { $_ }
"`n--- ShipJob_Unload methods ---"
$u = $a.GetType('RimWorld.ShipJob_Unload')
$u.GetMethods([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic) |
    ForEach-Object { $_.Name }
