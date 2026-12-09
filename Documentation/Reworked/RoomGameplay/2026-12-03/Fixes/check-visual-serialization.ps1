$ErrorActionPreference='Stop'
function Components([string]$path){
 $resolved=if([IO.Path]::IsPathRooted($path)){$path}else{Join-Path $PWD $path}
 $body=[IO.File]::ReadAllText($resolved).Replace("`r`n","`n")
 $result=@{}
 foreach($m in [regex]::Matches($body,'(?ms)^--- !u!\d+ &(-?\d+)\n((?:Tilemap|TilemapRenderer|Grid):\n.*?)(?=^--- !u!|\z)')){$result[$m.Groups[1].Value]=$m.Groups[2].Value}
 return ,$result
}
function AuthoredState([string]$component){
 # Resolve Unity's sprite-cache indices before comparing their serialized layout.
 $pattern='(?ms)^  m_TileSpriteArray:\n(.*?)(?=^  [A-Za-z_]|\z)'
 $cache=[regex]::Match($component,$pattern).Groups[1].Value
 $sprites=@([regex]::Matches($cache,'(?m)^    m_Data: (.+)$') | ForEach-Object {$_.Groups[1].Value})
 $resolved=[regex]::Replace($component,'(?m)^      m_TileSpriteIndex: (\d+)$',[System.Text.RegularExpressions.MatchEvaluator]{param($m) $index=[int]$m.Groups[1].Value;$sprite=if($index -lt $sprites.Count){$sprites[$index]}else{'{fileID: 0}'};'      ResolvedSprite: '+$sprite})
 return [regex]::Replace($resolved,$pattern,'')
}
$records=@()
foreach($current in Get-ChildItem 'Assets/GameAssets/Reworked/Rooms/Concepts' -Filter *.prefab){
 $old=Components (Join-Path 'Temp/RoomGameplayFix/Backup/Assets/GameAssets/Reworked/Rooms/Concepts' $current.Name)
 $now=Components $current.FullName
 if($old.Count -lt 3 -or $now.Count -lt 3){throw ('Missing visual components: '+$current.Name)}
 $rawChanged=@($old.Keys | Where-Object { !$now.ContainsKey($_) -or $old[$_] -cne $now[$_] })
 # Unity compacts its sprite cache in two Fortress Tilemaps. Resolve each cell's
 # sprite reference; compare the actual references, colors, matrices and flags.
 $changed=@($old.Keys | Where-Object { !$now.ContainsKey($_) -or (AuthoredState $old[$_]) -cne (AuthoredState $now[$_]) })
 $added=@($now.Keys | Where-Object { !$old.ContainsKey($_) })
 $records+=[pscustomobject]@{Room=$current.BaseName;Components=$old.Count;AuthoredStateChanged=$changed.Count;Added=$added.Count;RawCacheOnlyDifferences=$rawChanged.Count-$changed.Count;ChangedIds=($changed -join ',')}
}
$records | ConvertTo-Json -Depth 3 | Set-Content 'Documentation/Reworked/RoomGameplay/2026-12-03/Fixes/serialized-visual-preservation.json'
$records | Format-Table Room,Components,AuthoredStateChanged,RawCacheOnlyDifferences,Added -AutoSize
if(@($records | Where-Object { $_.AuthoredStateChanged -gt 0 -or $_.Added -gt 0 }).Count){throw 'Serialized visuals changed'}
