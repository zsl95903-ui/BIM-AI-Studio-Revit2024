[CmdletBinding()]
param([string]$RevitDir='C:\Program Files\Autodesk\Revit 2024',[string]$ChannelRoot)
$ErrorActionPreference='Stop'
$channel=''
$variant='standalone'
if ($ChannelRoot) {
    $channel=(Resolve-Path (Join-Path $ChannelRoot 'adapters/revit2024')).Path
    $variant='connected'
}
$base=Join-Path $PSScriptRoot "artifacts/$variant"
$out=Join-Path $base 'package'
function Build-Component([string]$project,[string]$folder) {
    $file=Join-Path $PSScriptRoot $project
    $obj=Join-Path $base ('obj\'+[IO.Path]::GetFileNameWithoutExtension($file)+'\')
    dotnet build $file -c Release -o $folder "-p:BaseIntermediateOutputPath=$obj" "-p:RevitDir=$RevitDir" "-p:ChannelDir=$channel" "-p:ProductDll=$out\BimBatch2024.dll" "-p:PathMap=$PSScriptRoot=/_/revit2024" -p:DebugType=None -p:DebugSymbols=false -v:q
    if ($LASTEXITCODE -ne 0) { throw "Build failed $project" }
}
Build-Component 'BimBatch2024.csproj' $out
Build-Component 'BimBatch2024.Attachments.csproj' "$out\AttachmentWorker"
Build-Component 'runtime2024\BimBatch2024.Reference.csproj' "$out\ReferenceRuntime"
New-Item -ItemType Directory -Force "$base/tests" | Out-Null
Copy-Item "$out/BimBatch2024.dll" "$base/tests/BimBatch2024.dll" -Force
Build-Component 'BimBatch2024.Tests.csproj' "$base\tests"
foreach ($name in 'Install.ps1','Connect-ChineseLibrary.ps1','CHINESE-LIBRARY.md','README.md','THIRD-PARTY-NOTICES.md','sample.csv','native-example.json','LICENSE','NOTICE') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination $out -Force
}
if ($channel) {
    foreach ($name in 'Read-DrawingRegion.ps1','DrawingIndex.cjs','V31.md','MCP-1.1.md','New-McpConfig.ps1','Invoke-Agent.ps1','Ask-RevitAgent.ps1','Revit2024.Mcp.cjs','AGENT-BRIDGE.md','AGENT-DIALOGUE.md','sdk.cjs') {
        Copy-Item -LiteralPath (Join-Path $channel $name) -Destination $out -Force
    }
    Copy-Item "$ChannelRoot/core/Channel.cjs" $out -Force
    node --test "$channel/Revit2024.Mcp.test.cjs" "$channel/DrawingIndex.test.cjs"
    if ($LASTEXITCODE -ne 0) { throw 'MCP regression failed' }
}
Copy-Item "$out/BimBatch2024.dll" "$base/tests/BimBatch2024.dll" -Force
if ((Get-FileHash "$out/BimBatch2024.dll").Hash -ne (Get-FileHash "$base/tests/BimBatch2024.dll").Hash) {throw 'Stale host DLL'}
$previous=$env:BIM_CHANNEL_TEST
try {
    if ($channel) { $env:BIM_CHANNEL_TEST=(Resolve-Path "$ChannelRoot/test").Path }
    & "$base/tests/BimBatch2024.Tests.exe"
} finally { $env:BIM_CHANNEL_TEST=$previous }
if ($LASTEXITCODE -ne 0) { throw 'Host regression failed' }
Write-Output "Package ready at $out"
