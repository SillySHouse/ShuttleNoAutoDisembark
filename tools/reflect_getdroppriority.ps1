$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$m = $u.GetMethod('GetDropPriority', [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::NonPublic -bor [Reflection.BindingFlags]::Public)
$bytes = $m.GetMethodBody().GetILAsByteArray()
$mod = $u.Module
for ($i = 0; $i -lt $bytes.Length; ) {
    $op = $bytes[$i]
    if ($op -eq 0x28 -or $op -eq 0x6F) {
        $tok = [BitConverter]::ToUInt32($bytes, $i + 1)
        try {
            $mm = $mod.ResolveMethod($tok)
            "{0:X4}: {1}::{2}" -f $i, $mm.DeclaringType.Name, $mm.Name
        } catch { }
        $i += 5
        continue
    }
    if ($op -eq 0x7B) {
        $tok = [BitConverter]::ToUInt32($bytes, $i + 1)
        try {
            $ff = $mod.ResolveField($tok)
            "{0:X4}: ldfld {1}::{2}" -f $i, $ff.DeclaringType.Name, $ff.Name
        } catch { }
        $i += 5
        continue
    }
    $i++
}
"len=$($bytes.Length)"
