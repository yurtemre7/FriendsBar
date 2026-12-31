<#
.SYNOPSIS
Checks that a Friends Bar file is the published one and, with -Rebuild, that it was
made from the public source code.

.DESCRIPTION
Without -Rebuild, the script compares your file with the one on GitHub Releases.
That shows that nobody changed it after it was published.

With -Rebuild, it also downloads the source code of the same version, builds the mod
with your own copy of PEAK and compares the code in both files. That needs PEAK and
the .NET SDK 10 or newer: https://dotnet.microsoft.com/en-us/download

Everything is written to a temporary folder, which is deleted at the end. Your file
and your game folder are only read. Your file is never started.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File verify.ps1

.EXAMPLE
powershell -ExecutionPolicy Bypass -File verify.ps1 -File "$HOME\Downloads\FriendsBar-manual-install.zip" -Rebuild
#>
param(
    # The mod's .dll, or a zip that has it inside. Default: the one in the PEAK folder.
    [string]$File,
    # The folder with PEAK.exe.
    [string]$PeakFolder = "${env:ProgramFiles(x86)}\Steam\steamapps\common\PEAK",
    # Also build the mod from its source code and compare.
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue' # Downloads are very slow with the progress bar.
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem

$repository = 'https://github.com/yurtemre7/FriendsBar'
$dllName = 'yurtemre7.FriendsBar.dll'

# Compares what the game can run in two .dll files. Up to version 0.8.1, two builds of the
# same source don't have the same hash, because the files have debug data inside, which is
# compressed differently on each computer.
$compareProgram = @'
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

using var yours = new PEReader(File.OpenRead(args[0]));
using var built = new PEReader(File.OpenRead(args[1]));
var a = yours.GetMetadataReader();
var b = built.GetMetadataReader();
var differences = new List<string>();

// Without this flag, a file could hold machine code that isn't compared here.
if (yours.PEHeaders.CorHeader!.Flags != built.PEHeaders.CorHeader!.Flags || (yours.PEHeaders.CorHeader.Flags & CorFlags.ILOnly) == 0)
    differences.Add("the kind of code in the file");

// Classes, names, texts, attributes and what the mod uses from other files.
if (!Metadata(yours, a).SequenceEqual(Metadata(built, b)))
    differences.Add("names, texts or references");

var methodsA = a.MethodDefinitions.ToDictionary(h => MetadataTokens.GetRowNumber(h), h => Body(yours, a, h));
var methodsB = b.MethodDefinitions.ToDictionary(h => MetadataTokens.GetRowNumber(h), h => Body(built, b, h));
foreach (var (row, body) in methodsA)
    if (!methodsB.TryGetValue(row, out var other) || !body.SequenceEqual(other))
        differences.Add("method " + Name(a, row));
if (methodsA.Count != methodsB.Count)
    differences.Add($"the number of methods, {methodsA.Count} and {methodsB.Count}");

if (!Constants(yours, a).SequenceEqual(Constants(built, b)))
    differences.Add("built-in data");
if (!Resources(yours).SequenceEqual(Resources(built)))
    differences.Add("embedded files");

Console.WriteLine($"  Compared {methodsA.Count} methods.");
foreach (var difference in differences.Take(10))
    Console.WriteLine("  Different: " + difference);
if (differences.Count > 10)
    Console.WriteLine($"  ... and {differences.Count - 10} more.");
return differences.Count == 0 ? 0 : 3; // 1 would also mean that this program didn't build.

// The tables without the positions of code and data in the file, which move when the
// debug data has another size, and without the ID that each build gets.
static byte[] Metadata(PEReader file, MetadataReader reader)
{
    var bytes = file.GetMetadata().GetContent().ToArray();
    foreach (var table in new[] { TableIndex.MethodDef, TableIndex.FieldRva })
        for (var row = 0; row < reader.GetTableRowCount(table); row++)
            Array.Clear(bytes, reader.GetTableMetadataOffset(table) + row * reader.GetTableRowSize(table), 4);
    var id = MetadataTokens.GetHeapOffset(reader.GetModuleDefinition().Mvid);
    Array.Clear(bytes, reader.GetHeapMetadataOffset(HeapIndex.Guid) + (id - 1) * 16, 16);
    return bytes;
}

static byte[] Body(PEReader file, MetadataReader reader, MethodDefinitionHandle handle)
{
    var address = reader.GetMethodDefinition(handle).RelativeVirtualAddress;
    if (address == 0)
        return [];
    var size = file.GetMethodBody(address).Size;
    return file.GetSectionData(address).GetContent(0, size).ToArray();
}

static byte[] Constants(PEReader file, MetadataReader reader)
{
    var all = new List<byte>();
    foreach (var handle in reader.FieldDefinitions)
    {
        var field = reader.GetFieldDefinition(handle);
        var address = field.GetRelativeVirtualAddress();
        if (address == 0)
            continue;
        var signature = reader.GetBlobReader(field.Signature);
        signature.ReadSignatureHeader();
        var size = signature.ReadSignatureTypeCode() switch
        {
            SignatureTypeCode.Boolean or SignatureTypeCode.SByte or SignatureTypeCode.Byte => 1,
            SignatureTypeCode.Char or SignatureTypeCode.Int16 or SignatureTypeCode.UInt16 => 2,
            SignatureTypeCode.Int32 or SignatureTypeCode.UInt32 or SignatureTypeCode.Single => 4,
            SignatureTypeCode.Int64 or SignatureTypeCode.UInt64 or SignatureTypeCode.Double => 8,
            SignatureTypeCode.TypeHandle => reader.GetTypeDefinition((TypeDefinitionHandle)signature.ReadTypeHandle()).GetLayout().Size,
            var other => throw new NotSupportedException($"Can't compare built-in data of the type {other}."),
        };
        all.AddRange(file.GetSectionData(address).GetContent(0, size));
    }
    return [.. all];
}

static byte[] Resources(PEReader file)
{
    var place = file.PEHeaders.CorHeader!.ResourcesDirectory;
    return place.Size == 0 ? [] : [.. file.GetSectionData(place.RelativeVirtualAddress).GetContent(0, place.Size)];
}

static string Name(MetadataReader reader, int row)
{
    var method = reader.GetMethodDefinition(MetadataTokens.MethodDefinitionHandle(row));
    return reader.GetString(reader.GetTypeDefinition(method.GetDeclaringType()).Name) + "." + reader.GetString(method.Name);
}
'@

function Get-DllFromZip([string]$Zip, [string]$Destination) {
    $archive = [IO.Compression.ZipFile]::OpenRead($Zip)
    try {
        $entries = @($archive.Entries | Where-Object { $_.Name -eq $dllName })
        if ($entries.Count -ne 1) { throw "$Zip should have one $dllName inside, but it has $($entries.Count)." }
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entries[0], $Destination)
    }
    finally { $archive.Dispose() }
}

