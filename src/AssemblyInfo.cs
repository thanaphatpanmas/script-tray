using System.Reflection;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

// Shown in Explorer → Properties → Details.
[assembly: AssemblyTitle(AppInfo.Name)]
[assembly: AssemblyProduct(AppInfo.Name)]
[assembly: AssemblyDescription("Notification-area menus for Script Runner and Project Launcher")]
[assembly: AssemblyCompany("Thanaphat Panmas")]
[assembly: AssemblyCopyright("Copyright © 2026 Thanaphat Panmas")]
[assembly: AssemblyVersion(AppInfo.Version + ".0")]
[assembly: AssemblyFileVersion(AppInfo.Version + ".0")]
[assembly: AssemblyInformationalVersion(AppInfo.Version)]
[assembly: ComVisible(false)]
