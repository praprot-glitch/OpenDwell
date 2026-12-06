using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Package-specific behavior stays out of the desktop installer build.
public static class OpenDwellRuntime {
 public const string StartupTaskId="OpenDwellStartup";
 public static bool IsStoreBuild { get {
#if STORE_BUILD
  return true;
#else
  return false;
#endif
 } }
 public static bool NativeCursorEnabled { get { return !IsStoreBuild; } }
 static readonly Lazy<string> storeDirectory=new Lazy<string>(FindStoreDirectory);
 static string previewDirectory;
 public static string SettingsPath { get { return DataFile("OpenDwell.settings"); } }
 public static string ThemePath { get { return DataFile("OpenDwell.theme"); } }
 public static string PositionPath { get { return DataFile("OpenDwell.position"); } }
 public static string ErrorLogPath { get { return IsStoreBuild?DataFile("OpenDwell-error.txt"):Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenDwell-error.txt"); } }
 public static string DiagnosticsEnabledPath { get { return IsStoreBuild?DataFile("OpenDwell-diagnostics.enabled"):Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenDwell-diagnostics.enabled"); } }
 public static string DiagnosticsLogPath { get { return IsStoreBuild?DataFile("OpenDwell-diagnostics.txt"):Path.Combine(Path.GetTempPath(),"OpenDwell-diagnostics.txt"); } }
 static string DataFile(string name){return Path.Combine(IsStoreBuild?(previewDirectory??storeDirectory.Value):Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),name);}
 // Only the validated --preview* utility branch calls this before constructing a form.
 // Selecting a preview location is pure; normal application startup never calls it.
 public static void ConfigurePreviewData(string imagePath){if(IsStoreBuild){string output=Path.GetFullPath(imagePath);previewDirectory=Path.Combine(Path.GetDirectoryName(output),"PreviewData");}}

 // Reading paths never creates directories. Only actual runtime writes do so.
 static void PrepareWrite(string path){if(IsStoreBuild){string parent=Path.GetDirectoryName(path);if(!string.IsNullOrEmpty(parent))Directory.CreateDirectory(parent);}}
 public static void WriteAllLines(string path,string[] contents){PrepareWrite(path);File.WriteAllLines(path,contents);}
 public static void WriteAllText(string path,string contents){PrepareWrite(path);File.WriteAllText(path,contents);}
 public static void AppendAllText(string path,string contents){PrepareWrite(path);File.AppendAllText(path,contents);}
 public static void OpenStartupSettings(){Process.Start(new ProcessStartInfo("ms-settings:startupapps"){UseShellExecute=true});}

 static string FindStoreDirectory(){return ResolveStoreDirectory(NativeLocalAppData(),CurrentPackageFamily());}
 static string ResolveStoreDirectory(string localAppData,string family){
  if(string.IsNullOrEmpty(localAppData)||!Path.IsPathRooted(localAppData))throw new InvalidOperationException("A rooted local application data path is required.");
  if(string.IsNullOrEmpty(family))return Path.Combine(localAppData,"OpenDwell","StorePreview");
  if(family=="."||family==".."||family.IndexOfAny(Path.GetInvalidFileNameChars())>=0||family.IndexOf('\\')>=0||family.IndexOf('/')>=0)
   throw new InvalidOperationException("Invalid package family name.");
  return Path.Combine(localAppData,"Packages",family,"LocalState","OpenDwell");
 }
 static string CurrentPackageFamily(){
  uint length=0;int result=GetCurrentPackageFamilyName(ref length,null);
  if(result==15700)return null; // APPMODEL_ERROR_NO_PACKAGE: loose Store preview only.
  if(result!=122||length==0||length>32768)throw new Win32Exception(result,"Could not determine package identity.");
  var family=new StringBuilder((int)length);result=GetCurrentPackageFamilyName(ref length,family);
  if(result!=0)throw new Win32Exception(result,"Could not read package identity.");
  if(family.Length==0)throw new InvalidOperationException("The package family name is empty.");
  return family.ToString();
 }
 static string NativeLocalAppData(){
  // Avoid AppData package redirection before constructing Packages/<family>/LocalState.
  Guid folder=new Guid("F1B32785-6FBA-4FCF-9D55-7B8E7F157091");IntPtr path=IntPtr.Zero;
  try{int result=SHGetKnownFolderPath(ref folder,0x00010000,IntPtr.Zero,out path);if(result<0)Marshal.ThrowExceptionForHR(result);string value=Marshal.PtrToStringUni(path);if(string.IsNullOrEmpty(value))throw new InvalidOperationException("Local application data is unavailable.");return value;}
  finally{if(path!=IntPtr.Zero)Marshal.FreeCoTaskMem(path);}
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int GetCurrentPackageFamilyName(ref uint length,StringBuilder family);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int SHGetKnownFolderPath(ref Guid folder,uint flags,IntPtr token,out IntPtr path);

 // Pure checks: no file writes, windows, process launches, audio, or cursor changes.
 public static void SelfTest(){
  string local=@"C:\Users\StoreTest\AppData\Local",family="Example.OpenDwell_123456789abcd";
  Require(ResolveStoreDirectory(local,family)==Path.Combine(local,"Packages",family,"LocalState","OpenDwell"),"Packaged data must use its own LocalState.");
  Require(ResolveStoreDirectory(local,null)==Path.Combine(local,"OpenDwell","StorePreview"),"A loose preview must have separate data.");
  bool rejected=false;try{ResolveStoreDirectory(local,@"..\OtherPackage");}catch(InvalidOperationException){rejected=true;}Require(rejected,"Package identity cannot escape its data directory.");
  Require(NativeCursorEnabled!=IsStoreBuild,"Only the desktop build may claim the global cursor lease.");
  Require(StartupTaskId=="OpenDwellStartup","The startup task identity must match the package manifest.");
  if(!IsStoreBuild){Require(SettingsPath==Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenDwell.settings"),"Desktop preferences path changed.");Require(PositionPath==Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenDwell.position"),"Desktop position path changed.");Require(ErrorLogPath==Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenDwell-error.txt"),"Desktop error path changed.");Require(DiagnosticsEnabledPath==Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenDwell-diagnostics.enabled"),"Desktop diagnostic switch changed.");Require(DiagnosticsLogPath==Path.Combine(Path.GetTempPath(),"OpenDwell-diagnostics.txt"),"Desktop diagnostic log path changed.");}
 }
 static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("Runtime environment self-test: "+message);}
}
