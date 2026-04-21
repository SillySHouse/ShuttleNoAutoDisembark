$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('RimWorld.CompShuttle')
$c.GetMethods([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic) |
    Where-Object { $_.Name -match 'Gizmo|Command' } |
    ForEach-Object { $_.Name }
