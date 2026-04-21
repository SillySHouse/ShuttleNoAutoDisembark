$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$t = $a.GetType('RimWorld.TransportShip')
foreach ($name in @('curJob','CurJob')) {
    $p = $t.GetProperty($name, [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
    if ($p) { "prop $name $($p.PropertyType.Name) public=$($p.GetMethod.IsPublic)" }
    $f = $t.GetField($name, [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
    if ($f) { "field $name $($f.FieldType.Name)" }
}
