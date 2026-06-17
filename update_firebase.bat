@echo off
REM Batch Firebase Integration Update Script
REM This script uses PowerShell to update all remaining level files

powershell -NoProfile -Command ^
"^
$files = @( ^
    'lvl6mech.cs', 'lvl7mech.cs', 'lvl8mech.cs', 'lvl9mech.cs', ^
    'lvl11mech.cs', 'lvl12mech.cs', 'lvl13mech.cs', 'lvl14.cs', ^
    'boss game mecha.cs', 'boss2.cs' ^
); ^
^
$configs = @{ ^
    'lvl6mech.cs' = @{id='lvl6'; prefix='Lvl6'; alt_prefix='Lvl6'}; ^
    'lvl7mech.cs' = @{id='lvl7'; prefix='Lvl7'; alt_prefix='Lvl7'}; ^
    'lvl8mech.cs' = @{id='lvl8'; prefix='Lvl8'; alt_prefix='Lvl8'}; ^
    'lvl9mech.cs' = @{id='lvl9'; prefix='Lvl9'; alt_prefix='Lvl9'}; ^
    'lvl11mech.cs' = @{id='lvl11'; prefix='Lvl11'; alt_prefix='Lvl11'}; ^
    'lvl12mech.cs' = @{id='lvl12'; prefix='Lvl12'; alt_prefix='Lvl12'}; ^
    'lvl13mech.cs' = @{id='lvl13'; prefix='Lvl13'; alt_prefix='Lvl13'}; ^
    'lvl14.cs' = @{id='lvl14'; prefix='Lvl14'; alt_prefix='Lvl14'}; ^
    'boss game mecha.cs' = @{id='boss1'; prefix='Boss'; alt_prefix='Boss'}; ^
    'boss2.cs' = @{id='boss2'; prefix='Boss2'; alt_prefix='Boss2'} ^
}; ^
^
foreach(\$file in \$files) { ^
    \$path = 'c:\\Users\\marven\\Desktop\\Battlemath Test code\\Assets\\' + \$file; ^
    if (Test-Path \$path) { ^
        Write-Host \"Processing: \$file\" -ForegroundColor Green; ^
    } else { ^
        Write-Host \"Not found: \$file\" -ForegroundColor Red; ^
    } ^
} ^
"
pause
