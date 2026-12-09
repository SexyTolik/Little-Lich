$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$manifest=Get-Content 'Documentation/Reworked/RoomAnimations/manifest.json' -Raw | ConvertFrom-Json
$atlas=[System.Drawing.Bitmap]::new((Join-Path $PWD 'Documentation/Reworked/RoomAnimations/SourceAtlas.png'))
function Bounds($bitmap,$left,$top,$width,$height){
 $minx=$bitmap.Width;$miny=$bitmap.Height;$maxx=-1;$maxy=-1
 for($y=$top;$y -lt ($top+$height);$y++){for($x=$left;$x -lt ($left+$width);$x++){if($bitmap.GetPixel($x,$y).A -ge 128){$minx=[math]::Min($minx,$x);$maxx=[math]::Max($maxx,$x);$miny=[math]::Min($miny,$y);$maxy=[math]::Max($maxy,$y)}}}
 if($maxx -lt 0){throw 'Empty source cell'}
 return @($minx,$miny,$maxx,$maxy)
}
$cw=$atlas.Width/3;$ch=$atlas.Height/$manifest.Entries.Count
for($i=0;$i -lt $manifest.Entries.Count;$i++){
 $e=$manifest.Entries[$i];$original=[System.Drawing.Bitmap]::new((Join-Path $PWD ('Documentation/Reworked/RoomAnimations/Originals/'+$e.Key+'.png')))
 $native=Bounds $original 0 0 $original.Width $original.Height
 $rowTop=[int][math]::Floor($i*$ch);$rowEnd=[int][math]::Floor(($i+1)*$ch)
 $reference=Bounds $atlas 0 $rowTop ([int][math]::Floor($cw)) ($rowEnd-$rowTop)
 $sx=($native[2]-$native[0]+1)/($reference[2]-$reference[0]+1);$sy=($native[3]-$native[1]+1)/($reference[3]-$reference[1]+1)
 $refx=($reference[0]+$reference[2])/2;$refbottom=$reference[3]
 $palette=@{};$cut=-1
 for($y=0;$y -lt $original.Height;$y++){for($x=0;$x -lt $original.Width;$x++){$p=$original.GetPixel($x,$y);if($p.A -ge 128){$palette[$p.ToArgb()]=$p;if($e.Kind -eq 'Fire' -and (($p.R -gt $p.G*1.1 -and $p.B -gt $p.G*1.2) -or ($p.R -gt $p.G*1.2 -and $p.R -gt $p.B*1.2))){$cut=[math]::Max($cut,$y)}}}}
 $colors=@($palette.Values);$w=$original.Width+4;$h=$original.Height+4;$destDir='Assets/GameAssets/Reworked/GFX/Sprites/Environment/Animations/'+$e.Key;New-Item -ItemType Directory -Force $destDir | Out-Null
 for($f=0;$f -lt 3;$f++){
  $out=[System.Drawing.Bitmap]::new($w,$h,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  for($y=0;$y -lt $h;$y++){for($x=0;$x -lt $w;$x++){
   $ox=$x-2;$oy=$y-2
   if($f -eq 0 -or ($e.Kind -eq 'Fire' -and $oy -gt $cut) -or ($e.Kind -ne 'Fire' -and $oy -ge $original.Height-3)){
    if($ox -ge 0 -and $ox -lt $original.Width -and $oy -ge 0 -and $oy -lt $original.Height){$p=$original.GetPixel($ox,$oy);if($p.A -ge 128){$out.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(255,$p.R,$p.G,$p.B))}}
    continue
   }
   $px=[int][math]::Floor($refx+($ox-($native[0]+$native[2])/2)/$sx+$f*$cw+.5)
   $py=[int][math]::Floor($refbottom+($oy-$native[3])/$sy+.5)
   if($px -lt [math]::Floor($f*$cw) -or $px -ge [math]::Floor(($f+1)*$cw) -or $py -lt $rowTop -or $py -ge $rowEnd -or $px -ge $atlas.Width -or $py -ge $atlas.Height){continue}
   $p=$atlas.GetPixel($px,$py);if($p.A -lt 128){continue}
   $distance=1e9;$best=$colors[0];foreach($c in $colors){$d=([int]$p.R-$c.R)*([int]$p.R-$c.R)+([int]$p.G-$c.G)*([int]$p.G-$c.G)+([int]$p.B-$c.B)*([int]$p.B-$c.B);if($d -lt $distance){$best=$c;$distance=$d}}
   $out.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(255,$best.R,$best.G,$best.B))
  }}
  $out.Save((Join-Path $PWD ($destDir+'/'+$f+'.png')),[System.Drawing.Imaging.ImageFormat]::Png);$out.Dispose()
 }
 $original.Dispose()
}
$atlas.Dispose()
$board=[System.Drawing.Bitmap]::new(768,($manifest.Entries.Count*208));$g=[System.Drawing.Graphics]::FromImage($board);$g.Clear([System.Drawing.Color]::FromArgb(32,44,48));$g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor;$g.PixelOffsetMode=[System.Drawing.Drawing2D.PixelOffsetMode]::Half;$font=[System.Drawing.Font]::new('Arial',10)
for($i=0;$i -lt $manifest.Entries.Count;$i++){$e=$manifest.Entries[$i];for($f=0;$f -lt 3;$f++){$im=[System.Drawing.Bitmap]::new((Join-Path $PWD ('Assets/GameAssets/Reworked/GFX/Sprites/Environment/Animations/'+$e.Key+'/'+$f+'.png')));$g.DrawImage($im,[System.Drawing.Rectangle]::new($f*256+128-$im.Width*2,$i*208+170-$im.Height*4,$im.Width*4,$im.Height*4));$im.Dispose()};$g.DrawString($e.Key,$font,[System.Drawing.Brushes]::White,8,$i*208+186)}
$g.Dispose();$font.Dispose();$board.Save((Join-Path $PWD 'Documentation/Reworked/RoomAnimations/Frames.png'),[System.Drawing.Imaging.ImageFormat]::Png);$board.Dispose()
