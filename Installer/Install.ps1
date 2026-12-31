#requires -Version 5.1
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath("$PSScriptRoot/..")
$inventory = "$PSScriptRoot/manifest.sha256.gz"
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$hash = [Security.Cryptography.SHA256]::Create()
$profileKey = 'Config/ModsConfig.xml'
$keys = 'Config/KeyPrefs.xml'

$gameExecutables = @('RimWorld.exe', 'Rimworld.exe', 'RimWorldWin64.exe')
$compactProfiles = @{
    'Config/Mod_[custom] LFS UI Rethemed - Main Bar_UIRethemedMainBarMod.xml' = 'Main Bar'
    'Config/Mod_[custom] LFS UI Rethemed - Architect_UIRethemedArchitectMod.xml' = 'Architect'
    'Config/Mod_[custom] LFS UI Rethemed - Notifications_UIRethemedNotificationsMod.xml' = 'Notifications'
}

function Read-Menu([string]$prompt, [string[]]$buttons, [string[]]$choices, [int]$selected) {
    $width = ($buttons | Measure-Object -Property Length -Maximum).Maximum + 6
    $interactive = $false
    if ($Host.Name -eq 'ConsoleHost' -and ![Console]::IsInputRedirected -and ![Console]::IsOutputRedirected) {
        try {
            $interactive = [Console]::WindowWidth -gt $width -and [Console]::WindowHeight -gt ($buttons.Count + 2)
        } catch { $interactive = $false }
    }
    Write-Host $prompt -ForegroundColor Cyan
    if (!$interactive) {
        foreach ($button in $buttons) { Write-Host "  $button" }
        return Read-Host 'Введите номер'
    }
    Write-Host '  Стрелки или номер · Enter — выбрать · Esc — назад' -ForegroundColor DarkGray
    $top = [Console]::CursorTop
    while ($true) {
        [Console]::SetCursorPosition(0, $top)
        for ($index = 0; $index -lt $buttons.Count; $index++) {
            $label = $buttons[$index].PadRight($width - 6)
            if ($index -eq $selected) {
                Write-Host "  > $label  " -ForegroundColor Black -BackgroundColor Cyan
            } else {
                Write-Host "    $label  " -ForegroundColor Gray
            }
        }
        $top = [Console]::CursorTop - $buttons.Count
        $press = [Console]::ReadKey($true)
        switch ($press.Key) {
            UpArrow { $selected = ($selected + $buttons.Count - 1) % $buttons.Count }
            DownArrow { $selected = ($selected + 1) % $buttons.Count }
            Enter { return $choices[$selected] }
            Escape { return '' }
            default {
                $shortcut = [string]$press.KeyChar
                if ($shortcut -in $choices) { return $shortcut }
            }
        }
    }
}

function Confirm-Action($question) {
    return (Read-Menu $question @('1  Да', '0  Нет') @('1', '0') 1) -eq '1'
}

function Show-FileProgress([string]$activity, [int]$current, [int]$total) {
    if ($current -eq 0 -or $current -eq $total -or $current % 128 -eq 0) {
        if (![Console]::IsOutputRedirected -and $total -gt 0) {
            Write-Progress -Activity $activity -Status "$current из $total файлов" -PercentComplete (100.0 * $current / $total)
        }
    }
}

