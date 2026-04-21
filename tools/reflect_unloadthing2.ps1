$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$flags = [Reflection.BindingFlags]::Static -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic
$u.GetMethods($flags) | Where-Object { $_.Name -like '*Unload*' } | ForEach-Object {
    $p = ($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
    "static=$($_.IsStatic) $($_.Name)($p)"
}
