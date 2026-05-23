@echo off
pushd "%~dp0"
set "SCRIPT_DIR=%~dp0"
set "SCRIPT_PATH=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "iex ((gc $env:SCRIPT_PATH -Raw) -replace '(?s)^.*#---POWERSHELL---','')"
popd
pause
exit /b

#---POWERSHELL---
$port = 8000
$listener = New-Object System.Net.HttpListener
# We must use '*' to accept any Host header (like boing.localhost).
# Note: On Windows, binding to '*' requires running PowerShell as Administrator.
$listener.Prefixes.Add("http://*:$port/")
$listener.Start()

Write-Host "Serving files on http://localhost:$port/ (and subdomains)"

$mimeTypes = @{
    ".html" = "text/html; charset=utf-8"
    ".css"  = "text/css; charset=utf-8"
    ".js"   = "application/javascript; charset=utf-8"
    ".json" = "application/json; charset=utf-8"
    ".png"  = "image/png"
    ".jpg"  = "image/jpeg"
    ".jpeg" = "image/jpeg"
    ".gif"  = "image/gif"
    ".svg"  = "image/svg+xml"
}

$scriptDir = if ($env:SCRIPT_DIR) { $env:SCRIPT_DIR } else { $PSScriptRoot }

try {
    while ($listener.IsListening) {
        $context = $listener.GetContext()
        $request = $context.Request
        $response = $context.Response

        # Determine the base directory based on the subdomain
        $baseDir = $scriptDir
        $hostName = $request.Url.Host # e.g., "boing.localhost" or "localhost"

        if ($hostName -match '^([^.]+)\.localhost$') {
            $subdomain = $Matches[1]
            if ($subdomain -ne "www") {
                $baseDir = Join-Path $scriptDir $subdomain
            }
        }

        $urlPath = $request.Url.LocalPath.TrimStart('/')
        if ([string]::IsNullOrEmpty($urlPath)) {
            $urlPath = "index.html"
        }
        $filePath = Join-Path $baseDir $urlPath

        Write-Host "Request: $($request.HttpMethod) $hostName/$urlPath"

        if (Test-Path $filePath -PathType Leaf) {
            $ext = [System.IO.Path]::GetExtension($filePath).ToLower()
            $contentType = "application/octet-stream"
            if ($mimeTypes.ContainsKey($ext)) {
                $contentType = $mimeTypes[$ext]
            }
            $response.ContentType = $contentType

            $bytes = [System.IO.File]::ReadAllBytes($filePath)
            $response.ContentLength64 = $bytes.Length
            $response.OutputStream.Write($bytes, 0, $bytes.Length)
            Write-Host "Response: 200 OK ($($bytes.Length) bytes)"
        } else {
            $response.StatusCode = 404
            $bytes = [System.Text.Encoding]::UTF8.GetBytes("404 Not Found")
            $response.ContentType = "text/plain; charset=utf-8"
            $response.ContentLength64 = $bytes.Length
            $response.OutputStream.Write($bytes, 0, $bytes.Length)
            Write-Host "Response: 404 Not Found"
        }
        $response.Close()
    }
} finally {
    $listener.Stop()
    Write-Host "Server stopped."
}
