# Verified environment

Execution is on the development Mac, not remote Linux. Initial inspection on 22 November 2026:

| Component | Observed |
|---|---|
| Kernel / architecture | Darwin 25.6.0 / arm64 |
| macOS | 26.7.1 (25G241) |
| Pre-existing .NET SDKs | 6.0.425, 7.0.317, 9.0.306 |
| Node / npm | 20.19.5 / 10.8.2 |
| Global Angular CLI | 16.2.16; not used by this project |
| Python | 3.9.6 |
| Workspace | Empty; no existing repository or AGENTS.md |

Installed **locally** in `.tools/dotnet`: SDK 10.0.404, runtime 10.0.15, native osx-arm64. Microsoft SHA512:

```
1c9a13f625d0c08f08ef5a53597bababe3d2473527e98db2199210940c69dd5fc599a39a4d7c30ebf297ca2334a81b2f64b9bf05ff99585de9af4a5d85215e96
```

No global tools were replaced or upgraded. Angular 21 supports Node ^20.19.0; local Angular CLI is used through npm. Node 20's own support lifecycle is separate: for a new long-lived installation use Node 24 LTS (see README), which Angular 21 also supports.

Sources: [Angular version compatibility](https://angular.dev/reference/versions), [Angular support](https://angular.dev/reference/releases), [official .NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [ML.NET package](https://www.nuget.org/packages/Microsoft.ML/5.0.1).
