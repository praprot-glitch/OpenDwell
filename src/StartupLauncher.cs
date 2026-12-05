using System;using System.Diagnostics;using System.IO;using System.Threading;using System.Security.Principal;using System.Security.AccessControl;using System.Windows.Forms;
class StartupLauncher {
 [STAThread]static void Main(){
  string name="Local\\OpenDwell.User."+WindowsIdentity.GetCurrent().User.Value;
  try{using(var existing=Mutex.OpenExisting(name,MutexRights.Synchronize)){return;}}catch(WaitHandleCannotBeOpenedException){}catch(UnauthorizedAccessException){return;}
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenDwell.exe");
  if(!File.Exists(path)){MessageBox.Show("OpenDwell.exe must be in the same folder as this launcher.","Open Dwell");return;}
  try{
#if STORE_BUILD
   Process.Start(new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory});
#else
   Process.Start(new ProcessStartInfo(path){UseShellExecute=true,Verb="runas",WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory});
#endif
  }
  catch(System.ComponentModel.Win32Exception e){if(e.NativeErrorCode!=1223)MessageBox.Show(e.Message,"Open Dwell");}
 }
}
