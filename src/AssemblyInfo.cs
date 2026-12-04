using System.Reflection;
[assembly: AssemblyCompany("Open Dwell contributors")]
[assembly: AssemblyProduct("Open Dwell")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Open Dwell contributors")]
[assembly: AssemblyTrademark("")]
#if STARTUP_LAUNCHER
[assembly: AssemblyTitle("Open Dwell Startup")]
[assembly: AssemblyDescription("Optional Windows sign-in launcher for Open Dwell")]
#else
[assembly: AssemblyTitle("Open Dwell")]
[assembly: AssemblyDescription("Mouse-only dwell clicking accessibility application")]
#endif
