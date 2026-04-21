$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('RimWorld.CompShuttle')
$c.GetFields([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic) |
    ForEach-Object { "$($_.Name) : $($_.FieldType.Name)" }
