$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function ConvertTo-Base64Url([byte[]] $Bytes) {
    return [Convert]::ToBase64String($Bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

$config = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\bot.config.json') -Raw | ConvertFrom-Json
if ($config.repo -notmatch '^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$' -or
    $config.bot.slug -notmatch '^[a-z0-9-]+$' -or
    $config.bot.appId -notmatch '^[1-9][0-9]*$') {
    throw 'Invalid repository or GitHub App settings in bot.config.json.'
}

$keyPath = [Environment]::GetEnvironmentVariable(
    "$($config.bot.slug.ToUpperInvariant().Replace('-', '_'))_KEY")
if (-not $keyPath) {
    $localConfigPath = Join-Path (Join-Path $HOME ".$($config.bot.slug)") 'config.json'
    if (-not (Test-Path -LiteralPath $localConfigPath -PathType Leaf)) {
        throw "Local app configuration not found at $localConfigPath. See docs/github-app.md."
    }
    $localConfig = Get-Content -LiteralPath $localConfigPath -Raw | ConvertFrom-Json
    $keyPath = $localConfig.keyPath
}
if (-not $keyPath -or -not (Test-Path -LiteralPath $keyPath -PathType Leaf)) {
    throw 'GitHub App private key not found. See docs/github-app.md.'
}

$now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$token = $null
$stateDir = Join-Path $HOME ".$($config.bot.slug)"
$cachePath = Join-Path $stateDir 'token.cache'
if ($IsWindows -and (Test-Path -LiteralPath $cachePath -PathType Leaf)) {
    $encryptedCache = Get-Content -LiteralPath $cachePath -Raw
    $secureCache = ConvertTo-SecureString -String $encryptedCache
    $cacheJson = [System.Net.NetworkCredential]::new('', $secureCache).Password
    $cache = $cacheJson | ConvertFrom-Json
    if ($cache.repo -eq $config.repo -and $cache.slug -eq $config.bot.slug -and
        $cache.appId -eq $config.bot.appId -and $cache.reusableUntil -gt $now) {
        $token = $cache.token
    }
}

if (-not $token) {
    $header = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes('{"alg":"RS256","typ":"JWT"}'))
    $payloadJson = @{ iat = $now - 60; exp = $now + 540; iss = "$($config.bot.appId)" } | ConvertTo-Json -Compress
    $payload = ConvertTo-Base64Url ([Text.Encoding]::UTF8.GetBytes($payloadJson))
    $rsa = [Security.Cryptography.RSA]::Create()
    try {
        $rsa.ImportFromPem((Get-Content -LiteralPath $keyPath -Raw))
        $signature = $rsa.SignData(
            [Text.Encoding]::UTF8.GetBytes("$header.$payload"),
            [Security.Cryptography.HashAlgorithmName]::SHA256,
            [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    }
    finally {
        $rsa.Dispose()
    }

    $jwt = "$header.$payload.$(ConvertTo-Base64Url $signature)"
    $headers = @{
        Authorization = "Bearer $jwt"
        Accept = 'application/vnd.github+json'
        'X-GitHub-Api-Version' = '2022-11-28'
    }
    $app = Invoke-RestMethod -Uri 'https://api.github.com/app' -Headers $headers
    if ($app.slug -ne $config.bot.slug) {
        throw 'The authenticated GitHub App does not match the configured slug.'
    }
    $installation = Invoke-RestMethod -Uri "https://api.github.com/repos/$($config.repo)/installation" -Headers $headers
    $repositoryName = $config.repo.Split('/')[1]
    $body = @{ repositories = @($repositoryName) } | ConvertTo-Json -Compress
    $result = Invoke-RestMethod -Method Post `
        -Uri "https://api.github.com/app/installations/$($installation.id)/access_tokens" `
        -Headers $headers -ContentType 'application/json' -Body $body
    if (-not $result.token) {
        throw 'GitHub did not return an installation token.'
    }
    $token = $result.token

    if ($IsWindows) {
        $expiresAt = ([DateTimeOffset] $result.expires_at).ToUnixTimeSeconds()
        $reusableUntil = [Math]::Min($now + 3000, $expiresAt - 300)
        if ($reusableUntil -le $now) {
            throw 'GitHub returned an installation token that expires too soon.'
        }
        $cacheJson = @{
            repo = $config.repo
            slug = $config.bot.slug
            appId = $config.bot.appId
            token = $token
            reusableUntil = $reusableUntil
        } | ConvertTo-Json -Compress
        $encryptedCache = ConvertFrom-SecureString (ConvertTo-SecureString -String $cacheJson -AsPlainText -Force)
        [IO.Directory]::CreateDirectory($stateDir) | Out-Null
        $temporaryCache = Join-Path $stateDir "token-$([Guid]::NewGuid().ToString('N')).tmp"
        try {
            [IO.File]::WriteAllText($temporaryCache, $encryptedCache)
            [IO.File]::Move($temporaryCache, $cachePath, $true)
        }
        finally {
            if (Test-Path -LiteralPath $temporaryCache) {
                Remove-Item -LiteralPath $temporaryCache -Force
            }
        }
    }
}

$ghConfigDir = Join-Path ([IO.Path]::GetTempPath()) "gh-bot-$([Guid]::NewGuid().ToString('N'))"
try {
    [IO.Directory]::CreateDirectory($ghConfigDir) | Out-Null
    $env:GH_CONFIG_DIR = $ghConfigDir
    $env:GH_HOST = 'github.com'
    $env:GH_PROMPT_DISABLED = '1'
    $env:GH_TOKEN = $token
    Remove-Item Env:\GH_ENTERPRISE_TOKEN, Env:\GITHUB_ENTERPRISE_TOKEN, Env:\GH_DEBUG -ErrorAction SilentlyContinue
    & gh @args
    $exitCode = $LASTEXITCODE
}
finally {
    if (Test-Path -LiteralPath $ghConfigDir) {
        Remove-Item -LiteralPath $ghConfigDir -Recurse -Force
    }
}
exit $exitCode
