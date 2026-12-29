#Requires -Version 7.2
# Run the C# and F# guide programs and check the type errors seen by F# consumers.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = (Get-Item "$PSScriptRoot/../..").FullName
$work = Join-Path $root "artifacts/guide-examples/$([IO.Path]::GetRandomFileName())"
$null = New-Item -ItemType Directory -Path $work
# Use the same console project settings as the standalone package consumers.
Copy-Item "$root/observations/test/PackageConsumers/Directory.Build.props" $work

function Write-Example {
  param([string] $Name, [string] $Program, [string] $Extension = 'fs', [string] $Reference)
  $directory = (New-Item -ItemType Directory -Path "$work/$Name").FullName
  $package = if ($Program.Contains('Indelvi.Observations.Numerics')) { 'Numerics' } else { 'Exchange' }
  if (!$Reference) {
    $library = "Indelvi.Observations.$package"
    $Reference = "observations/src/$library/$library.csproj"
  }
  $project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup Condition="'$Extension' == 'fs'">
    <Compile Include="Program.fs" />
    <PackageReference Include="Axiotypic.Statistics.FSharp" Condition="'$package' == 'Numerics'" />
    <PackageReference Include="Axiotypic.Values.FSharp" />
    <PackageReference Include="FSharp.Core" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="../../../../$Reference" />
  </ItemGroup>
</Project>
"@
  $path = "$directory/$Name.${Extension}proj"
  Set-Content -LiteralPath $path -Value $project
  Set-Content -LiteralPath "$directory/Program.$Extension" -Value $Program
  return $path
}

foreach ($guide in 'observations', 'measurement-plan', 'measurement-fsharp') {
  $text = Get-Content "$root/docs/$guide.md" -Raw
  $examples = [regex]::Matches($text, '(?ms)^```(csharp|fsharp)\r?\n(.*?)^```\r?$')
  if (!$examples.Count) { throw "No examples found in docs/$guide.md." }
  $index = 0
  foreach ($example in $examples) {
    $index++
    $extension = $example.Groups[1].Value -eq 'fsharp' ? 'fs' : 'cs'
    $program = $example.Groups[2].Value
    if ($guide -eq 'measurement-fsharp' -and $index -eq 1) { $timer = $program }
    $file = Write-Example -Name "$guide-$index" -Program $program -Extension $extension
    dotnet run --project $file
    if ($LASTEXITCODE) { throw "Example $index in docs/$guide.md failed." }
    Write-Output "Example $index of $($examples.Count) in docs/$guide.md ran."
  }
}

function Test-FSharpExpression {
  param(
    [string] $Name,
    [string] $Context,
    [string] $Valid,
    [string] $Invalid,
    [string] $Diagnostic,
    [string] $Reference
  )

  # Build the matching expression first. A broken reference or unrelated error must fail the check.
  $project = Write-Example -Name $Name -Program "$Context`n$Valid" -Reference $Reference
  dotnet build $project --verbosity quiet
  if ($LASTEXITCODE) { throw "The valid $Name expression must compile." }

  Set-Content -LiteralPath "$work/$Name/Program.fs" -Value "$Context`n$Invalid"
  $output = dotnet build $project --no-restore
  $failed = $LASTEXITCODE
  $errors = @([regex]::Matches($output -join "`n", 'error ([A-Z]+[0-9]+)') | ForEach-Object { $_.Groups[1].Value } |
      Sort-Object -Unique)
  if (!$failed -or $errors.Count -ne 1 -or $errors[0] -cne $Diagnostic) {
    $output | Write-Output
    throw "Expected only $Diagnostic for the invalid $Name expression, got '$errors'."
  }
  Write-Output "The compiler rejects the invalid $Name expression."
}

$line = 'let checkedUnit = UnitBindings.ofDecimal UnitBindings.minutes 90M<{0}>'
Test-FSharpExpression -Name Unit -Context $timer -Valid ($line -f 'minute') -Invalid ($line -f 's') -Diagnostic FS0001

$reference = 'elements/src/Indelvi.Elements.Observations/Indelvi.Elements.Observations.csproj'
$values = @'
open Indelvi.Elements
open Indelvi.Observations
open Indelvi.Speech

let word = WordId(100000000001UL)
let symbol = SpeechSymbol.VoicelessVelarPlosive
'@
Test-FSharpExpression -Name Identifier -Reference $reference -Context $values -Diagnostic FS0193 `
  -Valid 'let equal = word = WordId(100000000001UL)' -Invalid 'let equal = word = MeasureId(100000000001UL)'
Test-FSharpExpression -Name Symbol -Reference $reference -Context $values -Diagnostic FS0001 `
  -Valid 'let character : char = char symbol' -Invalid 'let character : char = symbol'
Test-FSharpExpression -Name Recording -Reference $reference -Context $values -Diagnostic FS0001 `
  -Valid 'let shape = typeof<Measure<Binary, WordId>>' -Invalid 'let shape = typeof<Measure<Count, WordId>>'

# The last expected failure must not set the exit code.
$global:LASTEXITCODE = 0
