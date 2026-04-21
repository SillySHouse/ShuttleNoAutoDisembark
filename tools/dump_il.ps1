$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
foreach ($name in @('TickInterval','Drop','get_ShouldEnd')) {
    $m = $u.GetMethod($name, [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
    if ($null -eq $m) { "--- $name NOT FOUND ---"; continue }
    "--- $name ---"
    $il = $m.GetMethodBody().GetILAsByteArray()
    ($il | ForEach-Object { $_.ToString('X2') }) -join ' '
}
