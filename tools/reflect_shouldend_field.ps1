$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$m = $u.GetMethod('get_ShouldEnd', [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
$body = $m.GetMethodBody()
$bytes = $body.GetILAsByteArray()
# ldfld follows opcode 0x7B then 4-byte metadata token little-endian
$tok = [BitConverter]::ToUInt32($bytes, 2)
"Token 0x{0:X8}" -f $tok
$mod = $u.Module
$f = $mod.ResolveField($tok)
"Field: $($f.DeclaringType.Name).$($f.Name) : $($f.FieldType.Name)"
