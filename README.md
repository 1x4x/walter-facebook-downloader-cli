# Walter Facebook Downloader

Download public Facebook video and Reel links you have permission to save. Requires .NET 10 and [yt-dlp](https://github.com/yt-dlp/yt-dlp) on PATH or beside the executable. Install FFmpeg on PATH for formats requiring separate audio and video streams. Login-only content is unsupported.

## Windows

Extract the entire package and open PowerShell in its directory. Replace the sample URL with a real video link.

    .\walter.exe download "https://www.facebook.com/reel/123456789"
    .\walter.exe history

Pass several quoted URLs separated by spaces for batch downloads. Exit codes are 0 for success, 1 for a failed operation and 2 for incorrect command syntax.

## Build from source

With the .NET 10 SDK and yt-dlp on PATH, run from the project directory.

    dotnet run -- download "https://www.facebook.com/watch/?v=123456789"
    dotnet publish -c Release

## Storage

WalterData in the current working directory contains videos/ and downloads.json. Set WALTER_HOME to an absolute directory to share history across working directories. Each successful download stores the full URL, absolute file path and UTC timestamp in plain text. Keep this folder private. Identical links are skipped while their files exist. Only one process can use a database at once.

If extraction fails, check that the video is public and update yt-dlp. The Windows package includes the upstream [yt-dlp executable](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.12.12). See its [license and dependency notices](https://github.com/yt-dlp/yt-dlp#licensing).
