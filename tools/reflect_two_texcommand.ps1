$dll = 'F:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed\Assembly-CSharp.dll'
$a = [Reflection.Assembly]::LoadFrom($dll)
foreach ($name in @('Verse.TexCommand','RimWorld.TexCommand')) {
    $t = $a.GetType($name)
    if ($null -eq $t) { "$name : absent"; continue }
    $f = $t.GetField('DropCarriedPawn', [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::Static)
    "$name DropCarriedPawn field: $($null -ne $f)"
}
