$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$repo = Split-Path $PSScriptRoot -Parent
$iconPath = Join-Path $repo 'src/ConsoleUARTPro/ConsoleUARTPro.ico'
$sizes = @(16,24,32,48,64,128,256)
$frames = @()
foreach ($size in $sizes) {
  $bmp = [System.Drawing.Bitmap]::new($size,$size,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.ScaleTransform($size/64.0,$size/64.0)
  $bg = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255,19,30,46))
  $cyan = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(255,65,220,240),3)
  $g.FillRectangle($bg,3,3,58,58)
  $g.DrawRectangle($cyan,15,15,34,34)
  foreach($p in @(20,28,36,44)) {
    $g.DrawLine($cyan,8,$p,15,$p); $g.DrawLine($cyan,49,$p,56,$p)
    $g.DrawLine($cyan,$p,8,$p,15); $g.DrawLine($cyan,$p,49,$p,56)
  }
  $g.DrawLines($cyan,[System.Drawing.PointF[]]@([System.Drawing.PointF]::new(19,34),[System.Drawing.PointF]::new(25,34),[System.Drawing.PointF]::new(25,24),[System.Drawing.PointF]::new(34,24),[System.Drawing.PointF]::new(34,40),[System.Drawing.PointF]::new(40,40),[System.Drawing.PointF]::new(40,30),[System.Drawing.PointF]::new(45,30)))
  $ms = [System.IO.MemoryStream]::new()
  $bmp.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png)
  $frames += ,($ms.ToArray())
  $ms.Dispose(); $cyan.Dispose(); $bg.Dispose(); $g.Dispose(); $bmp.Dispose()
}
$w = [System.IO.BinaryWriter]::new([System.IO.File]::Create($iconPath))
try {
  $w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
  $offset = 6 + 16*$sizes.Count
  for($i=0;$i -lt $sizes.Count;$i++){
    $dimension = [byte]($sizes[$i] % 256)
    $w.Write($dimension); $w.Write($dimension); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$frames[$i].Length); $w.Write([UInt32]$offset)
    $offset += $frames[$i].Length
  }
  foreach($frame in $frames){$w.Write([byte[]]$frame)}
}finally{$w.Dispose()}
Write-Host "Created multi-resolution UART icon: $iconPath"
