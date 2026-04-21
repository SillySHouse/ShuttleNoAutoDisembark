$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$m = $u.GetMethod('TickInterval', [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
$bytes = $m.GetMethodBody().GetILAsByteArray()
$mod = $u.Module
$i = 0
while ($i -lt $bytes.Length) {
    $op = $bytes[$i]
    if ($op -eq 0x28 -or $op -eq 0x6F) {
        $tok = [BitConverter]::ToUInt32($bytes, $i + 1)
        try {
            $mm = $mod.ResolveMethod($tok)
            "{0:X4}: {1} {2}::{3}" -f $i, ($(if($op-eq0x28){'call'}else{'callvirt'})), $mm.DeclaringType.Name, $mm.Name
        } catch {
            "{0:X4}: token 0x{1:X8}" -f $i, $tok
        }
        $i += 5
        continue
    }
    if ($op -eq 0x2A) {
        "{0:X4}: ret" -f $i
        break
    }
    $i++
}
