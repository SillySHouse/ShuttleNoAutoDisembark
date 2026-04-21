$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('RimWorld.CompShuttle')
$c.GetMethods([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Instance) |
    ForEach-Object {
        if ($_.DeclaringType -ne $c) { return }
        $p = ($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
        "$($_.Name)($p)"
    } | Sort-Object
