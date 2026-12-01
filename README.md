# Truth Table Simulator

Windows Forms application targeting .NET Framework 4.7.2. Run `App/Truth Table Simulator.exe` with its `.exe.config` beside it, or open `Source/Truth Table Simulator.sln` in Visual Studio with the .NET desktop development workload, then build and run. No database or NuGet packages are required.

## Expressions

Variables are A–Z (case insensitive); constants are 0 and 1. At most ten different variables are allowed, producing up to 1,024 rows. Expressions are limited to 4,096 characters.

Operators, from highest to lowest precedence:

| Operation | Accepted forms |
| --- | --- |
| NOT | `~`, `!`, `¬` |
| AND | `∧`, `*`, `&`, adjacent values such as `AB` or `A(B)` |
| XOR | `^`, `⊕` |
| OR | `∨`, `+`, `\|` |
| Implication | `→`, `->`, `=>` |
| Biconditional | `↔`, `<->`, `<=>` |

Implication groups from the right: `A→B→C` means `A→(B→C)`. Parentheses override precedence. Output supports T/F, binary, or both. Long formulas wrap in the Expression column. Select **View full expression** above the results to read or copy the formula in a separate window. Sentence negation uses “It is not the case that (…)” so arbitrary wording retains its logical meaning.

## Saved data

**Save** and **Clear All** appear in the Home header. Save prompts for a project name. You can save a truth-table expression, two statements with a chosen logical operator, or both. Projects are saved on this PC under the current Windows user. Use My Projects to reopen or delete them. Saving an opened project updates that entry. Clear All starts a new project without deleting saved files.

Projects are XML files in `%LOCALAPPDATA%\TruthTableSimulator\Projects`. Feedback is saved in `%LOCALAPPDATA%\TruthTableSimulator\Feedback`; it is kept on this computer and is not sent to the developers. A rating is required. Failed writes leave the form contents intact.

## Regression checks

From a Visual Studio Developer PowerShell prompt in the `Source` folder:

```powershell
msbuild Tests\Tests.vbproj /t:Build /p:Configuration=Release
& .\Tests\bin\Tests.exe
```

The checks exercise the compiled application, including operator truth values and aliases, mixed-expression precedence, malformed input, implicit AND, limits, all output formats, local project updates and failed writes, feedback persistence, control initialization, reopening both project types, small-window layout, and button behavior.

The application executable is produced at `Source/Truth Table Simulator/bin/Release/Truth Table Simulator.exe`. Keep its `.exe.config` beside it. It requires Windows and .NET Framework 4.7.2 or later.
