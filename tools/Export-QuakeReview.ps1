param(
    [Parameter(Mandatory)][string]$Source,
    [ValidateScript({ $_ -ge 0 })][decimal]$StartSeconds = 0
)
$ErrorActionPreference = 'Stop'
$inputFile = Get-Item -LiteralPath $Source
$formats = @{ '.wav' = 'wav'; '.mp3' = 'mp3'; '.m4a' = 'mov'; '.mp4' = 'mov' }
if ($inputFile -isnot [System.IO.FileInfo] -or !$formats.ContainsKey($inputFile.Extension)) {
    throw 'Choose a WAV, MP3, M4A or MP4 file.'
}

# Keep incomplete extracts outside both Unity and the listening folder.
$root = Split-Path -Parent $PSScriptRoot
$scratch = New-Item -ItemType Directory -Force -Path (Join-Path $root '.utmp/quake-review')
$name = 'quake-' + [guid]::NewGuid().ToString('N') + '.wav'
$tempFile = Join-Path $scratch.FullName $name
$start = [long]($StartSeconds * 44100)
$end = $start + 167580
try {
    # Seek by decoded sample after resampling. Input-side AAC seeking can truncate the clip.
    & ffmpeg -nostdin -v error -n -protocol_whitelist file -f $formats[$inputFile.Extension] `
        -i $inputFile.FullName -map 0:a:0 -map_metadata -1 -ac 2 -c:a pcm_s16le `
        -af "aresample=44100,atrim=start_sample=${start}:end_sample=$end,asetpts=N/SR/TB" $tempFile
    if ($LASTEXITCODE -ne 0) { throw 'Audio extraction failed.' }

    $info = & ffprobe -v error -show_entries stream=duration_ts,sample_rate,channels,codec_name -of json $tempFile
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect the extracted audio.' }
    $audio = ($info | ConvertFrom-Json).streams[0]
    if ($audio.codec_name -ne 'pcm_s16le' -or $audio.sample_rate -ne 44100 -or $audio.channels -ne 2) {
        throw 'Unexpected WAV format.'
    }
    if ($audio.duration_ts -ne 167580) {
        throw 'Choose a start time with at least 3.8 seconds of audio remaining.'
    }
    $reviews = New-Item -ItemType Directory -Force -Path (Join-Path $root 'reviews')
    Move-Item -LiteralPath $tempFile -Destination $reviews.FullName -PassThru
} finally {
    if (Test-Path -LiteralPath $tempFile) { Remove-Item -LiteralPath $tempFile }
}
