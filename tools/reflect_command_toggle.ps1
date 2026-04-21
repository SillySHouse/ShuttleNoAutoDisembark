$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$t = $a.GetType('Verse.Command_Toggle')
if ($null -eq $t) { 'no Command_Toggle'; exit }
$t.GetFields([Reflection.BindingFlags]::Instance -bor [Reflection.BindingFlags]::Public) | ForEach-Object { "$($_.Name) : $($_.FieldType.Name)" }
