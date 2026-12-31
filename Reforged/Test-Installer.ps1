#requires -Version 5.1
. "$PSScriptRoot/../Installer/Install.ps1"
$testDir = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'HSK [test] ' + [guid]::NewGuid().ToString('N').Substring(0,8))
$root = "$testDir/source"
$inventory = "$testDir/inventory.gz"
$game = "$testDir/game"
$data = "$testDir/profile"
$state = "$testDir/history"
$plain = @{}
$folder = 'Mods/[custom] Demo'
$cfg = 'Config/Mod_[custom] Demo_Demo.xml'
$mainBar = @($compactProfiles.Keys | Where-Object { $compactProfiles[$_] -eq 'Main Bar' })[0]
$script:acceptCompact = $false
function Put($name,$text) {
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($name))
    [IO.File]::WriteAllText($name,$text,$utf8)
}
function Expect($condition,$name) { if (!$condition) { throw "FAILED: $name" } }
function Confirm-Action($question) {
    return $script:acceptCompact -and $question -like '*Main Bar*'
}
function Make-Version($number) {
    Put "$root/$folder/About/About.xml" '<ModMetaData><packageId>demo</packageId></ModMetaData>'
    Put "$root/$folder/file" "content-$number"
    Put "$root/$cfg" "<SettingsBlock><ModSettings Class='Demo'><user>0</user><shared>$number</shared><both>$number</both></ModSettings></SettingsBlock>"
    Put "$root/$keys" 'default'
    Put "$root/ModsConfig.xml" '<ModsConfigData><activeMods><li>ludeon.rimworld</li><li>demo</li></activeMods></ModsConfigData>'
    $entries = @("$folder/About/About.xml","$folder/file",$cfg,$keys,$profileKey)
    if ($number -eq 1) { Put "$root/$folder/old" 'obsolete'; $entries += "$folder/old" }
    if ($number -eq 2) {
        Put "$root/$mainBar" "<SettingsBlock><ModSettings Class='MainBar'><buttonStyle>Icons</buttonStyle><barHeight>34</barHeight></ModSettings></SettingsBlock>"
        $entries += $mainBar
    }
    $stream = [IO.File]::Create($inventory)
    $compressed = [IO.Compression.GZipStream]::new($stream,[IO.Compression.CompressionMode]::Compress)
    $writer = [IO.StreamWriter]::new($compressed,$utf8)
    foreach ($entry in $entries) { $writer.WriteLine("$(Get-Digest (Get-Source $entry))`t$entry") }
    $writer.Dispose()
}
function Plan-Test($mode) {
    $script:plan = @{}
    $script:result = @{}
    $script:last = @(Get-History)[0]
    New-Plan $mode
}
function Undo-Test {
    [IO.Directory]::Move(@(Get-History)[0],"$state/pending")
    Undo-Pending
}
try {
    Expect (!(Test-GameExecutable $game)) 'missing game executable'
    Put "$game/Rimworld.exe" ''
    Assert-Game $game
    Make-Version 1
    Put "$data/$keys" 'mine'
    Put "$data/Config/Prefs.xml" 'mine'
    Put "$data/Saves/game.rws" 'mine'
    Put "$game/Mods/Other/bin" 'mine'
    Put "$data/$profileKey" '<ModsConfigData/>'
    Plan-Test '2'
    Expect (![IO.Directory]::Exists("$game/$folder")) 'preview'
    Plan-Test '1'
    Save-Update
    Plan-Test '1'
    Expect (!$plan.Count -and !$result.Changed) 'repeat'
    Put "$data/$cfg" "<SettingsBlock><ModSettings Class='Demo'><user>99</user><shared>1</shared><both>42</both></ModSettings></SettingsBlock>"
    Put "$game/$folder/other" 'mine'
    Put "$data/$mainBar" "<SettingsBlock><ModSettings Class='MainBar'><buttonStyle>Names</buttonStyle><alignment>Right</alignment></ModSettings></SettingsBlock>"
    Make-Version 2
    Plan-Test '2'
    Expect (!$plan.ContainsKey($mainBar)) 'preview of compact profile'
    Plan-Test '1'
    Expect (!$plan.ContainsKey($mainBar)) 'declining compact profile'
    $script:acceptCompact = $true
    Plan-Test '1'
    Save-Update
    $panel = (Read-XmlFile "$data/$mainBar").SettingsBlock.ModSettings
    Expect ($panel.buttonStyle -eq 'Icons' -and $panel.barHeight -eq '34' -and $panel.alignment -eq 'Right') 'compact profile merge'
    $script:acceptCompact = $false
    $v = (Read-XmlFile "$data/$cfg").SettingsBlock.ModSettings
    Expect ($v.user -eq '99' -and $v.shared -eq '2' -and $v.both -eq '42') 'merge'
    Expect (![IO.File]::Exists("$game/$folder/old")) 'stale file'
    Plan-Test '5'
    Save-Update
    Expect ((Get-Digest "$data/$cfg") -eq (Get-Digest "$root/$cfg")) 'reset'
    Undo-Test
    Undo-Test
    Expect ([IO.File]::Exists("$game/$folder/old")) 'restore'
    Expect ([IO.File]::ReadAllText("$game/$folder/file") -eq 'content-1') 'restore version'
    Plan-Test '1'
    Put "$root/$folder/file" 'bad'
    $failed = $false
    try { Save-Update } catch { $failed = $true }
    Expect ($failed -and [IO.File]::Exists("$game/$folder/old") -and ![IO.Directory]::Exists("$state/pending")) 'failed install rollback'
    $failed = $false
    try { Plan-Test '1' } catch { $failed = $true }
    Expect $failed 'corrupt package'
    Undo-Test
    foreach ($f in @("$data/$keys","$data/Config/Prefs.xml","$data/Saves/game.rws","$game/Mods/Other/bin","$game/$folder/other")) {
        Expect ([IO.File]::ReadAllText($f) -eq 'mine') "personal $f"
    }
    Expect (![IO.File]::Exists("$game/$folder/file")) 'initial rollback'
    foreach ($name in @('Mods/a/../outside','Config/Prefs.xml','Mods/b/NUL.txt','Mods/c/C:stream')) {
        $blocked = $false
        try { Assert-Key $name } catch { $blocked = $true }
        Expect $blocked 'path guard'
    }
    Write-Host 'PASS installer'
} finally { if ([IO.Directory]::Exists($testDir)) { [IO.Directory]::Delete($testDir,$true) } }
