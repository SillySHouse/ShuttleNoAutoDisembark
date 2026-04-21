$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$c = $a.GetType('Verse.Command_Action')
if ($null -eq $c) { $c = $a.GetType('RimWorld.Command_Action') }
$c.GetField('icon', [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Instance).FieldType.FullName
