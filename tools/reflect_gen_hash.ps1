$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$g = $a.GetType('Verse.Gen')
$g.GetMethods([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Static) |
    Where-Object { $_.Name -eq 'IsHashIntervalTick' } |
    ForEach-Object {
        $p = ($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
        "IsHashIntervalTick($p)"
    }
