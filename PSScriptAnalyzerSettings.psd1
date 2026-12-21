# Rules for eng/Test-PowerShell.ps1. The PowerShell extension for Visual Studio Code reads this file too.
# Every default rule is on. The rules below are off by default and hold scripts to .editorconfig and the
# existing brace style. PSUseConsistentIndentation stays off because it rejects aligned continuation lines.
@{
  Rules = @{
    PSAvoidLongLines = @{
      Enable = $true
      MaximumLineLength = 120
    }
    PSAvoidSemicolonsAsLineTerminators = @{
      Enable = $true
    }
    PSPlaceCloseBrace = @{
      Enable = $true
      IgnoreOneLineBlock = $true
      NewLineAfter = $false
      NoEmptyLineBefore = $true
    }
    PSPlaceOpenBrace = @{
      Enable = $true
      IgnoreOneLineBlock = $true
      NewLineAfter = $true
      OnSameLine = $true
    }
    PSUseConsistentWhitespace = @{
      Enable = $true
    }
    PSUseCorrectCasing = @{
      Enable = $true
    }
  }
}
