param([switch]$Publish)

$ErrorActionPreference = 'Stop'
$web = Join-Path $PSScriptRoot 'Builds\Web'
$index = Join-Path $web 'index.html'
if (!(Test-Path -LiteralPath $index -PathType Leaf)) {
    throw 'Chua co Builds/Web/index.html. Hay chay BayBay > Build Web trong Unity truoc.'
}

# Check the files referenced by the BayBay template, including their build hashes.
$html = Get-Content -LiteralPath $index -Raw
foreach ($suffix in '.loader.js', '.data.unityweb', '.framework.js.unityweb', '.wasm.unityweb') {
    $pattern = '"(Build/[\w.-]+' + [regex]::Escape($suffix) + ')"'
    if ($html -notmatch $pattern) { throw "index.html thieu duong dan $suffix" }
    $file = Get-Item -LiteralPath (Join-Path $web $Matches[1])
    if (!$file.Length) { throw "File rong: $file" }
}

function Invoke-BayBayGit {
    & git @args
    if ($LASTEXITCODE -ne 0) { throw "Git gap loi ($LASTEXITCODE). Da dung." }
}

$repo = 'https://github.com/HGKhanhVy/bay-bay.git'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('bay-pages-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $stage | Out-Null
try {
    Invoke-BayBayGit clone --quiet --depth 1 --single-branch --branch gh-pages $repo $stage
    # Only replace generated output in this temporary clone. Keep Pages configuration.
    Invoke-BayBayGit -C $stage rm -qr --ignore-unmatch -- Build StreamingAssets
    foreach ($name in 'index.html', 'Build', 'StreamingAssets') {
        $src = Join-Path $web $name
        if (Test-Path -LiteralPath $src) {
            Copy-Item -LiteralPath $src -Destination $stage -Recurse -Force
        }
    }
    Invoke-BayBayGit -C $stage add -A -- .
    $changes = Invoke-BayBayGit -C $stage diff --cached --stat
    if (!$changes) { Write-Host 'Ban web da giong gh-pages.'; return }
    $changes
    if (!$Publish) { Write-Host 'Chi xem truoc. Them -Publish de day len gh-pages.'; return }
    Invoke-BayBayGit -C $stage commit -m 'Update Bay Bay WebGL build'
    Invoke-BayBayGit -C $stage push origin HEAD:refs/heads/gh-pages
    Write-Host 'Da push gh-pages. Xem tien trinh tai https://github.com/HGKhanhVy/bay-bay/actions'
} finally {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
