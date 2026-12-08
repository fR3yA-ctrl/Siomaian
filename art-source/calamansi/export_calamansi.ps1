$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$exportRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../game/assets/sprites/food'))
New-Item -ItemType Directory -Path $exportRoot -Force | Out-Null
$exporter = Get-Content (Join-Path $PSScriptRoot '../paper_boats/export_trays.ps1') -Raw
$code = [regex]::Match($exporter,"(?s)-TypeDefinition @'\r?\n(.*?)\r?\n'@").Groups[1].Value
if (-not $code) { throw 'Cannot locate the shared sprite exporter.' }
$code = $code.Replace('PaperBoatExport','CalamansiExport')
$palette = @'
static Color[] palette = new Color[] {
    Color.FromArgb(49,66,14), Color.FromArgb(75,99,20),
    Color.FromArgb(104,139,30), Color.FromArgb(143,177,47),
    Color.FromArgb(192,195,62), Color.FromArgb(220,210,49),
    Color.FromArgb(244,202,42), Color.FromArgb(250,224,119),
    Color.FromArgb(255,241,193)
};
'@
$code = [regex]::Replace($code,'(?s)static Color\[\] palette = new Color\[\] \{.*?\};',$palette)
# Windows PowerShell 5.1 and PowerShell 7 keep the drawing code in different assemblies.
$drawingAssemblies = if ($PSVersionTable.PSVersion.Major -ge 7) {
    @('System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.GdiPlus','System.Private.Windows.Core')
} else {
    @('System.Drawing')
}
Add-Type -ReferencedAssemblies $drawingAssemblies -TypeDefinition $code
$sourcePath = Join-Path $PSScriptRoot 'calamansi_sliced.png'
$mainOutput = Join-Path $exportRoot 'calamansi_half_16x14.png'
$smallOutput = Join-Path $exportRoot 'calamansi_half_12x10.png'
[CalamansiExport]::Export($sourcePath,$mainOutput,16,14)
[CalamansiExport]::Export($sourcePath,$smallOutput,12,10)

$preview = [System.Drawing.Bitmap]::new(432,216)
$graphics = [System.Drawing.Graphics]::FromImage($preview)
try {
    $graphics.Clear([System.Drawing.Color]::FromArgb(198,151,99))
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
    foreach ($entry in @(@($mainOutput,16,14,12,24),@($smallOutput,12,10,252,48))) {
        $spriteImage = [System.Drawing.Bitmap]::new([string]$entry[0])
        try {
            $rect = [System.Drawing.Rectangle]::new([int]$entry[3],[int]$entry[4],([int]$entry[1]*12),([int]$entry[2]*12))
            $graphics.DrawImage($spriteImage,$rect,0,0,$spriteImage.Width,$spriteImage.Height,[System.Drawing.GraphicsUnit]::Pixel)
        } finally { $spriteImage.Dispose() }
    }
    $preview.Save((Join-Path $PSScriptRoot 'calamansi_sliced_12x.png'),[System.Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $preview.Dispose() }

foreach ($outputPath in @($mainOutput,$smallOutput)) {
    $spriteImage = [System.Drawing.Bitmap]::new($outputPath)
    try {
        $colors = [System.Collections.Generic.HashSet[int]]::new()
        $partialAlpha = 0
        $transparent = 0
        for ($row=0; $row -lt $spriteImage.Height; $row++) {
            for ($column=0; $column -lt $spriteImage.Width; $column++) {
                $pixel = $spriteImage.GetPixel($column,$row)
                if ($pixel.A -gt 0) { [void]$colors.Add($pixel.ToArgb()) } else { $transparent++ }
                if ($pixel.A -gt 0 -and $pixel.A -lt 255) { $partialAlpha++ }
            }
        }
        [pscustomobject]@{File=$outputPath;Width=$spriteImage.Width;Height=$spriteImage.Height;OpaqueColors=$colors.Count;TransparentPixels=$transparent;PartialAlphaPixels=$partialAlpha}
    } finally { $spriteImage.Dispose() }
}
