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
function Assert-Digest($p, $hash, $kind = '文件', $advice = '') {
    $exists = Test-Path -LiteralPath $p -PathType Leaf
    if ($exists -and (Get-Digest $p) -eq $hash) { return }
    $reason = if ($exists) { '已更改' } else { '缺失' }
    throw ("{0}{1}，版本校验失败 {2}" -f $kind,$reason,$p) + [Environment]::NewLine + $advice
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
    Assert-Digest $previous $previousDigest '旧版校验清单' '请重新获取完整安装器。'
    return ([IO.File]::ReadAllText($previous) | ConvertFrom-Json)
}
$state = Resolve-SafePath $root "$mod.install.json"
$mods = Resolve-SafePath $root 'Ostranauts_Data/Mods'
$order = Resolve-SafePath $mods 'loading_order.json'
$generatedOrder = '[{"strName":"Mod Loading Order","strNotes":"","aLoadOrder":["core","OstraCNPreview"],"aIgnorePatterns":["StreamingAssets/data/names_full"]}]'
$backup = Resolve-SafePath $root "$mod.order.bak"
$stage = Resolve-SafePath $mods "$mod.order.tmp"
$payload = Resolve-SafePath $PSScriptRoot 'payload'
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

# The game leaves these files behind after a normal uninstall. Allow the
# residue, but never merge into a live loader or traverse an unknown tree.
function Assert-LoaderResidue([string]$folder) {
    $allowedDirs = @('config','cache','patchers','plugins','plugins\OstraCNPreview','core')
    $allowedFiles = @('LogOutput.log','cache\chainloader_typeloader.dat','cache\harmony_interop_cache.dat',
        'config\BepInEx.cfg','config\local.ostracn.preview.cfg')
    if (!(Test-Path -LiteralPath $folder)) { return }
    if (![IO.Directory]::Exists($folder)) { throw "仅支持干净安装，已存在 $folder" }
    foreach ($relative in @('') + $allowedDirs) {
        $dir = [IO.Path]::Combine($folder,$relative)
        Assert-RegularPath $dir
        if (![IO.Directory]::Exists($dir)) { continue }
        foreach ($entry in Get-ChildItem -LiteralPath $dir -Force) {
            $path = $entry.FullName.Substring($folder.Length+1)
            if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
                ($entry.PSIsContainer -and $path -notin $allowedDirs) -or
                (!$entry.PSIsContainer -and $path -notin $allowedFiles)) {
                throw "仅支持干净安装，检测到其他加载器或未知文件。请先确认文件来源并备份，未覆盖 $($entry.FullName)"
            }
        }
    }
}

