$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$flags = [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::DeclaredOnly
$u.GetMethods($flags) | ForEach-Object {
    $p = ($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
    "$($_.ReturnType.Name) $($_.Name)($p)"
}
