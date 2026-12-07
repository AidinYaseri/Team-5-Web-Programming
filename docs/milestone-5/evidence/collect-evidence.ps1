# Collects the Azure deployment evidence for WI-7 (#80) into this folder.
# Run from the repository root after `aspire deploy`, signed in with `az login`:
#   powershell -ExecutionPolicy Bypass -File docs/milestone-5/evidence/collect-evidence.ps1
# It writes names, types, regions, URLs and image tags only: no secret, no resource id, no subscription id.
param([string]$ResourceGroup = "rg-team5-animal")

$ErrorActionPreference = "Stop"
$folder = $PSScriptRoot
$stamp = (Get-Date).ToString("yyyy-MM-dd HH:mm")

function Save($name, $title, $lines) {
    $text = @("# $title", "Resource group: $ResourceGroup", "Collected: $stamp", "") + $lines
    # Safety net: blank out anything that looks like a subscription id, even though nothing above prints one.
    $text = $text | ForEach-Object { $_ -replace '[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}', 'xxxx' }
    Set-Content -Path (Join-Path $folder $name) -Value $text -Encoding UTF8
    Write-Host "Wrote docs/milestone-5/evidence/$name"
}

# 1. Every resource in the group.
$resources = (az resource list -g $ResourceGroup -o json | ConvertFrom-Json)
Save "azure-resources.txt" "Azure resources" (
    $resources | Sort-Object type, name | Select-Object name, type, location |
        Format-Table -AutoSize | Out-String -Width 200 -Stream | Where-Object { $_.Trim() -ne "" })

# 2. The container apps: public or not, URL, state and replicas.
$apps = (az containerapp list -g $ResourceGroup -o json | ConvertFrom-Json)
Save "container-apps.txt" "Container apps" (
    $apps | Sort-Object name | ForEach-Object {
        [pscustomobject]@{
            app      = $_.name
            external = $_.properties.configuration.ingress.external
            url      = "https://" + $_.properties.configuration.ingress.fqdn
            running  = $_.properties.runningStatus
            replicas = "{0}-{1}" -f $_.properties.template.scale.minReplicas, $_.properties.template.scale.maxReplicas
        }
    } | Format-Table -AutoSize | Out-String -Width 200 -Stream | Where-Object { $_.Trim() -ne "" })

# 3. The images in the container registry, with their tags.
$acr = (az acr list -g $ResourceGroup -o json | ConvertFrom-Json) | Select-Object -First 1
$imageLines = @("Registry: $($acr.loginServer)", "")
foreach ($repo in (az acr repository list -n $acr.name -o json | ConvertFrom-Json)) {
    $tags = (az acr repository show-tags -n $acr.name --repository $repo --orderby time_desc -o json | ConvertFrom-Json)
    $imageLines += "{0,-10} {1}" -f $repo, ($tags -join ", ")
}
Save "acr-images.txt" "Container registry images" $imageLines

# 4. Quick public checks, the same ones as "Check it" in deployment.md.
$checks = @()
foreach ($app in $apps) {
    $base = "https://" + $app.properties.configuration.ingress.fqdn
    $paths = switch ($app.name) {
        "catalog"   { @("/health", "/api/pets", "/api/shelters") }
        "users"     { @("/health", "/api/users/me") }
        "adoptions" { @("/health", "/api/notifications") }
        "keycloak" { @("/realms/animal/.well-known/openid-configuration") }
        default    { @("/") }
    }
    foreach ($path in $paths) {
        try { $code = (Invoke-WebRequest -Uri ($base + $path) -UseBasicParsing -TimeoutSec 60).StatusCode }
        catch { $code = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { "no answer" } }
        $checks += "{0,-10} {1,-50} {2}" -f $app.name, $path, $code
    }
}
Save "http-checks.txt" "HTTP checks (expected: 200, except users /api/users/me and adoptions /api/notifications = 401 without a token)" $checks