function Get-Download([string]$Url, [string]$Destination) {
    try { Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $Destination }
    catch { throw "Couldn't download $Url. $($_.Exception.Message)" }
}

$work = Join-Path ([IO.Path]::GetTempPath()) ('FriendsBar-verify-' + [Guid]::NewGuid().ToString('N'))
$exitCode = 2
try {
    New-Item -ItemType Directory $work | Out-Null

    if (-not $File) { $File = Join-Path $PeakFolder "BepInEx\plugins\$dllName" }
    if (-not (Test-Path -LiteralPath $File -PathType Leaf)) {
        throw "There is no file $File. Use -File to say where your .dll or zip is."
    }
    $File = (Resolve-Path -LiteralPath $File).ProviderPath
    $dll = Join-Path $work 'yours.dll'
    if ([IO.Path]::GetExtension($File) -eq '.zip') { Get-DllFromZip $File $dll }
    else { Copy-Item -LiteralPath $File $dll }

    # Such as 0.8.2. Up to 0.8.1, the commit that was checked out for the build follows, after a plus.
    $stamp = [Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion
    if ($stamp -notmatch '^(\d+\.\d+\.\d+)(?:\+([0-9a-f]{40}))?$') { throw "$File isn't a Friends Bar release. Its version is '$stamp'." }
    $version = $Matches[1]
    $commit = $Matches[2]
    $hash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash.ToLowerInvariant()

    Write-Host "File:       $File"
    Write-Host "Version:    $version"
    Write-Host "SHA-256:    $hash  ($dllName)"
    Write-Host "VirusTotal: https://www.virustotal.com/gui/file/$hash"
    Write-Host ''

    Write-Host "1. Comparing with version $version on GitHub Releases"
    $zip = Join-Path $work 'published.zip'
    $published = Join-Path $work 'published.dll'
    Get-Download "$repository/releases/download/v$version/emredev-FriendsBar-$version.zip" $zip
    Get-DllFromZip $zip $published
    $isPublished = (Get-FileHash -LiteralPath $published -Algorithm SHA256).Hash -eq $hash
    if ($isPublished) { Write-Host '  OK: your file is exactly the published one.' -ForegroundColor Green }
    else { Write-Host "  WARNING: your file is NOT the published one. Don't use it." -ForegroundColor Red }
    $exitCode = [int](-not $isPublished)

    if ($Rebuild) {
        Write-Host ''
        Write-Host "2. Building version $version from its source code"
        $exitCode = 2
        if (-not (Test-Path -LiteralPath (Join-Path $PeakFolder 'PEAK_Data/Managed/Assembly-CSharp.dll'))) {
            throw "PEAK isn't in $PeakFolder. Use -PeakFolder to say where PEAK.exe is."
        }
        if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
            throw 'Building needs the .NET SDK 10 or newer: https://dotnet.microsoft.com/en-us/download'
        }
        $sourceZip = Join-Path $work 'source.zip'
        $source = Join-Path $work 'source'
        Get-Download "$repository/archive/refs/tags/v$version.zip" $sourceZip
        [IO.Compression.ZipFile]::ExtractToDirectory($sourceZip, $source)
        $project = (Get-ChildItem -LiteralPath $source -Directory | Select-Object -First 1).FullName

        $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        $env:DOTNET_NOLOGO = '1'
        $options = @('build', 'src/FriendsBar', '-c', 'Release', '-v', 'quiet', '--disable-build-servers',
            '-p:RunThunderPipePackAfterBuild=false', "-p:PEAKGameRootDir=$($PeakFolder.TrimEnd('\', '/'))/")
        # The commit is only a label in the file. A build from a downloaded zip doesn't know it.
        if ($commit) { $options += "-p:SourceRevisionId=$commit" }
        # Newer compilers make different code from the same source. Up to 0.8.1, the project
        # didn't choose one, so this adds the one that those versions were built with.
        if (-not (Select-String -LiteralPath (Join-Path $project 'Directory.Build.targets') -Pattern 'Microsoft.Net.Compilers.Toolset' -SimpleMatch -Quiet)) {
            $compiler = Join-Path $work 'compiler.targets'
            Set-Content -LiteralPath $compiler -Encoding UTF8 -Value '<Project><ItemGroup><PackageReference Include="Microsoft.Net.Compilers.Toolset" Version="5.0.0" PrivateAssets="all" /></ItemGroup></Project>'
            $options += "-p:CustomBeforeMicrosoftCommonTargets=$compiler"
        }
        Push-Location $project
        try { & dotnet $options | Out-Host }
        finally { Pop-Location }
        if ($LASTEXITCODE -ne 0) { throw "The build failed. If PEAK was updated after version $version came out, its files may not fit anymore." }

        $built = Join-Path $project "artifacts/bin/FriendsBar/release/$dllName"
        $builtHash = (Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash.ToLowerInvariant()
        Write-Host "  SHA-256 of the build: $builtHash"

        # In a folder of its own, so that the project's settings don't apply to it.
        $compare = Join-Path $work 'compare'
        New-Item -ItemType Directory $compare | Out-Null
        Set-Content -LiteralPath (Join-Path $compare 'compare.cs') -Value $compareProgram -Encoding UTF8
        $framework = "net$((& dotnet --version).Split('.')[0]).0"
        Set-Content -LiteralPath (Join-Path $compare 'compare.csproj') -Encoding UTF8 -Value "<Project Sdk=`"Microsoft.NET.Sdk`"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>$framework</TargetFramework><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>"
        Push-Location $compare
        try { & dotnet run -- $dll $built | Out-Host }
        finally { Pop-Location }

        if ($LASTEXITCODE -eq 0) {
            if ($builtHash -eq $hash) { Write-Host '  OK: the build is exactly your file.' -ForegroundColor Green }
            else { Write-Host '  OK: the code in your file is the same as in the public source.' -ForegroundColor Green }
            $exitCode = [int](-not $isPublished)
        }
        elseif ($LASTEXITCODE -eq 3) {
            Write-Host '  WARNING: the code is NOT the same as in the public source.' -ForegroundColor Red
            Write-Host "  A PEAK update since version $version can also cause this."
            $exitCode = 1
        }
        else { throw "The comparison didn't work." }
    }
}
catch {
    Write-Host "Stopped: $($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 2
}
finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
exit $exitCode
