$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$t = $a.GetType('RimWorld.TransportShip')
$t.GetMethods([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic) |
    Where-Object { $_.Name -match 'Transporter|Shuttle' } |
    ForEach-Object { "$($_.Name) -> $($_.ReturnType.Name)" }
