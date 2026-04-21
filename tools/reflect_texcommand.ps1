$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$t = $a.GetType('UnityEngine.Texture2D')
$tc = $a.GetType('RimWorld.TexCommand')
$tc.GetFields([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Static) |
    Where-Object { $_.FieldType.Name -match 'Texture' } |
    ForEach-Object { $_.Name }
