#Requires -Version 7.2
# Run the complete C# and F# programs in the guides and check that F# rejects a unit mismatch.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = (Get-Item "$PSScriptRoot/../..").FullName
$work = Join-Path $root "artifacts/guide-examples/$([IO.Path]::GetRandomFileName())"
$null = New-Item -ItemType Directory -Path $work
# Use the same console project settings as the standalone package consumers.
Copy-Item "$root/observations/test/PackageConsumers/Directory.Build.props" $work

function Write-Example {
  param([string] $Name, [string] $Program, [string] $Extension = 'fs')
  $directory = (New-Item -ItemType Directory -Path "$work/$Name").FullName
  $package = if ($Program.Contains('Indelvi.Observations.Numerics')) { 'Numerics' } else { 'Exchange' }
  $library = "Indelvi.Observations.$package"
  $project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup Condition="'$Extension' == 'fs'">
    <Compile Include="Program.fs" />
    <PackageReference Include="Axiotypic.Statistics.FSharp" Condition="'$package' == 'Numerics'" />
    <PackageReference Include="Axiotypic.Values.FSharp" />
    <PackageReference Include="FSharp.Core" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="../../../../observations/src/$library/$library.csproj" />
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

# The minutes binding expects decimal<minute>. The same line with minutes must build, so that no other fault in it
# can pass for the unit mismatch.
$line = 'let checkedUnit = UnitBindings.ofDecimal UnitBindings.minutes 90M<{0}>'
$valid = Write-Example -Name 'Match' -Program "$timer`n$($line -f 'minute')"
dotnet build $valid
if ($LASTEXITCODE) { throw 'Matching units must build.' }
$invalid = Write-Example -Name 'Mismatch' -Program "$timer`n$($line -f 's')"
$output = dotnet build $invalid
$failed = $LASTEXITCODE
$errors = @([regex]::Matches($output -join "`n", 'error ([A-Z]+[0-9]+)') | ForEach-Object { $_.Groups[1].Value } |
    Sort-Object -Unique)
if (!$failed -or "$errors" -cne 'FS0001') {
  $output | Write-Output
  throw "Expected only FS0001 for mismatched units, not '$errors'."
}
Write-Output 'The compiler rejects a unit mismatch.'
# The build that had to fail must not set the exit code.
$global:LASTEXITCODE = 0
