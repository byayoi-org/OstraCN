[CmdletBinding()]
param(
    [ValidateSet('Install','Uninstall','Check')][string]$Action = 'Check',
    [string]$GamePath = $env:OSTRACN_GAME_DIR
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Find-OstraCNGame {
    # Do not choose between multiple copies or fall back from a bad explicit path.
    $roots = @()
    foreach ($key in 'HKCU:\Software\Valve\Steam','HKLM:\SOFTWARE\WOW6432Node\Valve\Steam','HKLM:\SOFTWARE\Valve\Steam') {
        $steamKey = Get-Item -LiteralPath $key -ErrorAction SilentlyContinue
        if (!$steamKey) { continue }
        foreach ($name in 'SteamPath','InstallPath') {
            $value = $steamKey.GetValue($name)
            if ($value -and $value -match '^[a-zA-Z]:[\\/]') { $roots += $value }
        }
    }
    $libraries = @($roots)
    foreach ($steam in ($roots | Select-Object -Unique)) {
        $vdf = [IO.Path]::Combine($steam,'steamapps','libraryfolders.vdf')
        if ([IO.File]::Exists($vdf)) {
            foreach ($line in [IO.File]::ReadAllLines($vdf)) {
                if ($line -match '^\s*"path"\s+"([a-zA-Z]:[\\/][^"]+)"') {
                    $libraries += $Matches[1].Replace('\\','\')
                }
            }
        }
    }
    $matchesFound = @(
        foreach ($library in $libraries) {
            $apps = [IO.Path]::Combine($library,'steamapps')
            $folder = [IO.Path]::GetFullPath([IO.Path]::Combine($apps,'common','Ostranauts'))
            if ([IO.File]::Exists([IO.Path]::Combine($apps,'appmanifest_1022980.acf')) -and
                [IO.File]::Exists([IO.Path]::Combine($folder,'Ostranauts.exe'))) { $folder }
        }
    )
    $found = @($matchesFound | Sort-Object -Unique)
    if ($found.Count -eq 1) { return $found[0] }
    if ($Action -eq 'Check') { throw '未找到唯一的游戏目录，请用 -GamePath 指定。' }
    return (Read-Host '请拖入包含 Ostranauts.exe 的游戏文件夹，再按回车').Trim().Trim('"')
}
if ([string]::IsNullOrWhiteSpace($GamePath)) { $GamePath = Find-OstraCNGame }
if ([string]::IsNullOrWhiteSpace($GamePath)) { throw '游戏目录不能为空。' }
if ($Action -ne 'Check') { Write-Host "游戏目录 $GamePath" }
$root = [IO.Path]::GetFullPath($GamePath).TrimEnd('\')
$mod = 'OstraCNPreview'

function Assert-RegularPath([string]$p) {
    while ($p) {
        $entry = Get-Item -Force -LiteralPath $p -ErrorAction SilentlyContinue
        if ($entry -and ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "不允许使用链接或重解析点 $p"
        }
        $p = [IO.Path]::GetDirectoryName($p)
    }
}

function Resolve-SafePath([string]$base, [string]$rel) {
    foreach ($part in $rel.Split('/')) {
        if (!$part -or $part -match '[<>:"\\|?*\x00-\x1f]|[. ]$|^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\.|$)') {
            throw "非法文件名 $rel"
        }
    }
    $result = [IO.Path]::GetFullPath([IO.Path]::Combine($base, $rel))
    Assert-RegularPath $result
    return $result
}

function Get-Digest($p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash }
function Assert-Digest($p, $hash) {
    if (!(Test-Path -LiteralPath $p -PathType Leaf) -or (Get-Digest $p) -ne $hash) {
        throw "文件缺失或版本校验失败 $p"
    }
}
function Write-NewFile($p, $text) {
    $stream = [IO.File]::Open($p, 'CreateNew', 'Write', 'None')
    try {
        $bytes = $utf8.GetBytes($text)
        $stream.Write($bytes, 0, $bytes.Length)
        $stream.Flush()
    } catch {
        $stream.Dispose()
        [IO.File]::Delete($p)
        throw
    } finally { $stream.Dispose() }
}

function Assert-TargetExited {
    $running = [Diagnostics.Process]::GetProcessesByName('Ostranauts')
    try {
        foreach ($instance in $running) {
            try {
                $file = $instance.MainModule.FileName
                if ([string]::IsNullOrWhiteSpace($file)) { throw '未能获取路径。' }
                $active = [IO.Path]::GetFullPath($file)
            } catch {
                if ($instance.HasExited) { continue }
                throw '无法确认运行中的 Ostranauts 所在路径，已停止操作。请先退出游戏。'
            }
            if ([string]::Equals($active,$exe,[StringComparison]::OrdinalIgnoreCase)) {
                throw "请先退出此目录中运行的 Ostranauts。$exe"
            }
        }
    } finally { foreach ($instance in $running) { $instance.Dispose() } }
}

$exe = Resolve-SafePath $root 'Ostranauts.exe'
if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "找不到 Ostranauts.exe，请指定游戏路径 $root" }
if ($Action -ne 'Check') { Assert-TargetExited }
$meta = Resolve-SafePath $PSScriptRoot 'checksums.json'
$manifest = [IO.File]::ReadAllText($meta) | ConvertFrom-Json
$package = Get-Digest $meta
$previousVersions = @{
    '3C5629205FD98D33D9964DB8C77C0051C4D40353F0E3CAE8A1967352A7174117' = '0.36'
    'C5ABABB6F5A288291FA27ECFE7127505247A5E5A56D82CCC469A3C6E5DC70B2F' = '0.35'
    'CEC21738A08F22867092433A65AB13871AC73BCA658B9F0994954A8836F47319' = '0.34'
    '8C58A3FE7D1908451566AC42551B0DC87A00BFF09A318429F76F8A96F6CC3F8B' = '0.33'
    'DE7BCB5E2CDB1EE3D8D7DA50AE4E067168AAC8E31194D7F9938CE49FB4FD97A1' = '0.32'
    '62572AC21917F488095EBB4473CEDDC6824113E936EF630269DB839288539EFB' = '0.31'
    'A2214BDF3CA9867232D678FA157650BE9B0C5332D84D7A97798556BEBA82C835' = '0.28'
    '1495E1084A4F17ECABD1A033EE261C786F237A449A407D5BB53A94323AF37A3B' = '0.30'
    '0652ABD63A9A78239981F0FEBD798D173A07249E748CFF34D36C4660D3F8FB4D' = '0.29'
    'EA33AFEC7D3C5ED129E82C7985B1D580F104B7E13435548CEB1C4B767D0C38C6' = '0.27'
    '0927326E66C3B3358C03532CB7EA1D326A94E1B7E350113E6CA677D5BF0D1E28' = '0.26'
    '535BE2EE144A8586546B861B6C7A3C4226C512F5C125045C944BD8DD5D6CEA9B' = '0.25'
    'CF44E53E5D9F0FC6CF176CAC4C62AEFA273A6C35F522CDB31795B156421A1EF2' = '0.24'
    'C4498D04B3D9895A971A2AFD1689FF162F58452DAF17444D497C9627129A1D37' = '0.23'
    '991325AEACB3DFFAF5A08831380B308D66002FA50E47DA36B63DF3CFFEDCF320' = '0.22'
    '8CDCB7943B74D0D2228FEF0CA9A9893AE928B7F4EBD0DB1A699A547243DA4413' = '0.21'
    'B93A49DEAF09ED575FDDCF3D92946346FEDA55E3963C348DAEA4E4E05739ED11' = '0.20'
    '349801A701BA22D81A7909208E143A30B511C112765871F0B5F3D373F2C87ABF' = '0.19'
    'F2097E26F0845DE534E89660DFD006D42F0AB1364E9BB25CC79943807E638CE1' = '0.18'
}
function Read-PreviousManifest([string]$previousDigest) {
    if (!$previousVersions.ContainsKey($previousDigest)) { throw '未识别安装版本。请使用原安装包卸载。本包支持从未改动的 0.18.0、0.19.0、0.20.0、0.21.0、0.22.0、0.23.0、0.24.0、0.25.0、0.26.0、0.27.0、0.28.0、0.29.0、0.30.0、0.31.0、0.32.0、0.33.0、0.34.0、0.35.0 和 0.36.0 升级。' }
    $previous = Resolve-SafePath $PSScriptRoot ("previous-" + $previousVersions[$previousDigest] + ".json")
    Assert-Digest $previous $previousDigest
    return ([IO.File]::ReadAllText($previous) | ConvertFrom-Json)
}
$state = Resolve-SafePath $root "$mod.install.json"
$mods = Resolve-SafePath $root 'Ostranauts_Data/Mods'
$order = Resolve-SafePath $mods 'loading_order.json'
$backup = Resolve-SafePath $root "$mod.order.bak"
$stage = Resolve-SafePath $mods "$mod.order.tmp"
$payload = Resolve-SafePath $PSScriptRoot 'payload'
$epilogue = 'Ostranauts_Data/Mods/OstraCNPreview/data/interactions/plotIAs/interactions_plots_ceres_p5.json'
$files = @{}
$dirs = @{}
foreach ($item in $manifest.payload.PSObject.Properties) {
    $rel = $item.Name
    if ($rel -notmatch '^(BepInEx/.+|Ostranauts_Data/Mods/OstraCNPreview/.+|winhttp\.dll|doorstop_config\.ini|\.doorstop_version)$' -or
        $item.Value -notmatch '^[A-F0-9]{64}$') { throw "清单路径或摘要无效 $rel" }
    $dest = Resolve-SafePath $root $rel
    $source = Resolve-SafePath $payload $rel
    $files.Add($dest,@{Source=$source; Hash=$item.Value})
    $parent = [IO.Path]::GetDirectoryName($dest)
    while ($parent -ne $root -and $parent -ne (Join-Path $root 'Ostranauts_Data')) {
        if (!$parent) { throw '目录无效' }
        $dirs[$parent] = $true
        $parent = [IO.Path]::GetDirectoryName($parent)
    }
}
if (!$files.Count) { throw '安装文件清单为空。' }
function Remove-EmptyFolders($created) {
    foreach ($dir in ($created | Sort-Object -Descending)) {
        if (!$dir -or !$dirs.ContainsKey($dir)) { continue }
        Assert-RegularPath $dir
        if ([IO.Directory]::Exists($dir) -and [IO.Directory]::GetFileSystemEntries($dir).Length -eq 0) {
            [IO.Directory]::Delete($dir, $false)
        }
    }
}

# The game syncs subscribed items into loading_order.json on startup. Only
# accept this project's own installer, in this exact Steam library. Never
# use paths supplied by the JSON for file operations.
function Test-WorkshopOrder([bool]$installed) {
    if ($root -notmatch '\\steamapps\\common\\Ostranauts$' -or ![IO.File]::Exists($order)) { return $false }
    try {
        $json = [IO.File]::ReadAllText($order)
        if (!$json.TrimStart().StartsWith('[')) { return $false }
        $rows = (('{"entries":' + $json + '}') | ConvertFrom-Json).entries
        if ($rows.Count -ne 1) { return $false }
        $row = $rows[0]
        $apps = [IO.Path]::GetDirectoryName([IO.Path]::GetDirectoryName($root))
        $itemPath = Join-Path $apps 'workshop\content\1022980\3864233910'
        $items = $row.aLoadOrder
        if ($items -isnot [array] -or $items[0] -cne 'core') { return $false }
        if ($installed) {
            if ($items.Count -ne 3 -or $items[1] -cne $mod) { return $false }
        } elseif ($items.Count -ne 2) { return $false }
        if ($items[-1] -isnot [string] -or $items[-1].Replace('/','\') -ine $itemPath) { return $false }
        # Reject custom loading rules, comments and any extra mod.
        if ($row.strName -cne 'Mod Loading Order' -or $row.CORE_MOD_NAME -cne 'core' -or
            $row.aIgnorePatterns -isnot [array] -or $row.aIgnorePatterns.Count -ne 1 -or
            $row.aIgnorePatterns[0] -cne 'StreamingAssets/data/names_full') { return $false }
        return @($row.PSObject.Properties | Where-Object {
            $_.Name -cnotin @('strName','aLoadOrder','aIgnorePatterns','CORE_MOD_NAME')
        }).Count -eq 0
    } catch { return $false }
}

if ($Action -eq 'Uninstall') {
    if (![IO.File]::Exists($state)) { throw '没有本次安装记录，已停止卸载。' }
    $record = [IO.File]::ReadAllText($state) | ConvertFrom-Json
    if ($record.package -ne $package) {
        $old = Read-PreviousManifest $record.package
        # Versions before 0.36 never installed this file. Never remove a local
        # file at the same path when uninstalling one of those versions.
        if (!$old.payload.PSObject.Properties[$epilogue]) {
            $files.Remove((Resolve-SafePath $root $epilogue))
        }
        if (@($old.payload.PSObject.Properties).Count -ne $files.Count) { throw '旧版文件数量不符。' }
        foreach ($item in $old.payload.PSObject.Properties) {
            $dest = Resolve-SafePath $root $item.Name
            if (!$files.ContainsKey($dest)) { throw '旧版文件名不符。' }
            $files[$dest].Hash = $item.Value
        }
    }
    Assert-TargetExited
    if ([IO.File]::Exists($order) -and ((Get-Digest $order) -eq $record.order -or (Test-WorkshopOrder $true))) {
        if ($record.original) {
            Assert-Digest $backup $record.original
            [IO.File]::Replace($backup, $order, [NullString]::Value)
        } else { [IO.File]::Delete($order) }
    } else { Write-Warning "加载顺序已变动，保留原状和可能的备份。请在 MODS 中移除 $mod。" }
    foreach ($path in $files.Keys) {
        if (![IO.File]::Exists($path)) { continue }
        if ((Get-Digest $path) -eq $files[$path].Hash) { [IO.File]::Delete($path) }
        else { Write-Warning "保留已修改的文件 $path" }
    }
    Remove-EmptyFolders $record.created
    [IO.File]::Delete($state)
    Write-Host '已卸载。新增文件及修改过的文件会保留。'
    exit 0
}

if (!(Test-Path -LiteralPath (Join-Path $env:WINDIR 'Fonts\msyh.ttc') -PathType Leaf)) {
    throw '找不到系统字体微软雅黑（msyh.ttc），已停止安装。'
}
$gameFiles = @($manifest.game.PSObject.Properties)
if (!$gameFiles.Count) { throw '游戏校验清单为空。' }
foreach ($item in $gameFiles) {
    Assert-Digest (Resolve-SafePath $root $item.Name) $item.Value
}

# Upgrade only a complete, unchanged installation. The old payload allowlist
# is part of this installer, not a list of paths supplied by the game folder.
function Test-InstalledFiles($record) {
    if ($record.order -notmatch '^[0-9A-F]{64}$' -or $record.created -isnot [array]) { throw '安装记录无效。' }
    foreach ($dir in $record.created) {
        if (!$dir -or !$dirs.ContainsKey($dir)) { throw "安装记录包含未知目录 $dir" }
    }
    $observed = Get-Digest $order
    $subscribed = Test-WorkshopOrder $true
    if ($subscribed) {
        # Check this digest again immediately before committing the upgrade.
        $record.order = $observed
    } else { Assert-Digest $order $record.order }
    $rows = @(Get-Content -LiteralPath $order -Raw -Encoding UTF8 | ConvertFrom-Json)
    $entries = @($rows | ForEach-Object { $_ })
    if ($entries.Count -ne 1 -or $entries[0].strName -cne 'Mod Loading Order' -or
        (!$subscribed -and $entries[0].aLoadOrder.Count -ne 2) -or $entries[0].aLoadOrder[0] -cne 'core' -or
        $entries[0].aLoadOrder[1] -cne $mod) { throw '加载顺序与安装时不符。' }
    if ($record.original) { Assert-Digest $backup $record.original }
    elseif (Test-Path -LiteralPath $backup) { throw '检测到额外的加载顺序备份。' }
    if ((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath (Join-Path $root 'MelonLoader')) -or
        (Get-ChildItem -LiteralPath $mods -Force | Where-Object { $_.Name -notin @('loading_order.json',$mod) })) {
        throw '检测到其他模组、加载器或未完成的安装。'
    }
    $known = $manifest
    if ($record.package -ne $package) {
        $known = Read-PreviousManifest $record.package
    }
    $added = !$known.payload.PSObject.Properties[$epilogue] -and $manifest.payload.PSObject.Properties[$epilogue]
    if (@($known.payload.PSObject.Properties).Count + [int]$added -ne $files.Count) { throw '新旧版本文件集合不一致。' }
    if ($added) {
        $dest = Resolve-SafePath $root $epilogue
        if (Test-Path -LiteralPath $dest) { throw "新文件与现有文件冲突，已停止更新 $dest" }
        [pscustomobject]@{Path=$dest; Source=$files[$dest].Source; Before=$null; After=$files[$dest].Hash}
    }
    foreach ($item in $known.payload.PSObject.Properties) {
        $dest = Join-Path $root $item.Name
        if (!$files.ContainsKey($dest) -or $manifest.payload.PSObject.Properties[$item.Name].Name -cne $item.Name) {
            throw "新旧版本文件名不一致 $($item.Name)"
        }
        Assert-Digest $dest $item.Value
        if ($files[$dest].Hash -ne $item.Value) {
            [pscustomobject]@{Path=$dest; Source=$files[$dest].Source; Before=$item.Value; After=$files[$dest].Hash}
        }
    }
}

function Update-InstalledFiles($record, $changes, $before) {
    # Stage verified copies on the same volume. Commit the receipt last.
    $work = Resolve-SafePath $root ("$mod.update-"+[guid]::NewGuid().ToString('N'))
    $createdFile = $null
    $record.package = $package
    $plan = @($changes) + @([pscustomobject]@{Path=$state; Source=$null; Before=$before; After=$null})
    $keep = $false
    [void](New-Item -ItemType Directory -Path $work)
    try {
        for ($i=0; $i -lt $plan.Count; $i++) {
            $op = $plan[$i]
            $tmp = Join-Path $work "$i.new"
            if ($op.Source) {
                [IO.File]::Copy($op.Source,$tmp,$false)
                Assert-Digest $tmp $op.After
            } else {
                Write-NewFile $tmp (ConvertTo-Json -InputObject $record -Depth 10)
                $op.After = Get-Digest $tmp
            }
        }
        Assert-TargetExited
        Assert-Digest $order $record.order
        for ($i=0; $i -lt $plan.Count; $i++) {
            $op = $plan[$i]
            Assert-RegularPath $op.Path
            if ($null -eq $op.Before) {
                # The two-argument Move never overwrites a racing destination.
                [IO.File]::Move("$work\$i.new",$op.Path)
                $createdFile = $op
            } else {
                Assert-Digest $op.Path $op.Before
                [IO.File]::Replace("$work\$i.new",$op.Path,"$work\$i.old")
            }
            Assert-Digest $op.Path $op.After
        }
    } catch {
        $failure = $_
        for ($i=$plan.Count-1; $i -ge 0; $i--) {
            $saved = "$work\$i.old"
            if (![IO.File]::Exists($saved)) { continue }
            try {
                $op = $plan[$i]
                Assert-RegularPath $op.Path
                Assert-Digest $saved $op.Before
                if ([IO.File]::Exists($op.Path)) { [IO.File]::Replace($saved,$op.Path,[NullString]::Value) }
                else { [IO.File]::Move($saved,$op.Path) }
                Assert-Digest $op.Path $op.Before
            } catch {
                $keep = $true
                Write-Warning "自动恢复失败，已保留备份 $saved。$_"
            }
        }
        if ($null -ne $createdFile) {
            try {
                Assert-RegularPath $createdFile.Path
                Assert-Digest $createdFile.Path $createdFile.After
                [IO.File]::Delete($createdFile.Path)
            } catch {
                Write-Warning "无法回滚新增文件，已保留 $($createdFile.Path)。$_"
            }
        }
        throw $failure
    } finally {
        if (!$keep) {
            try {
                Assert-RegularPath $work
                for ($i=0; $i -lt $plan.Count; $i++) {
                    [IO.File]::Delete("$work\$i.new")
                    [IO.File]::Delete("$work\$i.old")
                }
                [IO.Directory]::Delete($work,$false)
            } catch { Write-Warning "无法清理临时目录 $work。$_" }
        }
    }
}

foreach ($file in $files.Values) { Assert-Digest $file.Source $file.Hash }
if ([IO.File]::Exists($state)) {
    $before = Get-Digest $state
    $record = [IO.File]::ReadAllText($state) | ConvertFrom-Json
    $changes = @(Test-InstalledFiles $record)
    if ($record.package -eq $package) { Write-Host '当前版本已安装，校验通过。'; exit 0 }
    if ($Action -eq 'Check') { Write-Host ("已校验 {0}.0，可以升级。需更新 {1} 个文件。" -f $previousVersions[$record.package],$changes.Count); exit 0 }
    Assert-TargetExited
    Update-InstalledFiles $record $changes $before
    Write-Host "汉化已升级，更新了 $($changes.Count) 个文件，原有配置和加载顺序已保留。"
    exit 0
}

foreach ($p in @($state,$backup,$stage,(Join-Path $root 'BepInEx'),(Join-Path $root 'MelonLoader'),(Join-Path $root 'winhttp.dll'),(Join-Path $root 'doorstop_config.ini'),(Join-Path $root '.doorstop_version')) + @($files.Keys)) {
    if (Test-Path -LiteralPath $p) { throw "仅支持干净安装，已存在 $p" }
}
if ([IO.Directory]::Exists($mods) -and (Get-ChildItem -LiteralPath $mods -Force | Where-Object { $_.Name -ne 'loading_order.json' })) {
    throw "检测到其他 Mod 或文件，已停止安装 $mods"
}
$original = ''
if (Test-Path -LiteralPath $order) {
    $original = Get-Digest $order
    $json = [IO.File]::ReadAllText($order)
    $rows = (('{"entries":' + $json + '}') | ConvertFrom-Json).entries
    if (!$json.TrimStart().StartsWith('[') -or $rows.Count -ne 1 -or
        $rows[0].strName -cne 'Mod Loading Order' -or $rows[0].aLoadOrder -isnot [array] -or
        ($rows[0].aLoadOrder.Count -ne 1 -and !(Test-WorkshopOrder $false)) -or $rows[0].aLoadOrder[0] -cne 'core') {
        throw '仅支持默认加载顺序 core。'
    }
    $row = $rows[0]
    $row.aLoadOrder = @('core',$mod) + @($row.aLoadOrder | Select-Object -Skip 1)
} else {
    $row = [ordered]@{strName='Mod Loading Order'; strNotes=''; aLoadOrder=@('core',$mod); aIgnorePatterns=@('StreamingAssets/data/names_full')}
}
$nextOrder = ConvertTo-Json -InputObject @($row) -Depth 30
if ($Action -eq 'Check') { Write-Host '游戏版本、安装包及目录检查通过。'; exit 0 }

Assert-TargetExited
$copied = @()
$created = @($dirs.Keys | Where-Object { ![IO.Directory]::Exists($_) })
try {
    foreach ($path in $files.Keys) {
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::Copy($files[$path].Source, $path, $false)
        $copied += $path
        Assert-Digest $path $files[$path].Hash
    }
    if ($original) {
        [IO.File]::Copy($order, $backup, $false)
        $copied += $backup
        Assert-Digest $backup $original
    }
    Write-NewFile $stage $nextOrder
    $copied += $stage
    $record = @{package=$package; order=(Get-Digest $stage); original=$original; created=$created}
    Write-NewFile $state (ConvertTo-Json -InputObject $record)
    $copied += $state
    if ($original) {
        Assert-Digest $order $original
        [IO.File]::Replace($stage, $order, [NullString]::Value)
    } else { [IO.File]::Move($stage, $order) }
} catch {
    foreach ($path in $copied) {
        try {
            Assert-RegularPath $path
            if ([IO.File]::Exists($path)) {
                [IO.File]::SetAttributes($path, [IO.FileAttributes]::Normal)
                [IO.File]::Delete($path)
            }
        } catch { Write-Warning "回滚时无法移除 $path" }
    }
    Remove-EmptyFolders $created
    throw
}
Write-Host 'OstraCN 简体中文汉化已安装，请从 Steam 正常启动游戏。'

