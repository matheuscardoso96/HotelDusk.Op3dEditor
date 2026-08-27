# Runtime / startup

This build is **.NET 8 / CoreCLR**.

It is fully self-contained for both:
- .NET 8 runtime
- Windows App SDK runtime

Important project properties:

```xml
<TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>
<RuntimeIdentifier>win-x64</RuntimeIdentifier>
<SelfContained>true</SelfContained>
<UseWinUI>true</UseWinUI>
<WindowsPackageType>None</WindowsPackageType>
<WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>
```

Do NOT add `WindowsAppSdkBootstrapInitialize=false`.
The Windows App SDK is allowed to configure the proper startup initializers.

The Win32 manifest also uses the correct Per-Monitor-V2 declaration:

```xml
<dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">
  PerMonitorV2, PerMonitor
</dpiAwareness>
```

After replacing an older build, delete:

```cmd
rmdir /s /q bin
rmdir /s /q obj
```

Then restore/rebuild x64.
