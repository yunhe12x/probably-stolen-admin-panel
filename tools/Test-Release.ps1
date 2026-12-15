# Run in a fresh PowerShell 7 process after a Release build.
param(
    [Parameter(Mandatory)][string]$GameDir,
    [string]$Package = (Join-Path $PSScriptRoot '../AdminPanel/mod')
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'Probably Stolen_Data/Managed'
$Package = (Resolve-Path -LiteralPath $Package).Path
$entries = @(Get-ChildItem -LiteralPath $Package -Force)
if ($entries.Count -ne 2 -or $entries.Name -notcontains 'manifest.xml' -or $entries.Name -notcontains 'AdminPanel.dll') {
    throw 'The Workshop package must contain only AdminPanel.dll and manifest.xml.'
}
$manifest = ([xml](Get-Content -LiteralPath (Join-Path $Package 'manifest.xml') -Raw)).Mod
if ($manifest.ID -ne 'admin_panel' -or $manifest.Assemblies.Assembly -ne 'AdminPanel.dll' -or
    $null -eq $manifest.Capabilities -or $manifest.Capabilities -ne '') {
    throw 'Unexpected mod ID, assembly or capabilities.'
}

[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
$gameVersion = [ModGameVersion]::Current
if ([ModGameVersion]::NeedsWarning([string[]]@($manifest.GameVersions.Version))) {
    throw "Game $gameVersion is outside the declared versions."
}
$dll = Join-Path $Package 'AdminPanel.dll'
$references = [string[]](Get-ChildItem -LiteralPath $managed -Filter '*.dll' -File).BaseName
$scan = [ModScanner]::Scan([string[]]@($dll), $references, $Package, $false)
if ($scan.Error -or $scan.Refused -or $scan.MethodsScanned -le 0 -or $scan.Capabilities.Count -or
    $scan.Findings.Count -or $scan.HardFlags.Count -or $scan.Pending.Count) {
    throw "Workshop scan failed. $($scan.Error) $($scan.FormatFindings(20))"
}
Write-Output "Game $gameVersion, scanner $([ModScanner]::VERSION), $($scan.MethodsScanned) methods, no findings or capabilities."

# A build can still succeed when a game update renames a private patch target.
$assembly = [Reflection.Assembly]::LoadFrom($dll)
if ($assembly.GetName().Version.ToString(3) -ne $manifest.ModVersion) { throw 'Version mismatch.' }
$flags = [Reflection.BindingFlags]'Public,NonPublic,Instance,Static'
$count = 0
foreach ($type in $assembly.GetTypes()) {
    foreach ($patch in $type.CustomAttributes | Where-Object { $_.AttributeType.Name -eq 'HarmonyPatch' }) {
        $target = $patch.ConstructorArguments[0].Value
        $name = $patch.ConstructorArguments[1].Value
        if ($patch.ConstructorArguments.Count -eq 3) {
            if ($patch.ConstructorArguments[2].Value -ne [int][HarmonyLib.MethodType]::Getter) {
                throw "Unknown patch type on $type."
            }
            $name = "get_$name"
        }
        $method = $target.GetMethod($name, $flags)
        if (!$method) { throw "Missing patch target $target.$name." }
        foreach ($handler in $type.GetMethods($flags) | Where-Object { $_.Name -in 'Prefix','Postfix' }) {
            foreach ($parameter in $handler.GetParameters()) {
                $key = $parameter.Name
                $actual = $parameter.ParameterType
                if ($actual.IsByRef) { $actual = $actual.GetElementType() }
                $expected = if ($key -eq '__result') { $method.ReturnType }
                    elseif ($key -eq '__instance') { $target }
                    elseif ($key.StartsWith('___')) { $target.GetField($key.Substring(3), $flags).FieldType }
                    else { ($method.GetParameters() | Where-Object Name -eq $key).ParameterType }
                if ($actual -ne $expected) { throw "Incompatible $target.$name parameter $key." }
            }
        }
        $count++
    }
}
if (!$count) { throw 'No Harmony patches found.' }
Write-Output "Admin Panel $($manifest.ModVersion), $count patch targets verified."
Get-FileHash -LiteralPath $entries.FullName -Algorithm SHA256
