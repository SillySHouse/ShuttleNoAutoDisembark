# Decode TickInterval tokens roughly via ResolveMethod
$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$m = $u.GetMethod('TickInterval', [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
$bytes = $m.GetMethodBody().GetILAsByteArray()
$mod = $u.Module
for ($i = 0; $i -lt $bytes.Length; ) {
    $op = $bytes[$i]
    if ($op -eq 0x28 -or $op -eq 0x6F) {
        $tok = [BitConverter]::ToUInt32($bytes, $i + 1)
        try {
            $mm = $mod.ResolveMethod($tok)
            "call {0}::{1}" -f $mm.DeclaringType.Name, $mm.Name
        } catch {
            "token 0x{0:X8}" -f $tok
        }
        $i += 5
        continue
    }
    if ($op -eq 0x2A) { 'ret'; break }
    $i++
}
