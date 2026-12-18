[CmdletBinding(DefaultParameterSetName = 'Capture')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Capture')]
    [string]$GameDirectory,

    [Parameter(ParameterSetName = 'Capture')]
    [ValidateRange(1, 300)]
    [int]$TimeoutSeconds = 30,

    [Parameter(Mandatory, ParameterSetName = 'Read')]
    [string]$TracePath
)

$ErrorActionPreference = 'Stop'

function Read-NewTrace {
    param([string]$Path, [datetime]$PreviousWrite)

    if ([IO.File]::GetLastWriteTimeUtc($Path) -le $PreviousWrite) {
        return
    }
    try {
        # The renderer keeps the stream open until the capture is complete.
        $stream = [IO.File]::Open($Path, 'Open', 'Read', 'None')
    }
    catch [IO.IOException] {
        return
    }
    try {
        $reader = [IO.StreamReader]::new($stream)
        try {
            $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }
    }
    finally {
        $stream.Dispose()
    }
}

if ($PSCmdlet.ParameterSetName -eq 'Capture') {
    $directory = (Resolve-Path -LiteralPath $GameDirectory).ProviderPath
    $TracePath = Join-Path $directory 'frame_trace.txt'
    $previous = [IO.File]::GetLastWriteTimeUtc($TracePath)
    $trigger = Join-Path $directory 'capture.trigger'
    if ([IO.File]::Exists($trigger)) {
        throw "A capture request is already pending in $directory."
    }
    $file = [IO.File]::Open($trigger, 'CreateNew', 'Write', 'None')
    $file.Dispose()
    $timer = [Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 200
        $trace = Read-NewTrace $TracePath $previous
    } until ($trace -or $timer.Elapsed.TotalSeconds -ge $TimeoutSeconds)
    if (-not $trace) {
        throw "No completed trace appeared in $directory. Check the running game's working directory."
    }
}
else {
    $trace = Get-Content -LiteralPath $TracePath -Raw
}

$drawPattern = '(?m)^draw (?<draw>\d+):[^\r\n]*\bps (?<hash>[0-9a-fA-F]{16})\b'
$draws = [regex]::Matches($trace, $drawPattern)
$candidates = @(
    for ($index = 0; $index -lt $draws.Count; $index++) {
        $draw = $draws[$index]
        $end = if ($index + 1 -lt $draws.Count) { $draws[$index + 1].Index } else { $trace.Length }
        $block = $trace.Substring($draw.Index, $end - $draw.Index)
        $marker = [regex]::Match($block, 'HDR tonemap candidate: draw \d+ ps [0-9a-fA-F]{16} scene (?<scene>[0-9a-fA-F]{8})[^\r\n]*')

        # Older builds lack the marker. Match the documented FP16 scene,
        # resolved bloom, one-row LUT and exposure constant on an SDR draw.
        $inputs = [regex]::Matches($block, '(?m)^\s+ps tex\d+ fetch \d+: base (?<address>[0-9a-fA-F]{8}) fmt (?<fmt>\d+) (?<w>\d+)x(?<h>\d+) [^\r\n]+')
        $scene = $inputs | Where-Object {
            $_.Groups['fmt'].Value -eq '32' -and $_.Value.EndsWith(' RESOLVED') -and
            [int]$_.Groups['h'].Value -ge 360 -and [int]$_.Groups['w'].Value -ge 640
        } | Select-Object -First 1
        $bloom = $inputs | Where-Object {
            $scene -and $_.Value.EndsWith(' RESOLVED') -and
            [int]$_.Groups['h'].Value -gt 1 -and [int]$_.Groups['h'].Value -lt [int]$scene.Groups['h'].Value -and
            [int]$_.Groups['w'].Value -lt [int]$scene.Groups['w'].Value
        } | Select-Object -First 1
        $lut = $inputs | Where-Object { $_.Groups['w'].Value -eq '256' -and $_.Groups['h'].Value -eq '1' } |
            Select-Object -First 1
        $signature = $scene -and $bloom -and $lut -and $block -match '(?m)^\s+rt0 base \d+ fmt 0\b' -and
            $block -match '(?m)^\s+ps c3 ='
        if ($signature -or $marker.Success) {
            $hash = $draw.Groups['hash'].Value.ToUpperInvariant()
            $evidence = if ($marker.Success -and $marker.Value.EndsWith(' auto match')) {
                'Renderer automatic match'
            }
            elseif ($signature) {
                'Scene, bloom, LUT and exposure'
            }
            else {
                'Renderer marker'
            }
            [pscustomobject]@{
                Draw = [int]$draw.Groups['draw'].Value
                ShaderHash = $hash
                SceneAddress = if ($marker.Success) { $marker.Groups['scene'].Value } else { $scene.Groups['address'].Value }
                Evidence = $evidence
                Argument = "--ao2_hdr_tonemap_shader=$hash"
            }
        }
    }
)

if (-not $candidates.Count) {
    Write-Warning "No tone-map candidate found in $TracePath. Capture a single-player frame with visible gameplay."
    return
}

$rank = @{
    'Renderer automatic match' = 0
    'Scene, bloom, LUT and exposure' = 1
    'Renderer marker' = 2
}
$candidates | Sort-Object @{ Expression = { $rank[$_.Evidence] } }, Draw
