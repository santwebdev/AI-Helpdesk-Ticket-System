# Windows PowerShell scripts

Use a 64-bit PowerShell terminal on Windows x64. From the project root:

| Command | Purpose |
|---|---|
| `.\scripts\setup.ps1` | Install pinned local Windows SDK, restore packages, prepare/train/evaluate, migrate, test and build |
| `.\scripts\start.ps1` | Start API and Angular; Ctrl+C stops both process trees |
| `.\scripts\train.ps1` | Prepare data, retrain the model and regenerate reports; restart API afterward |
| `.\scripts\verify.ps1` | Restore/build, check migration consistency, run backend tests and build Angular |
| `.\scripts\install-dotnet.ps1` | Download Windows x64 SDK with Microsoft SHA512 validation into `.tools\dotnet` |
| `.\scripts\dotnet.ps1 --info` | Run the local SDK; accepts normal dotnet arguments |

`common.ps1` contains shared helpers and platform checks; do not run it directly. Bash/macOS installers have been removed. The scripts resolve paths from their own location, support project folders with spaces, stop on native tool errors, and preserve the caller's working directory. npm uses `npm.cmd` to avoid the npm.ps1 execution-policy issue.

If necessary, use `Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned` in the current terminal before running scripts. For downloaded ZIPs, verify the source and unblock the ZIP in Windows file Properties before extracting. Organization policy can override process policy; contact your administrator in that case.

Python is used only for dataset preparation, with its standard library. Initial SDK/package/dataset downloads need internet; startup uses local files. Current scripts target Windows x64; ARM64 and other operating systems are outside this setup. The application source remains portable.
