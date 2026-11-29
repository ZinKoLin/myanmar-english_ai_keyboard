param(
    [string]$DistDir = (Join-Path $PSScriptRoot 'dist'),
    [string]$Version = '2.0.0',
    [string]$OutputMsi = ''
)
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputMsi)) {
    $OutputMsi = Join-Path $DistDir 'BrainTranslate-Windows.msi'
}

$exePath = Join-Path $DistDir 'BrainKeyboard.exe'
$cfgPath = Join-Path $DistDir 'BrainKeyboard.exe.config'
$readmePath = Join-Path $DistDir 'README.md'
$icoPath = Join-Path $DistDir 'BrainKeyboard.ico'

foreach ($required in @($exePath, $cfgPath, $readmePath, $icoPath)) {
    if (-not (Test-Path -LiteralPath $required)) {
        throw "Required build artifact missing: $required. Run windows\build.ps1 first."
    }
}

# 1. Pack payload files into a compressed MSZIP CAB via built-in makecab.exe
$workDir = Join-Path $env:TEMP ('BrainTranslateMsi_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $workDir | Out-Null
try {
    $ddfPath = Join-Path $workDir 'product.ddf'
    $cabName = 'product.cab'
    $ddf = @"
.OPTION EXPLICIT
.Set CabinetNameTemplate=$cabName
.Set DiskDirectoryTemplate=$workDir
.Set InfFileName=NUL
.Set RptFileName=NUL
.Set CompressionType=MSZIP
.Set Cabinet=on
.Set Compress=on
.Set MaxDiskSize=0
"$exePath" BrainKeyboard.exe
"$cfgPath" BrainKeyboard.exe.config
"$readmePath" README.md
"@
    Set-Content -LiteralPath $ddfPath -Value $ddf -Encoding ASCII
    $makecabOut = & makecab.exe /V1 /F $ddfPath 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw ("makecab.exe failed:`n" + ($makecabOut -join "`n"))
    }
    $cabPath = Join-Path $workDir $cabName
    if (-not (Test-Path -LiteralPath $cabPath)) {
        throw "Cabinet file was not generated: $cabPath"
    }

    # 2. Create MSI database using Windows built-in WindowsInstaller.Installer COM API
    if (Test-Path -LiteralPath $OutputMsi) { Remove-Item -LiteralPath $OutputMsi -Force }
    $installer = New-Object -ComObject WindowsInstaller.Installer
    $db = $installer.OpenDatabase($OutputMsi, 3) # msiOpenDatabaseModeCreate

    function Invoke-Sql([string]$sql) {
        $view = $db.OpenView($sql)
        try {
            $view.Execute()
            $view.Close()
        } finally {
            [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($view)
        }
    }

    function Insert-Stream([string]$table, [string]$nameCol, [string]$dataCol, [string]$keyValue, [string]$filePath) {
        $view = $db.OpenView("INSERT INTO ``$table`` (``$nameCol``, ``$dataCol``) VALUES (?, ?)")
        $rec = $installer.CreateRecord(2)
        try {
            $rec.StringData(1) = $keyValue
            $rec.SetStream(2, $filePath)
            $view.Execute($rec)
            $view.Close()
        } finally {
            [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($rec)
            [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($view)
        }
    }

    # Standard MSI Schema Tables
    Invoke-Sql 'CREATE TABLE `Property` (`Property` CHAR(72) NOT NULL, `Value` LONGCHAR NOT NULL LOCALIZABLE PRIMARY KEY `Property`)'
    Invoke-Sql 'CREATE TABLE `Directory` (`Directory` CHAR(72) NOT NULL, `Directory_Parent` CHAR(72), `DefaultDir` CHAR(255) NOT NULL LOCALIZABLE PRIMARY KEY `Directory`)'
    Invoke-Sql 'CREATE TABLE `Feature` (`Feature` CHAR(38) NOT NULL, `Feature_Parent` CHAR(38), `Title` CHAR(64) LOCALIZABLE, `Description` CHAR(255) LOCALIZABLE, `Display` SHORT, `Level` SHORT NOT NULL, `Directory_` CHAR(72), `Attributes` SHORT NOT NULL PRIMARY KEY `Feature`)'
    Invoke-Sql 'CREATE TABLE `Component` (`Component` CHAR(72) NOT NULL, `ComponentId` CHAR(38), `Directory_` CHAR(72) NOT NULL, `Attributes` SHORT NOT NULL, `Condition` CHAR(255), `KeyPath` CHAR(72) PRIMARY KEY `Component`)'
    Invoke-Sql 'CREATE TABLE `FeatureComponents` (`Feature_` CHAR(38) NOT NULL, `Component_` CHAR(72) NOT NULL PRIMARY KEY `Feature_`, `Component_`)'
    Invoke-Sql 'CREATE TABLE `File` (`File` CHAR(72) NOT NULL, `Component_` CHAR(72) NOT NULL, `FileName` CHAR(255) NOT NULL LOCALIZABLE, `FileSize` LONG NOT NULL, `Version` CHAR(72), `Language` CHAR(20), `Attributes` SHORT, `Sequence` SHORT NOT NULL PRIMARY KEY `File`)'
    Invoke-Sql 'CREATE TABLE `Media` (`DiskId` SHORT NOT NULL, `LastSequence` SHORT NOT NULL, `DiskPrompt` CHAR(64) LOCALIZABLE, `Cabinet` CHAR(255), `VolumeLabel` CHAR(32), `Source` CHAR(72) PRIMARY KEY `DiskId`)'
    Invoke-Sql 'CREATE TABLE `Registry` (`Registry` CHAR(72) NOT NULL, `Root` SHORT NOT NULL, `Key` CHAR(255) NOT NULL LOCALIZABLE, `Name` CHAR(255) LOCALIZABLE, `Value` LONGCHAR LOCALIZABLE, `Component_` CHAR(72) NOT NULL PRIMARY KEY `Registry`)'
    Invoke-Sql 'CREATE TABLE `Shortcut` (`Shortcut` CHAR(72) NOT NULL, `Directory_` CHAR(72) NOT NULL, `Name` CHAR(128) NOT NULL LOCALIZABLE, `Component_` CHAR(72) NOT NULL, `Target` CHAR(72) NOT NULL, `Arguments` CHAR(255), `Description` CHAR(255) LOCALIZABLE, `Hotkey` SHORT, `Icon_` CHAR(72), `IconIndex` SHORT, `ShowCmd` SHORT, `WkDir` CHAR(72) PRIMARY KEY `Shortcut`)'
    Invoke-Sql 'CREATE TABLE `Icon` (`Name` CHAR(72) NOT NULL, `Data` OBJECT NOT NULL PRIMARY KEY `Name`)'
    Invoke-Sql 'CREATE TABLE `RemoveFile` (`FileKey` CHAR(72) NOT NULL, `Component_` CHAR(72) NOT NULL, `FileName` CHAR(255) LOCALIZABLE, `DirProperty` CHAR(72) NOT NULL, `InstallMode` SHORT NOT NULL PRIMARY KEY `FileKey`)'
    Invoke-Sql 'CREATE TABLE `Upgrade` (`UpgradeCode` CHAR(38) NOT NULL, `VersionMin` CHAR(20), `VersionMax` CHAR(20), `Language` CHAR(255), `Attributes` LONG NOT NULL, `Remove` CHAR(255), `ActionProperty` CHAR(72) NOT NULL PRIMARY KEY `UpgradeCode`, `VersionMin`, `VersionMax`, `Language`, `Attributes`)'
    Invoke-Sql 'CREATE TABLE `InstallExecuteSequence` (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'
    Invoke-Sql 'CREATE TABLE `InstallUISequence` (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'
    Invoke-Sql 'CREATE TABLE `AdminExecuteSequence` (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'
    Invoke-Sql 'CREATE TABLE `AdvtExecuteSequence` (`Action` CHAR(72) NOT NULL, `Condition` CHAR(255), `Sequence` SHORT PRIMARY KEY `Action`)'

    # Stable UpgradeCode & per-build ProductCode/PackageCode
    $upgradeCode = '{9D8A6E4C-4B2E-4F9A-9A71-6D52B8E1C301}'
    $productCode = '{' + [Guid]::NewGuid().ToString().ToUpperInvariant() + '}'
    $packageCode = '{' + [Guid]::NewGuid().ToString().ToUpperInvariant() + '}'

    # Properties (Per-user installation: no UAC / admin prompt required)
    $props = @(
        @('ProductCode', $productCode),
        @('UpgradeCode', $upgradeCode),
        @('ProductName', 'Brain Translate'),
        @('ProductVersion', $Version),
        @('Manufacturer', 'Brain Keyboard'),
        @('ProductLanguage', '1033'),
        @('ARPPRODUCTICON', 'AppIcon.ico'),
        @('ARPNOMODIFY', '1'),
        @('ARPNOREPAIR', '1'),
        @('MSIINSTALLPERUSER', '1'),
        @('SecureCustomProperties', 'WIX_UPGRADE_DETECTED')
    )
    foreach ($p in $props) {
        Invoke-Sql ("INSERT INTO ``Property`` (``Property``, ``Value``) VALUES ('{0}', '{1}')" -f $p[0], $p[1].Replace("'", "''"))
    }

    # Directory hierarchy (%LOCALAPPDATA%\Programs\Brain Translate + Start Menu + Desktop)
    Invoke-Sql "INSERT INTO ``Directory`` (``Directory``, ``Directory_Parent``, ``DefaultDir``) VALUES ('TARGETDIR', NULL, 'SourceDir')"
    Invoke-Sql "INSERT INTO ``Directory`` (``Directory``, ``Directory_Parent``, ``DefaultDir``) VALUES ('LocalAppDataFolder', 'TARGETDIR', 'LocalApp')"
    Invoke-Sql "INSERT INTO ``Directory`` (``Directory``, ``Directory_Parent``, ``DefaultDir``) VALUES ('ProgramsDir', 'LocalAppDataFolder', 'Programs')"
    Invoke-Sql "INSERT INTO ``Directory`` (``Directory``, ``Directory_Parent``, ``DefaultDir``) VALUES ('INSTALLFOLDER', 'ProgramsDir', 'BRAINT~1|Brain Translate')"
    Invoke-Sql "INSERT INTO ``Directory`` (``Directory``, ``Directory_Parent``, ``DefaultDir``) VALUES ('ProgramMenuFolder', 'TARGETDIR', 'PMenu')"
    Invoke-Sql "INSERT INTO ``Directory`` (``Directory``, ``Directory_Parent``, ``DefaultDir``) VALUES ('DesktopFolder', 'TARGETDIR', 'Desktop')"

    # Feature
    Invoke-Sql "INSERT INTO ``Feature`` (``Feature``, ``Feature_Parent``, ``Title``, ``Description``, ``Display``, ``Level``, ``Directory_``, ``Attributes``) VALUES ('MainFeature', NULL, 'Brain Translate', 'Windows Floating AI Translator', 1, 1, 'INSTALLFOLDER', 0)"

    # Components (Attributes=4 -> RegistryKeyPath for clean per-user ICE38/ICE43 compliance)
    Invoke-Sql "INSERT INTO ``Component`` (``Component``, ``ComponentId``, ``Directory_``, ``Attributes``, ``Condition``, ``KeyPath``) VALUES ('AppFilesComp', '{3E7F2C91-5B12-4A44-9D08-72E1B3A00101}', 'INSTALLFOLDER', 4, NULL, 'RegInstall')"
    Invoke-Sql "INSERT INTO ``Component`` (``Component``, ``ComponentId``, ``Directory_``, ``Attributes``, ``Condition``, ``KeyPath``) VALUES ('StartMenuShortcutComp', '{3E7F2C91-5B12-4A44-9D08-72E1B3A00102}', 'ProgramMenuFolder', 4, NULL, 'RegStartMenu')"
    Invoke-Sql "INSERT INTO ``Component`` (``Component``, ``ComponentId``, ``Directory_``, ``Attributes``, ``Condition``, ``KeyPath``) VALUES ('DesktopShortcutComp', '{3E7F2C91-5B12-4A44-9D08-72E1B3A00103}', 'DesktopFolder', 4, NULL, 'RegDesktop')"

    Invoke-Sql "INSERT INTO ``FeatureComponents`` (``Feature_``, ``Component_``) VALUES ('MainFeature', 'AppFilesComp')"
    Invoke-Sql "INSERT INTO ``FeatureComponents`` (``Feature_``, ``Component_``) VALUES ('MainFeature', 'StartMenuShortcutComp')"
    Invoke-Sql "INSERT INTO ``FeatureComponents`` (``Feature_``, ``Component_``) VALUES ('MainFeature', 'DesktopShortcutComp')"

    # Registry KeyPaths (Root=1 -> HKEY_CURRENT_USER)
    Invoke-Sql "INSERT INTO ``Registry`` (``Registry``, ``Root``, ``Key``, ``Name``, ``Value``, ``Component_``) VALUES ('RegInstall', 1, 'Software\BrainKeyboard\BrainTranslate', 'Installed', '#1', 'AppFilesComp')"
    Invoke-Sql "INSERT INTO ``Registry`` (``Registry``, ``Root``, ``Key``, ``Name``, ``Value``, ``Component_``) VALUES ('RegStartMenu', 1, 'Software\BrainKeyboard\BrainTranslate', 'StartMenuShortcut', '#1', 'StartMenuShortcutComp')"
    Invoke-Sql "INSERT INTO ``Registry`` (``Registry``, ``Root``, ``Key``, ``Name``, ``Value``, ``Component_``) VALUES ('RegDesktop', 1, 'Software\BrainKeyboard\BrainTranslate', 'DesktopShortcut', '#1', 'DesktopShortcutComp')"

    # Files (Attributes=16384 -> msidbFileAttributesCompressed)
    $exeSize = (Get-Item -LiteralPath $exePath).Length
    $cfgSize = (Get-Item -LiteralPath $cfgPath).Length
    $readmeSize = (Get-Item -LiteralPath $readmePath).Length
    Invoke-Sql ("INSERT INTO ``File`` (``File``, ``Component_``, ``FileName``, ``FileSize``, ``Version``, ``Language``, ``Attributes``, ``Sequence``) VALUES ('BrainKeyboard.exe', 'AppFilesComp', 'BRAINK~1.EXE|BrainKeyboard.exe', {0}, '{1}.0', '0', 16384, 1)" -f $exeSize, $Version)
    Invoke-Sql ("INSERT INTO ``File`` (``File``, ``Component_``, ``FileName``, ``FileSize``, ``Version``, ``Language``, ``Attributes``, ``Sequence``) VALUES ('BrainKeyboard.exe.config', 'AppFilesComp', 'BRAINK~1.CON|BrainKeyboard.exe.config', {0}, NULL, NULL, 16384, 2)" -f $cfgSize)
    Invoke-Sql ("INSERT INTO ``File`` (``File``, ``Component_``, ``FileName``, ``FileSize``, ``Version``, ``Language``, ``Attributes``, ``Sequence``) VALUES ('README.md', 'AppFilesComp', 'README.md', {0}, NULL, NULL, 16384, 3)" -f $readmeSize)

    # Media referencing embedded CAB stream
    Invoke-Sql "INSERT INTO ``Media`` (``DiskId``, ``LastSequence``, ``DiskPrompt``, ``Cabinet``, ``VolumeLabel``, ``Source``) VALUES (1, 3, NULL, '#$cabName', NULL, NULL)"

    # Embed icon & CAB binary streams
    Insert-Stream 'Icon' 'Name' 'Data' 'AppIcon.ico' $icoPath
    Insert-Stream '_Streams' 'Name' 'Data' $cabName $cabPath

    # Shortcuts (Start Menu & Desktop)
    Invoke-Sql "INSERT INTO ``Shortcut`` (``Shortcut``, ``Directory_``, ``Name``, ``Component_``, ``Target``, ``Arguments``, ``Description``, ``Hotkey``, ``Icon_``, ``IconIndex``, ``ShowCmd``, ``WkDir``) VALUES ('StartMenuShortcut', 'ProgramMenuFolder', 'BRAINT~1|Brain Translate', 'StartMenuShortcutComp', '[#BrainKeyboard.exe]', NULL, 'Windows Floating AI Translator', NULL, 'AppIcon.ico', 0, 1, 'INSTALLFOLDER')"
    Invoke-Sql "INSERT INTO ``Shortcut`` (``Shortcut``, ``Directory_``, ``Name``, ``Component_``, ``Target``, ``Arguments``, ``Description``, ``Hotkey``, ``Icon_``, ``IconIndex``, ``ShowCmd``, ``WkDir``) VALUES ('DesktopShortcut', 'DesktopFolder', 'BRAINT~1|Brain Translate', 'DesktopShortcutComp', '[#BrainKeyboard.exe]', NULL, 'Windows Floating AI Translator', NULL, 'AppIcon.ico', 0, 1, 'INSTALLFOLDER')"

    # Clean directory removal on uninstall
    Invoke-Sql "INSERT INTO ``RemoveFile`` (``FileKey``, ``Component_``, ``FileName``, ``DirProperty``, ``InstallMode``) VALUES ('RemoveInstallFolder', 'AppFilesComp', NULL, 'INSTALLFOLDER', 2)"

    # Major upgrade rule
    Invoke-Sql ("INSERT INTO ``Upgrade`` (``UpgradeCode``, ``VersionMin``, ``VersionMax``, ``Language``, ``Attributes``, ``Remove``, ``ActionProperty``) VALUES ('{0}', '0.0.0', '{1}', NULL, 256, NULL, 'WIX_UPGRADE_DETECTED')" -f $upgradeCode, $Version)

    # Standard InstallExecuteSequence
    $execSeq = @(
        @('FindRelatedProducts', $null, 100),
        @('ValidateProductID', $null, 700),
        @('CostInitialize', $null, 800),
        @('FileCost', $null, 900),
        @('CostFinalize', $null, 1000),
        @('InstallValidate', $null, 1400),
        @('RemoveExistingProducts', $null, 1450),
        @('InstallInitialize', $null, 1500),
        @('ProcessComponents', $null, 1600),
        @('UnpublishFeatures', $null, 1800),
        @('RemoveRegistryValues', $null, 2600),
        @('RemoveShortcuts', $null, 3200),
        @('RemoveFiles', $null, 3500),
        @('RemoveFolders', $null, 3600),
        @('CreateFolders', $null, 3700),
        @('InstallFiles', $null, 4000),
        @('CreateShortcuts', $null, 4500),
        @('WriteRegistryValues', $null, 5000),
        @('RegisterUser', $null, 6000),
        @('RegisterProduct', $null, 6100),
        @('PublishFeatures', $null, 6300),
        @('PublishProduct', $null, 6400),
        @('InstallFinalize', $null, 6600)
    )
    foreach ($a in $execSeq) {
        $condSql = if ($null -eq $a[1]) { 'NULL' } else { "'" + $a[1] + "'" }
        Invoke-Sql ("INSERT INTO ``InstallExecuteSequence`` (``Action``, ``Condition``, ``Sequence``) VALUES ('{0}', {1}, {2})" -f $a[0], $condSql, $a[2])
    }

    # Clean minimal InstallUISequence (uses Windows Installer native progress UI without needing custom Dialog tables)
    $uiSeq = @(
        @('FindRelatedProducts', $null, 100),
        @('CostInitialize', $null, 800),
        @('FileCost', $null, 900),
        @('CostFinalize', $null, 1000),
        @('ExecuteAction', $null, 1300)
    )
    foreach ($a in $uiSeq) {
        Invoke-Sql ("INSERT INTO ``InstallUISequence`` (``Action``, ``Condition``, ``Sequence``) VALUES ('{0}', NULL, {1})" -f $a[0], $a[2])
    }

    # AdminExecuteSequence (enables msiexec /a administrative extraction)
    $adminSeq = @(
        @('CostInitialize', $null, 800),
        @('FileCost', $null, 900),
        @('CostFinalize', $null, 1000),
        @('InstallValidate', $null, 1400),
        @('InstallInitialize', $null, 1500),
        @('InstallAdminPackage', $null, 3900),
        @('InstallFiles', $null, 4000),
        @('InstallFinalize', $null, 6600)
    )
    foreach ($a in $adminSeq) {
        Invoke-Sql ("INSERT INTO ``AdminExecuteSequence`` (``Action``, ``Condition``, ``Sequence``) VALUES ('{0}', NULL, {1})" -f $a[0], $a[2])
    }

    # SummaryInformation stream (required for Windows Installer to recognize the .msi)
    $sum = $db.SummaryInformation(12)
    $sum.Property(1) = 1252                                           # Codepage
    $sum.Property(2) = 'Brain Translate'                              # Title
    $sum.Property(3) = 'Brain Translate — Windows Floating Translator'# Subject
    $sum.Property(4) = 'Brain Keyboard'                               # Author
    $sum.Property(5) = 'Installer'                                    # Keywords
    $sum.Property(6) = 'Windows Floating AI Translator (Per-User MSI)'# Comments
    $sum.Property(7) = 'Intel;1033'                                   # Template
    $sum.Property(9) = $packageCode                                   # Revision Number (PackageCode)
    $sum.Property(14) = 200                                           # PageCount (MSI schema 2.0)
    $sum.Property(15) = 2                                             # WordCount (compressed source)
    $sum.Property(18) = 'Brain Keyboard Build Script'                 # Creating Application
    $sum.Property(19) = 2                                             # Security (read-only recommended)
    $sum.Persist()
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($sum)

    $db.Commit()
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($db)
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($installer)

    Write-Output "MSI: $OutputMsi"
} finally {
    Remove-Item -LiteralPath $workDir -Recurse -Force -ErrorAction SilentlyContinue
}
