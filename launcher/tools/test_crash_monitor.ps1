$ErrorActionPreference = 'Stop'
$launcher = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testRoot = [IO.Path]::GetFullPath((Join-Path $tempRoot ('openportroid-crash-test-' + [guid]::NewGuid().ToString('N'))))
if (-not $testRoot.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe test directory' }
New-Item -ItemType Directory -Path $testRoot | Out-Null
$oldRoot = $env:OP_TEST_ROOT
$oldMark = $env:OP_TEST_MARK
try {
    $env:OP_TEST_ROOT = $testRoot
    $env:OP_TEST_MARK = Join-Path $testRoot 'prompt.txt'
    $source = [IO.File]::ReadAllText((Join-Path $launcher 'src\CrashMonitor.cs'))
    $old = 'static string Root { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenPortroid", "CrashReports", GameId); } }'
    if (-not $source.Contains($old)) { throw 'Crash monitor storage declaration changed' }
    $source = $source.Replace($old, 'static string Root { get { return Environment.GetEnvironmentVariable("OP_TEST_ROOT"); } }')
    $source = $source.Replace('Path.Combine(Path.GetTempPath(), "AO2CrashWatcher")', 'Path.Combine(Environment.GetEnvironmentVariable("OP_TEST_ROOT"), "watchers")')
    $testSource = Join-Path $testRoot 'CrashMonitor.cs'
    [IO.File]::WriteAllText($testSource, $source, (New-Object Text.UTF8Encoding($false)))
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $exe = Join-Path $testRoot 'test.exe'
    & $compiler /nologo /target:exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/out:$exe" $testSource (Join-Path $PSScriptRoot 'test_crash_monitor.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile crash monitor test' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Crash monitor test failed' }
    $reportTest = Join-Path $testRoot 'report-test.exe'
    & $compiler /nologo /target:exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll "/out:$reportTest" (Join-Path $launcher 'src\ProblemReport.cs') (Join-Path $PSScriptRoot 'test_problem_report.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile report packaging test' }
    & $reportTest
    if ($LASTEXITCODE -ne 0) { throw 'Report packaging test failed' }
    $translations = Join-Path $testRoot 'translations-test.exe'
    $translationSources = @((Join-Path $launcher 'src\Text.cs'), (Join-Path $PSScriptRoot 'test_report_translations.cs'))
    $languages = @('en', 'ru', 'fr', 'de', 'es', 'it')
    $ptSource = Join-Path $launcher 'src\TextPt.cs'
    if (Test-Path -LiteralPath $ptSource) { $translationSources += $ptSource; $languages += 'pt' }
    & $compiler /nologo /target:exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "/out:$translations" $translationSources
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile translation test' }
    & $translations $languages
    if ($LASTEXITCODE -ne 0) { throw 'Translation test failed' }
} finally {
    $env:OP_TEST_ROOT = $oldRoot
    $env:OP_TEST_MARK = $oldMark
    # Clean only known test subdirectories; running watcher executables may be left in temp.
    foreach ($sub in @('pending', 'seen', 'watchers', 'logs')) {
        $directory = Join-Path $testRoot $sub
        if (Test-Path -LiteralPath $directory) {
            Get-ChildItem -LiteralPath $directory -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force -ErrorAction SilentlyContinue }
            Remove-Item -LiteralPath $directory -Force -ErrorAction SilentlyContinue
        }
    }
    foreach ($file in @('CrashMonitor.cs', 'test.exe', 'report-test.exe', 'translations-test.exe', 'prompt.txt', 'crash_20261203_120000_pid42.txt', 'crash_20261203_120000_pid42.dmp', 'crash_20261203_120001_pid43.txt', 'crash_20261203_120001_pid43.dmp')) {
        Remove-Item -LiteralPath (Join-Path $testRoot $file) -Force -ErrorAction SilentlyContinue
    }
    Remove-Item -LiteralPath $testRoot -Force -ErrorAction SilentlyContinue
}
