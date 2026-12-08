$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$assetRoot = $PSScriptRoot
$exportRoot = [System.IO.Path]::GetFullPath((Join-Path $assetRoot '../../game/assets/sprites/food'))
New-Item -ItemType Directory -Path $exportRoot -Force | Out-Null

# Windows PowerShell 5.1 and PowerShell 7 keep the drawing code in different assemblies.
$drawingAssemblies = if ($PSVersionTable.PSVersion.Major -ge 7) {
    @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core')
} else {
    @('System.Drawing')
}
Add-Type -ReferencedAssemblies $drawingAssemblies -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
public static class PaperBoatExport {
    static Color[] palette = new Color[] {
        Color.FromArgb(255,253,249), Color.FromArgb(247,243,234),
        Color.FromArgb(233,228,218), Color.FromArgb(215,209,199),
        Color.FromArgb(191,181,171), Color.FromArgb(165,150,140),
        Color.FromArgb(139,121,111), Color.FromArgb(110,93,84)
    };
    static Color FlatColor(Color input) {
        if(input.A < 128) return Color.Transparent;
        Color best = palette[0]; int bestDistance = int.MaxValue;
        foreach(Color c in palette) {
            int dr=input.R-c.R,dg=input.G-c.G,db=input.B-c.B;
            int distance=dr*dr+dg*dg+db*db;
            if(distance<bestDistance) {bestDistance=distance;best=c;}
        }
        return best;
    }
    public static void Export(string source, string output, int width, int height) {
        using(Bitmap original = new Bitmap(source)) {
            int left=original.Width,top=original.Height,right=-1,bottom=-1;
            for(int y=0;y<original.Height;y++) for(int x=0;x<original.Width;x++) {
                if(original.GetPixel(x,y).A < 128) continue;
                left=Math.Min(left,x); top=Math.Min(top,y);
                right=Math.Max(right,x); bottom=Math.Max(bottom,y);
            }
            if(right<left) throw new Exception("Source contains no opaque artwork.");
            using(Bitmap sprite=new Bitmap(width,height,PixelFormat.Format32bppArgb)) {
                for(int y=1;y<height-1;y++) for(int x=1;x<width-1;x++) {
                    int sx=left+Math.Min(right-left,(int)((x-0.5)*(right-left+1)/(width-2)));
                    int sy=top+Math.Min(bottom-top,(int)((y-0.5)*(bottom-top+1)/(height-2)));
                    sprite.SetPixel(x,y,FlatColor(original.GetPixel(sx,sy)));
                }
                sprite.Save(output,ImageFormat.Png);
            }
        }
    }
    public static void Preview(string boatFile, string stackFile, string output) {
        using(Bitmap boat=new Bitmap(boatFile)) using(Bitmap stack=new Bitmap(stackFile))
        using(Bitmap preview=new Bitmap(752,624,PixelFormat.Format32bppArgb))
        using(Graphics g=Graphics.FromImage(preview)) {
            g.Clear(Color.FromArgb(198,151,99));
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(boat,new Rectangle(8,24,736,272),0,0,boat.Width,boat.Height,GraphicsUnit.Pixel);
            g.DrawImage(stack,new Rectangle(56,328,640,272),0,0,stack.Width,stack.Height,GraphicsUnit.Pixel);
            preview.Save(output,ImageFormat.Png);
        }
    }
}
'@

$boatOutput = Join-Path $exportRoot 'paper_boat_empty_92x34.png'
$stackOutput = Join-Path $exportRoot 'paper_boat_stack_80x34.png'
[PaperBoatExport]::Export((Join-Path $assetRoot 'siomai_plate.png'),$boatOutput,92,34)
[PaperBoatExport]::Export((Join-Path $assetRoot 'siomai_plate_stack.png'),$stackOutput,80,34)
[PaperBoatExport]::Preview($boatOutput,$stackOutput,(Join-Path $assetRoot 'paper_boats_preview_8x.png'))
foreach ($outputPath in @($boatOutput,$stackOutput)) {
    $verifiedImage = [System.Drawing.Bitmap]::new($outputPath)
    try {
        $colors = [System.Collections.Generic.HashSet[int]]::new()
        $partialAlpha = 0
        for ($row = 0; $row -lt $verifiedImage.Height; $row++) {
            for ($column = 0; $column -lt $verifiedImage.Width; $column++) {
                $pixel = $verifiedImage.GetPixel($column,$row)
                if ($pixel.A -gt 0) { [void]$colors.Add($pixel.ToArgb()) }
                if ($pixel.A -gt 0 -and $pixel.A -lt 255) { $partialAlpha++ }
            }
        }
        [pscustomobject]@{File=$outputPath;Width=$verifiedImage.Width;Height=$verifiedImage.Height;OpaqueColors=$colors.Count;PartialAlphaPixels=$partialAlpha}
    } finally { $verifiedImage.Dispose() }
}
