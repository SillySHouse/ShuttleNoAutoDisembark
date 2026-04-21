$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$u = $a.GetType('RimWorld.ShipJob_Unload')
$m = $u.GetMethod('Drop', [Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
$bytes = $m.GetMethodBody().GetILAsByteArray()
$mod = $u.Module
for ($i = 0; $i -lt $bytes.Length; ) {
    $op = $bytes[$i]
    if ($op -eq 0x28 -or $op -eq 0x6F) {
        $tok = [BitConverter]::ToUInt32($bytes, $i + 1)
        try {
            $mm = $mod.ResolveMethod($tok)
            "{0:X4}: {1}" -f $i, $mm.ToString()
        } catch { }
        $i += 5
        continue
    }
    $i++
}
