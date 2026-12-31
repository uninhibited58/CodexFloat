$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$sizes=16,20,24,28,32,40,48,64,96,128,256
$stream=[IO.MemoryStream]::new()
$writer=[IO.BinaryWriter]::new($stream)
$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
$color=[Windows.Media.BrushConverter]::new().ConvertFromString('#0B796D')
foreach($n in $sizes){
 $visual=[Windows.Media.DrawingVisual]::new()
 $dc=$visual.RenderOpen()
 $dc.DrawRoundedRectangle($color,$null,[Windows.Rect]::new(0,0,$n,$n),$n*.27,$n*.27)
 $line=if($n -eq 16){'M2,8 L5,8 7,4 9,12 11,8 14,8'}else{'M5,20 L13,20 17,10 22,28 26,18 33,18'}
 $k=if($n -eq 16){1}else{$n/38}
 $dc.PushTransform([Windows.Media.ScaleTransform]::new($k,$k))
 $pen=[Windows.Media.Pen]::new([Windows.Media.Brushes]::White,([Math]::Max(1.8,2.6*$k)/$k))
 $pen.LineJoin='Round';$pen.StartLineCap='Round';$pen.EndLineCap='Round'
 $dc.DrawGeometry($null,$pen,[Windows.Media.Geometry]::Parse($line));$dc.Pop();$dc.Close()
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($visual)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $buf=[IO.MemoryStream]::new();$enc.Save($buf)
 $writer.Write([byte]($n%256));$writer.Write([byte]($n%256));$writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]32)
 $writer.Write([int]$buf.Length);$writer.Write([int]$offset)
 $pos=$stream.Position;$stream.Position=$offset;$writer.Write($buf.ToArray());$offset=$stream.Position;$stream.Position=$pos
 if($n -eq 128){[IO.File]::WriteAllBytes("$PSScriptRoot\docs\logo.png",$buf.ToArray())}
}
[IO.File]::WriteAllBytes("$PSScriptRoot\monitor.ico",$stream.ToArray())
$writer.Dispose()
