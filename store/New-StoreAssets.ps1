[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $InputImage,
    [Parameter(Mandatory)][string] $OutputDirectory
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$source=[Drawing.Image]::FromFile((Resolve-Path -LiteralPath $InputImage).Path)
try{
    foreach($asset in @(
        @{Name='Square44x44Logo.png';Width=44;Height=44;Content=38},
        @{Name='Square150x150Logo.png';Width=150;Height=150;Content=126},
        @{Name='StoreLogo.png';Width=50;Height=50;Content=42},
        @{Name='Wide310x150Logo.png';Width=310;Height=150;Content=126}
    )){
        $image=[Drawing.Bitmap]::new($asset.Width,$asset.Height,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try{
            $graphics=[Drawing.Graphics]::FromImage($image)
            try{
                $graphics.Clear([Drawing.Color]::Transparent)
                $graphics.CompositingQuality=[Drawing.Drawing2D.CompositingQuality]::HighQuality
                $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.PixelOffsetMode=[Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $scale=[Math]::Min($asset.Content/$source.Width,$asset.Content/$source.Height)
                $width=[int][Math]::Round($source.Width*$scale);$height=[int][Math]::Round($source.Height*$scale)
                $left=[int][Math]::Floor(($asset.Width-$width)/2);$top=[int][Math]::Floor(($asset.Height-$height)/2)
                $graphics.DrawImage($source,[Drawing.Rectangle]::new($left,$top,$width,$height))
            }finally{$graphics.Dispose()}
            $image.Save((Join-Path $OutputDirectory $asset.Name),[Drawing.Imaging.ImageFormat]::Png)
        }finally{$image.Dispose()}
    }
}finally{$source.Dispose()}
