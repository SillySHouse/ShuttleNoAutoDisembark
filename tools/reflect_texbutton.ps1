$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
$tb = $a.GetType('Verse.TexButton')
$tb.GetFields([Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Static) |
    Where-Object { $_.FieldType.Name -match 'Texture' } |
    Select-Object -First 25 | ForEach-Object { $_.Name }