# Only inspect entries as text. Never use paths or IDs from loading_order.json
# to find, copy, or remove any file. Splice a single token rather than
# serializing the entire document (including third-party fields).
function Read-LoadOrder {
    if (![IO.File]::Exists($order)) {
        if (Test-Path -LiteralPath $order) { throw "加载顺序路径不是文件 $order" }
        return
    }
    $hash = Get-Digest $order
    $bytes = [IO.File]::ReadAllBytes($order)
    $strictUtf8 = New-Object Text.UTF8Encoding($false,$true)
    $raw = $strictUtf8.GetString($bytes)
    $json = $raw.TrimStart([char]0xFEFF)
    $bad = "无法安全识别 loading_order.json，已停止，未改动其他模组。$order"
    if (!$json.TrimStart().StartsWith('[')) { throw $bad }
    try {
        $rows = (('{"entries":' + $json + '}') | ConvertFrom-Json).entries
        if ($rows.Count -ne 1 -or $rows[0].strName -cne 'Mod Loading Order') { throw $bad }
        $row = $rows[0]
        $items = $row.aLoadOrder
        if ($items -isnot [array] -or !$items.Count -or $items[0] -cne 'core') { throw $bad }
        $fields = @($row.PSObject.Properties.Name)
        if ($fields -contains 'CORE_MOD_NAME' -and $row.CORE_MOD_NAME -cne 'core') { throw $bad }
        $token = '"(?:[^"\\\x00-\x1F]|\\.)*"'
        $matchesFound = [regex]::Matches($raw, '"aLoadOrder"\s*:\s*\[(?<list>\s*' + $token + '(?:\s*,\s*' + $token + ')*\s*)\]')
        if ($matchesFound.Count -ne 1) { throw $bad }
        $list = $matchesFound[0].Groups['list']
        $tokens = [regex]::Matches($list.Value,$token)
        if ($tokens.Count -ne $items.Count -or $tokens[0].Value -cne '"core"') { throw $bad }
        $index = -1
        $foreign = $false
        $ownItem = if ($root -match '\\steamapps\\common\\Ostranauts$') {
            [IO.Path]::Combine([IO.Path]::GetDirectoryName([IO.Path]::GetDirectoryName($root)), 'workshop\content\1022980\3864233910')
        }
        for ($i=1; $i -lt $items.Count; $i++) {
            $name = $items[$i]
            if ($name -isnot [string] -or !$name.Trim() -or $name -eq 'core') { throw $bad }
            if ($name -ceq $mod) {
                if ($index -ge 0 -or $tokens[$i].Value -cne '"OstraCNPreview"') { throw $bad }
                $index = $i
            } elseif ($name.TrimEnd('\','/') -match '(^|[\\/])OstraCNPreview$') { throw $bad }
            elseif (!$ownItem -or $name.Replace('/','\') -ine $ownItem) { $foreign = $true }
        }
        $generated = [string]::Equals($raw,$generatedOrder,[StringComparison]::Ordinal)
        if ($index -gt 0) {
            $start = $list.Index + $tokens[$index-1].Index + $tokens[$index-1].Length
            $end = $list.Index + $tokens[$index].Index + $tokens[$index].Length
            $edited = $raw.Remove($start, $end-$start)
        } else {
            $start = $list.Index + $tokens[0].Index + $tokens[0].Length
            $edited = $raw.Insert($start,',"OstraCNPreview"')
        }
        # A nested field or escaped property name must never redirect our edit.
        $expected = New-Object 'System.Collections.Generic.List[string]'
        foreach ($item in $items) { $expected.Add($item) }
        if ($index -gt 0) { $expected.RemoveAt($index) } else { $expected.Insert(1,$mod) }
        $check = (('{"entries":' + $edited.TrimStart([char]0xFEFF) + '}') | ConvertFrom-Json).entries[0].aLoadOrder
        if ($check -isnot [array] -or $check.Count -ne $expected.Count) { throw $bad }
        for ($i=0; $i -lt $expected.Count; $i++) {
            if (![string]::Equals($check[$i],$expected[$i],[StringComparison]::Ordinal)) { throw $bad }
        }
        [pscustomobject]@{ Hash=$hash; Active=($index -gt 0); Generated=$generated; Foreign=$foreign; Edited=$edited }
    } catch { throw $bad }
}

function Test-PrivateFile([string]$rel) {
    return $rel.StartsWith("Ostranauts_Data/Mods/$mod/",[StringComparison]::Ordinal) -or
        $rel -ceq "BepInEx/plugins/$mod/$mod.dll"
}
function Find-LoaderUser {
    # Do not descend into other plugins, symlinks or patcher directories.
    foreach ($rel in 'BepInEx/plugins','BepInEx/patchers',"BepInEx/plugins/$mod",'BepInEx/core') {
        $folder = Resolve-SafePath $root $rel
        if (![IO.Directory]::Exists($folder)) { continue }
        foreach ($entry in Get-ChildItem -LiteralPath $folder -Force) {
            if ($entry.FullName -eq "$root\BepInEx\plugins\$mod" -and $entry.PSIsContainer) { continue }
            if (!$files.ContainsKey($entry.FullName)) { return $entry.FullName }
        }
    }
}

function Get-InstalledManifest($id) {
    if ($id -eq $package) { return $manifest }
    $prior = Read-PreviousManifest $id
    foreach ($f in $prior.payload.PSObject.Properties) {
        if (!$manifest.payload.PSObject.Properties[$f.Name]) { throw "未知旧版路径 $($f.Name)" }
    }
    return $prior
}
function Find-LostPackage {
    # Both anchors have different digests in each release. A filename, the
    # order or a stock BepInEx installation alone never proves ownership.
    $anchors = @("Ostranauts_Data/Mods/$mod/mod_info.json","BepInEx/plugins/$mod/$mod.dll")
    $found = @{}
    foreach ($rel in $anchors) {
        $path = Resolve-SafePath $root $rel
        if ([IO.File]::Exists($path)) { $found[$rel] = Get-Digest $path }
    }
    if (!$found.Count) { throw '未能确认已安装的汉化版本。缺少安装记录和可核对的模组信息或汉化 DLL，已停止操作。' }
    $ids = @{}
    foreach ($id in @($package) + @($previousVersions.Keys)) {
        $candidate = Get-InstalledManifest $id
        foreach ($key in $found.Keys) {
            if ($candidate.payload.PSObject.Properties[$key].Value -eq $found[$key]) { $ids[$id]=$candidate }
        }
    }
    if ($ids.Count -ne 1) { throw '未能确认已安装的汉化版本。安装记录缺失，文件不属于同一已知版本，已停止操作。' }
    $id = @($ids.Keys)[0]
    $known = $ids[$id]
    # Require independent evidence even for direct uninstallation.
    $confirmed = 0
    foreach ($f in $known.payload.PSObject.Properties) {
        if (!(Test-PrivateFile $f.Name)) { continue }
        $path = Join-Path $root $f.Name
        if ([IO.File]::Exists($path) -and (Get-Digest $path) -eq $f.Value) { $confirmed++ }
        if ($confirmed -ge 2) { break }
    }
    if ($confirmed -lt 2 -and !($layout -and $layout.Active)) { throw '未能确认安装记录归属，已保留现有文件。' }
    return $id
}

# Each operation has an expected preimage. Stage all writes first, including
# the receipt. Retain deleted files on the same volume until the last commit.
function Add-Change($path, $before, $source=$null, $after=$null, $text=$null) {
    [void]$plan.Add([pscustomobject]@{Path=$path; Before=$before; Source=$source; After=$after; Text=$text})
}
function Invoke-Changes {
    $work = Resolve-SafePath $root ("$mod.update-"+[guid]::NewGuid().ToString('N'))
    [void](New-Item -ItemType Directory -Path $work)
    $keep = $false
    $done = 0
    try {
        for ($i=0; $i -lt $plan.Count; $i++) {
            $op = $plan[$i]
            $tmp = "$work\$i.new"
            if ($op.Source) {
                [IO.File]::Copy($op.Source,$tmp,$false)
                Assert-Digest $tmp $op.After
            } elseif ($null -ne $op.Text) {
                Write-NewFile $tmp $op.Text
                $op.After = Get-Digest $tmp
            }
        }
        Assert-TargetExited
        if ($layout) { Assert-Digest $order $layout.Hash }
        if ($stateHash) { Assert-Digest $state $stateHash }
        for ($i=0; $i -lt $plan.Count; $i++) {
            $op = $plan[$i]
            Assert-RegularPath $op.Path
            if ($null -eq $op.Before) {
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($op.Path))
                [IO.File]::Move("$work\$i.new",$op.Path)
            } else {
                Assert-Digest $op.Path $op.Before
                if ($op.After) { [IO.File]::Replace("$work\$i.new",$op.Path,"$work\$i.old") }
                else { [IO.File]::Move($op.Path,"$work\$i.old") }
            }
            $done++
            if ($op.After) { Assert-Digest $op.Path $op.After }
        }
    } catch {
        $failure = $_
        for ($i=$done-1; $i -ge 0; $i--) {
            $op = $plan[$i]
            $saved = "$work\$i.old"
            try {
                Assert-RegularPath $op.Path
                if ($op.After) { Assert-Digest $op.Path $op.After }
                if ($null -eq $op.Before) {
                    [IO.File]::Delete($op.Path)
                } else {
                    Assert-Digest $saved $op.Before
                    if ($op.After) { [IO.File]::Replace($saved,$op.Path,[NullString]::Value) }
                    else { [IO.File]::Move($saved,$op.Path) }
                    Assert-Digest $op.Path $op.Before
                }
            } catch {
                $keep = $true
                Write-Warning "自动恢复失败，已保留临时目录 $work。$_"
            }
        }
        Remove-EmptyFolders $newDirs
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

# Some older upgrades refreshed the active digest without refreshing the
# backup. Compare the entire document minus our entry, allowing only legacy
# JSON formatting differences. Keep spaces inside names and paths significant.
function Test-OrderBackup {
    $prior = [IO.File]::ReadAllText($backup)
    $current = $layout.Edited.TrimStart([char]0xFEFF)
    if ([string]::Equals($prior,$current,[StringComparison]::Ordinal)) { return $true }
    $format = [regex]'("(?:[^"\\]|\\.)*")|[ \t\r\n]+'
    return [string]::Equals($format.Replace($prior,'$1'),$format.Replace($current,'$1'),[StringComparison]::Ordinal)
}

function Add-OrderRemoval {
    if (!$layout -or !$layout.Active) { return }
    $verified = $record.original -and [IO.File]::Exists($backup) -and (Get-Digest $backup) -eq $record.original
    $unchanged = !$preserveOrder -and $layout.Hash -eq $record.order
    if ($verified -and $unchanged -and (Test-OrderBackup)) {
        Add-Change $order $layout.Hash $backup $record.original
        Add-Change $backup $record.original
    } elseif ($unchanged -and !$record.original -and $layout.Generated) {
        Add-Change $order $layout.Hash
    } else {
        # Never replay a stale backup over changes made after installation.
        Add-Change $order $layout.Hash -Text $layout.Edited
        if ($record.original -and !$verified) {
            if ([IO.File]::Exists($backup)) { Write-Warning '加载顺序备份已更改，原样保留。' }
            else { Write-Warning '加载顺序备份缺失。已从当前加载顺序中仅移除汉化项。' }
        } elseif ([IO.File]::Exists($backup)) { Write-Warning "已保留原有备份 $backup" }
        if ($layout.Foreign) { Write-Host '已保留其他模组的顺序。' }
    }
}

$plan = New-Object 'System.Collections.Generic.List[object]'
$newDirs = @()
$stateHash = $null
$record = $null
$layout = Read-LoadOrder
$privateDirs = @("$mods\$mod","$root\BepInEx\plugins\$mod")
$hasOurs = [IO.File]::Exists("$root\BepInEx\plugins\$mod\$mod.dll") -or
    [IO.Directory]::Exists("$mods\$mod")
$recovered = $false
$preserveOrder = $false
$keepLoader = $false
if (Test-Path -LiteralPath $state) {
    $stateHash = Get-Digest $state
    try {
        $record = [IO.File]::ReadAllText($state) | ConvertFrom-Json
        if ($record -is [array] -or $record.package -isnot [string] -or $record.package -notmatch '^[0-9A-F]{64}$' -or
            $record.order -isnot [string] -or $record.order -notmatch '^[0-9A-F]{64}$' -or
            $record.original -isnot [string] -or ($record.original -and $record.original -notmatch '^[0-9A-F]{64}$') -or
            $record.created -isnot [array]) { throw 'Invalid receipt' }
        $preserveOrder = $record.PSObject.Properties['preserveOrder'] -and $record.preserveOrder
        # Steam moves the entire game between libraries. Accept only one
        # previous Steam root and exact known suffixes. Never probe the old path.
        $previousRoot = $null
        $record.created = @(foreach ($dir in $record.created) {
            if ($dir -isnot [string]) { throw 'Invalid directory' }
            if ($dirs.ContainsKey($dir)) {
                $base = $root
                $current = $dir
            } else {
                if ($root -notmatch '\\steamapps\\common\\Ostranauts$' -or
                    $dir -match '[. ]\\' -or
                    $dir -notmatch '^([a-z]:\\(?:[^\\/:*?"<>|\x00-\x1f]+\\)*steamapps\\common\\Ostranauts)\\(.+)\z') { throw 'Unknown library' }
                $base = $Matches[1]
                $current = "$root\$($Matches[2])"
                if (!$dirs.ContainsKey($current)) { throw 'Unknown directory' }
                $preserveOrder = $true
            }
            if ($previousRoot -and $previousRoot -ine $base) { throw 'Mixed library roots' }
            $previousRoot = $base
            $current
        })
        $keepLoader = $record.PSObject.Properties['keepLoader'] -and $record.keepLoader
    } catch { throw "安装记录无效，已停止操作。请先备份该文件。$state" }
} elseif ($hasOurs) {
    $id = Find-LostPackage
    if ($Action -eq 'Check') { throw "安装记录缺失，已识别汉化版本。请先退出游戏并选择修复汉化。$state" }
    $created = @(foreach ($dir in $dirs.Keys) {
        foreach ($base in $privateDirs) {
            if ($dir -eq $base -or $dir.StartsWith("$base\",[StringComparison]::OrdinalIgnoreCase)) { $dir }
        }
    })
    $record = [pscustomobject]@{package=$id; order=''; original=''; created=$created}
    $preserveOrder = $true
    $keepLoader = $true
    $recovered = $true
    Write-Host '安装记录缺失，已按发行版文件指纹确认汉化。'
}
$known = if ($record) { Get-InstalledManifest $record.package } else { $manifest }
$otherPlugin = Find-LoaderUser
$loaderFiles = @($manifest.payload.PSObject.Properties | Where-Object { !(Test-PrivateFile $_.Name) })
$loaderPresent = 0
foreach ($f in $loaderFiles) {
    $path = Join-Path $root $f.Name
    if (![IO.File]::Exists($path)) { continue }
    $loaderPresent++
    if ((Get-Digest $path) -ne $f.Value) {
        if ($Action -ne 'Uninstall') { throw "存在不同版本或已更改的加载器，已停止操作，未覆盖 $path" }
        $keepLoader = $true
    }
}
if ($otherPlugin -or (Test-Path -LiteralPath (Join-Path $root 'MelonLoader'))) { $keepLoader=$true }

if ($Action -eq 'Uninstall') {
    if (!$record) { throw '没有本次安装记录，也未能确认汉化文件归属，已停止卸载。' }
    if ($keepLoader) { Write-Host '已保留共享加载器。其他插件可能仍需使用 BepInEx。' }
    foreach ($f in $known.payload.PSObject.Properties) {
        if ($keepLoader -and !(Test-PrivateFile $f.Name)) { continue }
        $path = Join-Path $root $f.Name
        if (![IO.File]::Exists($path)) { continue }
        if ((Get-Digest $path) -eq $f.Value) { Add-Change $path $f.Value }
        else { Write-Warning "保留已修改的文件 $path" }
    }
    Add-OrderRemoval
    if ($stateHash) { Add-Change $state $stateHash }
    Invoke-Changes
    Remove-EmptyFolders $record.created
    Write-Host '已卸载。新增文件及修改过的文件会保留。'
    exit 0
}

if (!(Test-Path -LiteralPath (Join-Path $env:WINDIR 'Fonts\msyh.ttc') -PathType Leaf)) {
    throw '找不到系统字体微软雅黑（msyh.ttc），已停止安装。'
}
$gameFiles = @($manifest.game.PSObject.Properties)
if (!$gameFiles.Count) { throw '游戏校验清单为空。' }
foreach ($item in $gameFiles) {
    Assert-Digest (Resolve-SafePath $root $item.Name) $item.Value '原版游戏文件' '请确认游戏版本与安装目录。若改过原版文件，先备份改动，再从 Steam 验证游戏文件完整性。'
}
if ((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath (Join-Path $root 'MelonLoader'))) {
    throw '检测到未完成的安装或其他加载器，已停止安装。'
}
foreach ($file in $files.Values) { Assert-Digest $file.Source $file.Hash '安装包文件' '请重新下载完整安装器。' }

# A complete matching loader may be shared, but never take ownership of it.
# A plugin without its loader might start executing if we install a new one.
if (!$record -and $loaderPresent) { $keepLoader = $true }
if ($keepLoader -and $loaderPresent -ne $loaderFiles.Count) {
    if ($otherPlugin) { throw "共享加载器不完整，未覆盖第三方插件 $otherPlugin" }
    if (!$recovered -or $loaderPresent) { throw '现有 BepInEx 加载器不完整，请先检查其他模组。' }
    $keepLoader = $false
}
if (!$record -and !$loaderPresent) { Assert-LoaderResidue (Resolve-SafePath $root 'BepInEx') }

$fresh = !$record
$missing = 0
foreach ($item in $manifest.payload.PSObject.Properties) {
    $path = Join-Path $root $item.Name
    $old = $known.payload.PSObject.Properties[$item.Name]
    if ($keepLoader -and !(Test-PrivateFile $item.Name)) { continue }
    if (![IO.File]::Exists($path)) {
        if (Test-Path -LiteralPath $path) { throw "文件路径冲突，已停止安装 $path" }
        if ($record -and $old) {
            $missing++
            if ($Action -eq 'Check') { throw "汉化文件缺失，版本校验失败 $path" }
        }
        Add-Change $path $null $files[$path].Source $item.Value
    } else {
        if (!$record -or !$old) { throw "新文件与现有文件冲突，已停止安装 $path" }
        Assert-Digest $path $old.Value '汉化文件' '请先备份自定义改动并恢复安装时的文件，或选择卸载汉化。卸载会保留已修改的文件。'
        if ($old.Value -ne $item.Value) { Add-Change $path $old.Value $files[$path].Source $item.Value }
    }
}
$count = $plan.Count
$newDirs = @($dirs.Keys | Where-Object { ![IO.Directory]::Exists($_) })
if ($layout -and $layout.Foreign) { Write-Host '已保留其他模组的顺序。' }
if ($fresh) {
    $original = ''
    $priorOrder = $null
    if ($layout -and $layout.Active) {
        # A legacy uninstall could leave a lone slot in a mixed order.
        # The existing file/receipt checks must have found no private install.
        foreach ($dir in $privateDirs) {
            if (Test-Path -LiteralPath $dir) { throw "未能确认原安装，已保留现有目录 $dir" }
        }
        $preserveOrder = $true
        $orderHash = $layout.Hash
        Write-Host '沿用加载顺序中已有的 OstraCNPreview 位置。'
    } elseif ($layout) {
        $priorOrder = $layout.Hash
        $nextOrder = $layout.Edited
        if (Test-Path -LiteralPath $backup) {
            $preserveOrder = $true
            Write-Warning "已保留原有备份 $backup"
        } else {
            $original = $priorOrder
            Add-Change $backup $null $order $original
        }
    } else {
        $nextOrder = $generatedOrder
    }
    if ($Action -eq 'Check') { Write-Host '游戏版本、安装包及目录检查通过。'; exit 0 }
    if (!$layout -or !$layout.Active) {
        Add-Change $order $priorOrder -Text $nextOrder
        $stream = New-Object IO.MemoryStream(,$utf8.GetBytes($nextOrder))
        try { $orderHash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash } finally { $stream.Dispose() }
    }
    $record = [pscustomobject]@{package=$package;original=$original;order=$orderHash;created=@()}
} else {
    if (!$layout) { throw "加载顺序文件缺失，未能确认其他模组的顺序，请先恢复 $order" }
    if (!$layout.Active) { Write-Warning '汉化项未启用，保留当前加载顺序。可在游戏模组列表里启用 OstraCNPreview。' }
    if ($record.original) {
        if (!(Test-Path -LiteralPath $backup)) {
            Write-Warning "加载顺序备份缺失。更新会保留当前加载顺序，卸载时仅移除汉化项。$backup"
        } else {
            Assert-Digest $backup $record.original '加载顺序备份' '请先保留当前文件并恢复原备份。也可选择卸载汉化，卸载会保留已更改的备份。'
        }
    }
    if (!$recovered -and $record.package -eq $package -and !$count) {
        Write-Host '当前版本已安装，校验通过。'
        exit 0
    }
    if ($Action -eq 'Check') {
        Write-Host ("已校验 {0}.0，可以升级。需更新 {1} 个文件。" -f $previousVersions[$record.package],$count)
        exit 0
    }
    # Once an order has changed we may never restore stale entries over it.
    if ($record.order -ne $layout.Hash) {
        $preserveOrder = $true
        $record.order = $layout.Hash
    }
}
$record.package = $package
$record.created = @($record.created) + @($newDirs | Where-Object { $_ -notin $record.created })
$record | Add-Member -Force -NotePropertyName keepLoader -NotePropertyValue ([bool]$keepLoader)
$record | Add-Member -Force -NotePropertyName preserveOrder -NotePropertyValue ([bool]$preserveOrder)
Add-Change $state $stateHash -Text (ConvertTo-Json -InputObject $record -Depth 10)
Invoke-Changes
if ($recovered -or $missing) { Write-Host "汉化已修复，已补齐 $missing 个缺失文件，当前版本已安装。" }
elseif ($fresh) { Write-Host 'OstraCN 简体中文汉化已安装，请从 Steam 正常启动游戏。' }
else { Write-Host "汉化已升级，更新了 $count 个文件，原有配置和加载顺序已保留。" }
