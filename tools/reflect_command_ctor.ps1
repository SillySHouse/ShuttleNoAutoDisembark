$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('Verse.Command')
$ctor = $c.GetConstructor([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic], $null, [type[]]@(), $null)
if ($ctor) { 'Command has parameterless ctor' } else { 'Command no parameterless ctor' }
$ca = $a.GetType('Verse.Command_Action')
$ctor2 = $ca.GetConstructor([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic], $null, [type[]]@(), $null)
if ($ctor2) { 'Command_Action has parameterless ctor' } else { 'Command_Action no parameterless ctor' }
