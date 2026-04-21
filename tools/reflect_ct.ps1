$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('RimWorld.CompTransporter')
$c.GetMethods([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Instance) |
    Where-Object { $_.DeclaringType -eq $c -and ($_.Name -match 'Unload|Drop|Spawn|Thing|Group|Inner|Anything|Cancel|Notify') } |
    ForEach-Object {
        $p = ($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
        "$($_.Name)($p)"
    } | Sort-Object