function Get-Digest([string]$path) {
    if (![IO.File]::Exists($path)) { return '-' }
    $stream = [IO.File]::OpenRead($path)
    try { return [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-','').ToLowerInvariant() }
    finally { $stream.Dispose() }
}

function Assert-Key([string]$name) {
    if ($name -cnotmatch '^(Mods/[^/]+/.+|Config/(Mod_[^/]+|ModsConfig|KeyPrefs)\.xml)$' -or
        $name -match '[\\:*?"<>|\x00-\x1f]|[. ](/|$)|//|(^|/)(CON|PRN|AUX|NUL|COM\d|LPT\d)([./]|$)') {
        throw "Недопустимый путь в списке файлов: $name"
    }
}

function Read-Inventory($path) {
    $stream = [IO.File]::OpenRead($path)
    try {
        $gzip = [IO.Compression.GZipStream]::new($stream,[IO.Compression.CompressionMode]::Decompress)
        $reader = [IO.StreamReader]::new($gzip,$utf8)
        $map = @{}
        while ($null -ne ($line = $reader.ReadLine())) {
            $sum,$name = $line.Split([char]9)
            Assert-Key $name
            if ($sum -notmatch '^[a-f0-9]{64}$' -or $map.ContainsKey($name)) { throw "Ошибка списка: $name" }
            $map[$name] = $sum
        }
        $reader.Dispose()
        if (!$map[$profileKey] -or $map.Count -lt 2) { throw 'Неполный список файлов.' }
        return $map
    } finally { $stream.Dispose() }
}

function Read-XmlFile($path) {
    $doc = [Xml.XmlDocument]::new()
    $doc.XmlResolver = $null
    $opt = [Xml.XmlReaderSettings]::new()
    $opt.CloseInput = $true
    $opt.DtdProcessing = [Xml.DtdProcessing]::Prohibit
    $r = [Xml.XmlReader]::Create([IO.StreamReader]::new($path,$utf8,$true),$opt)
    try { $doc.Load($r) } finally { $r.Dispose() }
    return ,$doc
}

function Get-Package($path) {
    $node = (Read-XmlFile $path).SelectSingleNode('/ModMetaData/packageId')
    if ($node) { return $node.InnerText.Trim().ToLowerInvariant() }
}

function Assert-PlainPath($path) {
    $p = [IO.Path]::GetFullPath($path)
    while ($p -and !$plain.ContainsKey($p)) {
        if (([IO.Directory]::Exists($p) -or [IO.File]::Exists($p)) -and
            ([IO.File]::GetAttributes($p) -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Обнаружена ссылка или перенаправление: $p"
        }
        $plain[$p] = 1
        $p = [IO.Path]::GetDirectoryName($p)
    }
}

function Get-Target($key) {
    if ($key.StartsWith('Mods/')) { return "$game/$key" }
    return "$data/$key"
}

function Get-Source($key) {
    if ($key -eq $profileKey) { return "$root/ModsConfig.xml" }
    return "$root/$key"
}

function Copy-Checked($from,$to,$expected) {
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($to))
    [IO.File]::Copy($from,$to,$false)
    if ((Get-Digest $to) -ne $expected) { throw "Ошибка копирования: $to" }
}

function Set-File($source,$dest,$sum) {
    $tmp = "$dest.hsk-" + [guid]::NewGuid().ToString('N').Substring(0,8)
    try {
        Copy-Checked $source $tmp $sum
        if ([IO.File]::Exists($dest)) { [IO.File]::Replace($tmp,$dest,"$tmp.old",$true); [IO.File]::Delete("$tmp.old") }
        else { [IO.File]::Move($tmp,$dest) }
    } finally { if ([IO.File]::Exists($tmp)) { [IO.File]::Delete($tmp) } }
}

function Get-Active($path) {
    foreach ($n in (Read-XmlFile $path).SelectNodes('/ModsConfigData/activeMods/li')) {
        $n.InnerText.Trim().ToLowerInvariant()
    }
}

function Test-Source($files) {
    $ids = @{}
    $i = 0
    $activity = 'Проверка архива'
    try {
        Show-FileProgress $activity 0 $files.Count
        foreach ($key in $files.Keys) {
            $src = Get-Source $key
            if ((Get-Digest $src) -ne $files[$key]) { throw "Архив повреждён или распакован не полностью. Проверьте $key" }
            if ($key -match '^Mods/([^/]+)/About/About[.]xml$') {
                $folder = $Matches[1]
                $id = Get-Package $src
                if (!$id -or $ids[$id]) { throw "Пустой или повторный packageId в $folder" }
                $ids[$id] = $folder
            }
            Show-FileProgress $activity (++$i) $files.Count
        }
    } finally { Write-Progress -Activity $activity -Completed }
    $seen = @{}
    foreach ($id in (Get-Active "$root/ModsConfig.xml")) {
        if ($seen[$id] -or (!$ids[$id] -and $id -notmatch '^ludeon\.rimworld(\.|$)')) { throw "Проверьте список модов: $id" }
        $seen[$id] = 1
    }
    if (!$seen['ludeon.rimworld']) { throw 'Отсутствует RimWorld Core.' }
    return $ids
}

# A missing baseline or a list with repeated children cannot safely be merged by position.
function Get-Combined($base,$local,$next,$key) {
    $a = Read-XmlFile $base
    $b = Read-XmlFile $local
    $c = Read-XmlFile $next
    $maps = @()
    foreach ($doc in @($a,$b,$c)) {
        $node = $doc.SelectSingleNode('/SettingsBlock/ModSettings')
        if (!$node -or $node.GetAttribute('Class') -cne $a.DocumentElement.FirstChild.GetAttribute('Class')) { throw 'Класс настроек изменился' }
        $dict = @{}
        foreach ($child in $node.SelectNodes('*')) {
            if ($dict.ContainsKey($child.Name)) { throw 'Повторяющиеся поля настроек' }
            $dict[$child.Name] = $child
        }
        $maps += ,$dict
    }
    $parent = $b.SelectSingleNode('/SettingsBlock/ModSettings')
    foreach ($field in (@($maps[0].Keys) + @($maps[2].Keys) | Sort-Object -Unique)) {
        $x,$y,$z = $maps[0][$field],$maps[1][$field],$maps[2][$field]
        if ($x.OuterXml -ceq $z.OuterXml -or $y.OuterXml -ceq $z.OuterXml) { continue }
        if ($x.OuterXml -cne $y.OuterXml) {
            if (($y -and $y.SelectSingleNode('*')) -or ($z -and $z.SelectSingleNode('*'))) { throw "Конфликт сложного поля $field" }
            Write-Host "$key, $field. Ваше значение [$($y.InnerText)], в сборке [$($z.InnerText)]"
            if (!(Confirm-Action 'Принять значение сборки?')) { continue }
        }
        if (!$z) { $null = $parent.RemoveChild($y) }
        elseif (!$y) { $null = $parent.AppendChild($b.ImportNode($z,$true)) }
        else { $null = $parent.ReplaceChild($b.ImportNode($z,$true),$y) }
    }
    if ($b.OuterXml -ceq (Read-XmlFile $local).OuterXml) { return $null }
    return ,$b
}

function Merge-CompactSettings($local, $preset) {
    $doc = Read-XmlFile $local
    $target = $doc.SelectSingleNode('/SettingsBlock/ModSettings')
    $source = (Read-XmlFile $preset).SelectSingleNode('/SettingsBlock/ModSettings')
    if (!$target -or !$source -or $target.GetAttribute('Class') -cne $source.GetAttribute('Class')) {
        throw 'Класс настроек отличается от профиля сборки.'
    }
    $changed = $false
    foreach ($field in $source.SelectNodes('*')) {
        $existing = @($target.SelectNodes($field.Name))
        if ($existing.Count -gt 1) { throw "Повторяющееся поле $($field.Name)" }
        if ($existing.Count -eq 1) {
            if ($existing[0].OuterXml -ceq $field.OuterXml) { continue }
            $null = $target.ReplaceChild($doc.ImportNode($field, $true), $existing[0])
        } else {
            $null = $target.AppendChild($doc.ImportNode($field, $true))
        }
        $changed = $true
    }
    if ($changed) { return ,$doc }
    return $null
}

function Get-History {
    if ([IO.Directory]::Exists("$state/history")) {
        [IO.Directory]::GetDirectories("$state/history") | Sort-Object -Descending
    }
}

function Add-Change($key,$before,$after,$xml=$null) {
    $plan[$key] = [pscustomobject]@{ Before=$before; After=$after; Xml=$xml }
}

function New-Plan($mode) {
    $verify = $mode -eq '3'
    $reset = $mode -eq '5'
    $preview = $mode -eq '2'
    $old = @{}
    if ($last) { $old = Read-Inventory "$last/manifest.gz" }
    if ($verify -and !$last) { throw 'Сначала установите сборку или выберите сравнение с архивом.' }
    if ($verify) { $files = $old }
    else {
        $result.Inventory = Get-Digest $inventory
        $files = Read-Inventory $inventory
        Write-Host 'Проверяю контрольные суммы распакованного архива...'
        $ids = Test-Source $files
    }
    $diff = @{}
    $collisions = @{}
    $changedMods = @{}
    $count = 0
    $profileDiff = $false
    $localChanges = 0
    if (!$reset -and !$verify -and [IO.Directory]::Exists("$game/Mods")) {
        foreach ($dir in [IO.Directory]::GetDirectories("$game/Mods")) {
            $about = "$dir/About/About.xml"
            if (![IO.File]::Exists($about)) { continue }
            Assert-PlainPath $about
            $folder = [IO.Path]::GetFileName($dir)
            $id = Get-Package $about
            if (!$id) {
                if ($files["Mods/$folder/About/About.xml"]) { throw "Не удалось определить мод в $folder" }
                continue
            }
            if ($ids[$id] -and $folder -ne $ids[$id]) {
                $collisions[$folder] = $id
            } elseif ($files["Mods/$folder/About/About.xml"] -and $ids[$id] -ne $folder) {
                throw "В папке $folder установлен другой мод. Перенесите его из Mods перед установкой."
            }
        }
    }
    $activity = 'Сравнение с установленными файлами'
    $checked = 0
    Show-FileProgress $activity 0 $files.Count
    foreach ($key in $files.Keys) {
        Show-FileProgress $activity ($checked++) $files.Count
        $isMod = $key.StartsWith('Mods/')
        if ($reset -and ($isMod -or $key -eq $keys)) { continue }
        $dest = Get-Target $key
        Assert-PlainPath $dest
        if ([IO.Directory]::Exists($dest)) { throw "Вместо файла найдена папка: $dest" }
        $actual = Get-Digest $dest
        $wanted = $files[$key]
        if ($actual -eq $wanted) { continue }
        if ($verify) {
            if ($isMod -or $actual -eq '-' -or $key -eq $profileKey) {
                if ($count++ -lt 20) { Write-Host "Отличается или отсутствует: $key" }
            } else { $localChanges++ }
            continue
        }
        if ($isMod) {
            $mod = $key.Split('/')[1]
            $changedMods[$mod] = 1
            if ($actual -ne '-' -and $actual -ne $old[$key]) { $diff[$mod]++ }
        } elseif ($key -eq $profileKey) {
            $profileDiff = $true
            if ($actual -ne '-') {
                try {
                    $current = @(Get-Active $dest)
                    $incoming = @(Get-Active (Get-Source $key))
                    Write-Host "Будет включено: $(($incoming | Where-Object { $_ -notin $current }) -join ', ')"
                    Write-Host "Будет отключено: $(($current | Where-Object { $_ -notin $incoming }) -join ', ')"
                } catch { Write-Warning 'Текущий список модов не читается. Он будет сохранён в резервной копии.' }
            }
        } elseif ($actual -ne '-' -and !$reset) {
            if ($key -eq $keys -or $wanted -eq $old[$key]) { continue }
            if (!$old[$key]) {
                $ui = $compactProfiles[$key]
                if ($ui) {
                    Write-Progress -Activity $activity -Completed
                    try { $xml = Merge-CompactSettings $dest (Get-Source $key) }
                    catch { Write-Warning "$ui. $($_.Exception.Message)"; continue }
                    if (!$xml) { continue }
                    if ($preview) { Write-Host "$ui — доступен компактный профиль."; continue }
                    if (Confirm-Action "Применить компактный профиль $ui к текущим настройкам?") {
                        Add-Change $key $actual 'merge' $xml
                    }
                    continue
                }
                if ($key -notlike '*Achtung_Achtung.xml') { $localChanges++; continue }
                if ($preview) { Write-Host 'Есть личные настройки Achtung. При установке будет предложен выбор.'; continue }
                if (!(Confirm-Action 'Заменить существующие настройки Achtung профилем сборки (ПКМ — меню)?')) { continue }
            } elseif ($actual -ne $old[$key]) {
                if ($preview) { Write-Host "Потребуется объединение настроек: $key"; continue }
                $baseline = "$last/base/$key"
                if ((Get-Digest $baseline) -ne $old[$key]) { throw "Повреждена база настроек: $key" }
                try {
                    $xml = Get-Combined $baseline $dest (Get-Source $key) $key
                    if ($xml) { Add-Change $key $actual 'merge' $xml }
                    continue
                } catch {
                    Write-Warning "$key. $($_.Exception.Message)"
                    if (!(Confirm-Action 'Заменить весь файл версией сборки? Enter сохранит ваш файл.')) { continue }
                }
            }
        }
        Add-Change $key $actual $wanted
    }
    Write-Progress -Activity $activity -Completed
    if ($verify) {
        Write-Host "Отличий в модах, профиле и отсутствующих файлов: $count. Личных настроек: $localChanges."
        return
    }
    if (!$reset) {
        foreach ($key in $old.Keys) {
            if (!$key.StartsWith('Mods/') -or $files[$key]) { continue }
            $dest = Get-Target $key
            Assert-PlainPath $dest
            $actual = Get-Digest $dest
            if ($actual -eq '-') { continue }
            $mod = $key.Split('/')[1]
            $changedMods[$mod] = 1
            if ($actual -ne $old[$key]) { $diff[$mod]++ }
            Add-Change $key $actual '-'
        }
        foreach ($folder in $collisions.Keys) {
            $aboutKey = "Mods/$folder/About/About.xml"
            if ($plan[$aboutKey].After -eq '-') { continue }
            Write-Warning "Другая копия $($collisions[$folder]) в Mods/$folder. Одновременно они работать не должны."
            if ($preview) { continue }
            if (!(Confirm-Action "Убрать папку $folder из игры с сохранением всех файлов в резервной копии?")) { throw 'Установка отменена до устранения дубликатов.' }
            $queue = [Collections.Generic.Queue[string]]::new()
            $queue.Enqueue("Mods/$folder")
            while ($queue.Count) {
                $sub = $queue.Dequeue()
                Assert-PlainPath "$game/$sub"
                foreach ($entry in [IO.Directory]::GetFileSystemEntries("$game/$sub")) {
                    Assert-PlainPath $entry
                    $key = "$sub/" + [IO.Path]::GetFileName($entry)
                    Assert-Key $key
                    if ([IO.Directory]::Exists($entry)) { $queue.Enqueue($key) }
                    else { Add-Change $key (Get-Digest $entry) '-' }
                }
            }
            $result.Keep = $true
        }
    }
    $deleted = 0
    foreach ($key in $plan.Keys) {
        if ($plan[$key].After -eq '-') { $deleted++ }
        if ($key.StartsWith('Config/')) { Write-Host "Настройки: $key" }
    }
    if ($changedMods.Count -gt 30) { Write-Host "Добавляются или изменяются папки модов: $($changedMods.Count)" }
    elseif ($changedMods.Count) { Write-Host "Моды ($($changedMods.Count)): $(($changedMods.Keys | Sort-Object) -join ', ')" }
    if ($localChanges) { Write-Host "Сохраняю ранее настроенные файлы: $localChanges" }
    if ($diff.Count) { $result.Modified = $true; Write-Warning "Есть файлы без исходной версии или с местными изменениями. При установке они будут заменены или удалены с резервной копией: $($diff.Keys -join ', ')" }
    if ($profileDiff) { Write-Warning 'Будет применён порядок загрузки сборки. Файлы сторонних модов сохранятся.' }
    Write-Host "Записать файлов: $($plan.Count - $deleted). Удалить с резервной копией: $deleted."
    $result.Changed = !$last -or ((Get-Digest $inventory) -ne (Get-Digest "$last/manifest.gz"))
    if ($reset -and $result.Changed) { throw 'Для сброса настроек сначала установите эту версию сборки.' }
}

function Assert-Closed {
    if (Get-Process -Name RimWorldWin64,RimWorld -ErrorAction SilentlyContinue) {
        throw 'Закройте RimWorld перед установкой или откатом.'
    }
}

# The directory is published as pending only after backups and the full undo log exist.
function Undo-Pending {
    Assert-Closed
    $p = "$state/pending"
    $undo = [IO.File]::ReadAllLines("$p/undo.tsv",$utf8)
    $rescue = "$state/recovered/" + [guid]::NewGuid().ToString('N')
    $i = 0
    foreach ($row in $undo) {
        $i++
        $before,$after,$key = $row.Split([char]9)
        Assert-Key $key
        $dest = Get-Target $key
        Assert-PlainPath $dest
        if ($before -ne '-' -and (Get-Digest "$p/b/$i") -ne $before) { throw "Повреждена резервная копия: $key" }
        $actual = Get-Digest $dest
        if ($actual -ne '-' -and $actual -ne $before -and $actual -ne $after) {
            Copy-Checked $dest "$rescue/$key" $actual
            Write-Warning "Сохранён файл, изменившийся после установки: $rescue/$key"
        }
    }
    $i = 0
    foreach ($row in $undo) {
        $i++
        $before,$after,$key = $row.Split([char]9)
        $dest = Get-Target $key
        if ((Get-Digest $dest) -eq $before) { continue }
        if ($before -eq '-') { [IO.File]::Delete($dest) }
        else { Set-File "$p/b/$i" $dest $before }
    }
    $discard = "$state/done-" + [guid]::NewGuid().ToString('N')
    [IO.Directory]::Move($p,$discard)
    [IO.Directory]::Delete($discard,$true)
    Write-Host 'Предыдущее состояние восстановлено.'
}

function Save-Update {
    Assert-Closed
    $staging = "$state/stage-" + [guid]::NewGuid().ToString('N').Substring(0,8)
    $null = [IO.Directory]::CreateDirectory("$state/history")
    $null = [IO.Directory]::CreateDirectory($staging)
    $seq = 1
    if ($last) { $seq = [int]([IO.Path]::GetFileName($last)) + 1 }
    $version = "$state/history/" + $seq.ToString('D8')
    $pending = "$state/pending"
    $rows = [Collections.Generic.List[string]]::new()
    $i = 0
    try {
        $sum = Get-Digest $inventory
        if ($sum -ne $result.Inventory) { throw 'Архив изменился после проверки.' }
        Copy-Checked $inventory "$staging/manifest.gz" $sum
        $nextFiles = Read-Inventory $inventory
        foreach ($key in $nextFiles.Keys) {
            if ($key.StartsWith('Config/')) { Copy-Checked (Get-Source $key) "$staging/base/$key" $nextFiles[$key] }
        }
        if ($result.Keep -or !$last) { [IO.File]::WriteAllText("$staging/keep",'1') }
        $ordered = @($plan.Keys | Where-Object { $_ -ne $profileKey })
        if ($plan.ContainsKey($profileKey)) { $ordered += $profileKey }
        $activity = 'Создание резервной копии'
        Show-FileProgress $activity 0 $ordered.Count
        foreach ($key in $ordered) {
            $i++
            $item = $plan[$key]
            $dest = Get-Target $key
            if ($item.Before -ne '-') { Copy-Checked $dest "$staging/b/$i" $item.Before }
            if ($item.Xml) {
                $null = [IO.Directory]::CreateDirectory("$staging/merged")
                $item.Xml.Save("$staging/merged/$i")
                $item.After = Get-Digest "$staging/merged/$i"
            }
            $rows.Add("$($item.Before)`t$($item.After)`t$key")
            Show-FileProgress $activity $i $ordered.Count
        }
        Write-Progress -Activity $activity -Completed
        [IO.File]::WriteAllLines("$staging/undo.tsv",$rows.ToArray(),$utf8)
        Assert-Closed
        [IO.Directory]::Move($staging,$pending)
        $activity = 'Установка файлов'
        Show-FileProgress $activity 0 $ordered.Count
        $i = 0
        foreach ($key in $ordered) {
            $i++
            $item = $plan[$key]
            $dest = Get-Target $key
            if ((Get-Digest $dest) -ne $item.Before) { throw "Файл изменился после проверки: $key" }
            if ($item.After -eq '-') { [IO.File]::Delete($dest) }
            else {
                $src = Get-Source $key
                if ($item.Xml) { $src = "$pending/merged/$i" }
                Set-File $src $dest $item.After
            }
            Show-FileProgress $activity $i $ordered.Count
        }
        [IO.Directory]::Move($pending,$version)
    } catch {
        if ([IO.Directory]::Exists($pending)) { Undo-Pending }
        throw
    } finally {
        if ($activity) { Write-Progress -Activity $activity -Completed }
        if ([IO.Directory]::Exists($staging)) { [IO.Directory]::Delete($staging,$true) }
    }
    Write-Host "Готово. Изменено файлов: $i" -ForegroundColor Green
    Write-Host "Резервная копия: $version"
    # Retain three undo logs and the fourth baseline. Preserve imports of untracked folders.
    $history = @(Get-History)
    for ($j=3; $j -lt $history.Count; $j++) {
        $entry = $history[$j]
        if (![IO.File]::Exists("$entry/undo.tsv")) { continue }
        try {
            if ([IO.File]::Exists("$entry/keep")) {
                $null = [IO.Directory]::CreateDirectory("$state/imports")
                $copy = "$state/imports/" + [guid]::NewGuid().ToString('N')
                $null = [IO.Directory]::CreateDirectory($copy)
                if ([IO.Directory]::Exists("$entry/b")) { [IO.Directory]::Move("$entry/b","$copy/b") }
                [IO.File]::Move("$entry/undo.tsv","$copy/undo.tsv")
            } else {
                [IO.File]::Delete("$entry/undo.tsv")
                if ([IO.Directory]::Exists("$entry/b")) { [IO.Directory]::Delete("$entry/b",$true) }
            }
        } catch { Write-Warning "Не удалось очистить старую копию $entry" }
    }
}

function Test-GameExecutable($path) {
    if (!$path) { return $false }
    foreach ($exe in $gameExecutables) {
        if ([IO.File]::Exists([IO.Path]::Combine($path, $exe))) { return $true }
    }
    return $false
}

function Select-Game {
    $value = (Read-Host 'Путь к папке игры или файлу RimWorld.exe').Trim().Trim('"')
    if (!$value) { throw 'Путь не указан.' }
    if ([IO.File]::Exists($value)) { $value = [IO.Path]::GetDirectoryName($value) }
    $path = [IO.Path]::GetFullPath($value).TrimEnd([char[]]'\/')
    Assert-Game $path
    [IO.File]::WriteAllText("$homeDir/game.txt",$path,$utf8)
    return $path
}

function Assert-Game($path) {
    if (!(Test-GameExecutable $path)) { throw 'В выбранной папке нет RimWorld.exe или RimWorldWin64.exe.' }
    $src = $root.Replace('\','/') + '/'
    $dst = $path.Replace('\','/') + '/'
    if ($src.StartsWith($dst,[StringComparison]::OrdinalIgnoreCase) -or $dst.StartsWith($src,[StringComparison]::OrdinalIgnoreCase)) {
        throw 'Распакуйте сборку в отдельную папку вне игры.'
    }
}

function Start-Installer {
    $homeDir = "$env:LOCALAPPDATA/HSKReforged"
    $data = "$env:USERPROFILE/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios"
    $null = [IO.Directory]::CreateDirectory($homeDir)
    $lock = [IO.File]::Open("$homeDir/lock",[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::Write,[IO.FileShare]::None)
    try {
        $game = ''
        if ([IO.File]::Exists("$homeDir/game.txt")) { $game = [IO.File]::ReadAllText("$homeDir/game.txt",$utf8) }
        while ($true) {
            if (!(Test-GameExecutable $game)) { $game = Select-Game }
            Assert-Game $game
            $plain = @{}
            $id = [BitConverter]::ToString($hash.ComputeHash($utf8.GetBytes($game.ToLowerInvariant()))).Replace('-','').Substring(0,16)
            $state = "$homeDir/$id"
            Assert-PlainPath $state
            Assert-PlainPath "$game/Mods"
            Assert-PlainPath "$data/Config"
            Write-Host "`n  HSK Reforged / Установщик" -ForegroundColor Cyan
            Write-Host '  ─────────────────────────────────────' -ForegroundColor DarkCyan
            Write-Host "  Игра        $game"
            Write-Host "  Настройки   $data/Config"
            Write-Host ""
            if ([IO.Directory]::Exists("$state/pending")) {
                if (!(Confirm-Action 'Установка была прервана. Восстановить прежние файлы?')) { return }
                Undo-Pending
            }
            $last = @(Get-History)[0]
            $buttons = @(
                '1  Установить или обновить сборку'
                '2  Показать изменения без установки'
                '3  Проверить установленную версию'
                '4  Откатить последнюю операцию'
                '5  Вернуть настройки сборки, сохранив клавиши'
                '6  Выбрать папку игры'
                '0  Выход'
            )
            $mode = Read-Menu '  Действие' $buttons @('1','2','3','4','5','6','0') 0
            if (!$mode -or $mode -eq '0') { return }
            if ($mode -eq '6') { $game = Select-Game; continue }
            if ($mode -notin '1','2','3','4','5') { continue }
            if ($mode -eq '4') {
                if (!$last -or ![IO.File]::Exists("$last/undo.tsv")) { Write-Host 'Нет доступной копии.'; continue }
                if (Confirm-Action 'Вернуть файлы к состоянию перед последней операцией?') {
                    Assert-Closed
                    [IO.Directory]::Move($last,"$state/pending")
                    Undo-Pending
                }
                continue
            }
            $plan = @{}
            $result = @{}
            New-Plan $mode
            if ($mode -in '2','3') { continue }
            if (!$plan.Count -and !$result.Changed) { Write-Host 'Обновление не требуется.'; continue }
            if ($result.Modified -and !(Confirm-Action 'Разрешить замену изменённых или ранее установленных вручную файлов модов?')) { continue }
            if (Confirm-Action 'Создать резервную копию и применить изменения?') { Save-Update }
        }
    } finally { $lock.Dispose() }
}

if ($MyInvocation.InvocationName -ne '.') {
    try { Start-Installer }
    catch { Write-Host "Операция остановлена. $($_.Exception.Message)" -ForegroundColor Red; exit 1 }
}
