#Requires -Version 7.2
# Build and run each complete F# program in the guide, and check that the compiler rejects a unit mismatch.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = (Get-Item "$PSScriptRoot/../..").FullName
$guide = Get-Content "$root/docs/measurement-fsharp.md" -Raw
$examples = @([regex]::Matches($guide, '(?ms)^```fsharp\r?\n(.*?)^```') | ForEach-Object { $_.Groups[1].Value })
if (!$examples) { throw 'The guide has no F# example.' }

$work = Join-Path $root "artifacts/guide-examples/$([IO.Path]::GetRandomFileName())"
$library = "$root/observations/src/Indelvi.Observations.Numerics/Indelvi.Observations.Numerics.csproj"
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <IsPackable>false</IsPackable>
    <!-- Test the language that a consumer gets. -->
    <LangVersion>latest</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="Program.fs" />
    <ProjectReference Include="$library" />
    <PackageReference Include="Axiotypic.Numerics.FSharp" />
    <PackageReference Include="Axiotypic.Values.FSharp" />
    <PackageReference Include="FSharp.Core" />
  </ItemGroup>
</Project>
"@

function Write-Example {
  param([string] $Name, [string] $Program)
  $directory = (New-Item -ItemType Directory -Path "$work/$Name").FullName
  Set-Content -LiteralPath "$directory/$Name.fsproj" -Value $project
  Set-Content -LiteralPath "$directory/Program.fs" -Value $Program
  return "$directory/$Name.fsproj"
}

for ($index = 0; $index -lt $examples.Count; $index++) {
  $file = Write-Example "Example$($index + 1)" $examples[$index]
  dotnet run --project $file
  if ($LASTEXITCODE) { throw "Example $($index + 1) in docs/measurement-fsharp.md failed." }
  Write-Output "Example $($index + 1) of $($examples.Count) ran."
}

# The minutes binding expects decimal<minute>. The same line with minutes must build, so that no other fault in it
# can pass for the unit mismatch.
$line = 'let checkedUnit = UnitBindings.ofDecimal UnitBindings.minutes 90M<{0}>'
$valid = Write-Example 'Match' "$($examples[0])`n$($line -f 'minute')"
dotnet build $valid
if ($LASTEXITCODE) { throw 'Matching units must build.' }
$invalid = Write-Example 'Mismatch' "$($examples[0])`n$($line -f 's')"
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
