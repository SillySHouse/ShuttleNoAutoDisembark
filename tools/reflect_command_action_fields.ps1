$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('Verse.Command_Action')
$c.GetFields([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic) |
    ForEach-Object { "$($_.Name) : $($_.FieldType.Name)" }
"`nBase Command fields:"
$bc = $c.BaseType
while ($null -ne $bc) {
    "--- $($bc.Name) ---"
    $bc.GetFields([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic) |
        ForEach-Object { "$($_.Name) : $($_.FieldType.Name)" }
    $bc = $bc.BaseType
    if ($bc.Name -eq 'Object') { break }
}
