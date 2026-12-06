using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Windows.Automation;
static class ClickSound {
 const int SampleRate=22050;
 // A project-generated 40 ms PCM tick; no system alert or external audio file.
 internal static byte[] CreateWave(){
  int samples=SampleRate*40/1000;
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
   writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+samples*2);
   writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);
   writer.Write((short)1);writer.Write((short)1);writer.Write(SampleRate);writer.Write(SampleRate*2);
   writer.Write((short)2);writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples*2);
   uint random=0x9E3779B9;
   for(int i=0;i<samples;i++){
    random^=random<<13;random^=random>>17;random^=random<<5;
    double t=(double)i/SampleRate,noise=(random&65535)/32767.5-1;
    double fade=Math.Min(1.0,i/12.0)*Math.Min(1.0,(samples-1-i)/20.0);
    double tone=.65*Math.Sin(2*Math.PI*1800*t)+.35*noise;
    writer.Write((short)(15000*Math.Exp(-125*t)*fade*tone));
   }
   writer.Flush();return stream.ToArray();
  }
 }
 static class Playback {
  internal static readonly System.Media.SoundPlayer Player=CreatePlayer();
  static System.Media.SoundPlayer CreatePlayer(){var player=new System.Media.SoundPlayer(new MemoryStream(CreateWave(),false));player.Load();return player;}
 }
 public static void Play(){try{Playback.Player.Play();}catch{}}
 public static void SelfTest(){
  byte[] wave=CreateWave();
  if(System.Text.Encoding.ASCII.GetString(wave,0,4)!="RIFF"||System.Text.Encoding.ASCII.GetString(wave,8,8)!="WAVEfmt "||
   BitConverter.ToInt32(wave,4)!=wave.Length-8||BitConverter.ToInt32(wave,24)!=SampleRate||
   BitConverter.ToInt16(wave,22)!=1||BitConverter.ToInt16(wave,34)!=16||BitConverter.ToInt32(wave,40)!=wave.Length-44)
   throw new InvalidOperationException("Invalid click sound WAV format.");
  int count=(wave.Length-44)/2,early=0,late=0;
  for(int i=0;i<count;i++){int amplitude=Math.Abs((int)BitConverter.ToInt16(wave,44+i*2));if(i<count/2)early=Math.Max(early,amplitude);if(i>count*3/4)late=Math.Max(late,amplitude);}
  if(count!=882||early<1000||early>15000||late>=early/4||BitConverter.ToInt16(wave,44)!=0||BitConverter.ToInt16(wave,wave.Length-2)!=0)
   throw new InvalidOperationException("Click sound must be a short, fading tick.");
 }
}
// Pure placement policy shared by presets, free dragging and saved positions.
static class ToolbarPlacement {
 public static readonly Size WideSize=new Size(474,58),TallSize=new Size(64,428);
 public struct Result{public Point Location;public bool Horizontal;public string Edge;}
 static Point Clamp(Rectangle area,Size size,Point p){return new Point(Math.Max(area.Left,Math.Min(p.X,area.Right-size.Width)),Math.Max(area.Top,Math.Min(p.Y,area.Bottom-size.Height)));}
 public static Result Grid(Rectangle area,int col,int row){
  if(col<0||col>2||row<0||row>2)throw new ArgumentOutOfRangeException();
  bool wide=col==1&&row!=1;Size size=wide?WideSize:TallSize;
  return new Result{Horizontal=wide,Edge=wide?(row==0?"Top":"Bottom"):"None",Location=PositionPicker.Destination(area,size,col,row)};
 }
 public static Result AfterMove(Rectangle area,Rectangle before){
  long top=Math.Abs((long)before.Top-area.Top),bottom=Math.Abs((long)before.Bottom-area.Bottom);
  bool center=Math.Abs(((long)before.Left+before.Width/2)-((long)area.Left+area.Width/2))<=40;
  bool nearTop=before.Top<=area.Top+20,nearBottom=before.Bottom>=area.Bottom-20;
  if(center&&(nearTop||nearBottom))return Grid(area,1,nearTop&&(!nearBottom||top<=bottom)?0:2);
  return new Result{Horizontal=false,Edge="None",Location=Clamp(area,TallSize,before.Location)};
 }
}
sealed class ToolbarDragState {
 Point offset,anchor;public bool Active{get;private set;}public long StillSince{get;private set;}
 public void Begin(Point pointer,Point location,long now){offset=new Point(pointer.X-location.X,pointer.Y-location.Y);anchor=pointer;StillSince=now;Active=true;}
 public Point Observe(Point pointer,long now,int tolerance){
  if(!Active)throw new InvalidOperationException("Toolbar drag has not started.");
  long dx=(long)pointer.X-anchor.X,dy=(long)pointer.Y-anchor.Y;
  if(dx*dx+dy*dy>(long)tolerance*tolerance){anchor=pointer;StillSince=now;}
  return new Point(pointer.X-offset.X,pointer.Y-offset.Y);
 }
 public bool ReadyToDrop(long now,int dwell){return Active&&now-StillSince>=dwell;}
 public void End(){Active=false;}
}
static class ShutdownPolicy {
 public const uint Level=0x100,Flags=1;
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetProcessShutdownParameters(uint level,uint flags);
 public static void Apply(){SetProcessShutdownParameters(Level,Flags);}
}
class DwellClicker : Form {
 [StructLayout(LayoutKind.Sequential)] struct MI {public int x,y; public uint data,flags,time;public UIntPtr extra;}
 [StructLayout(LayoutKind.Sequential)] struct INPUT {public uint type;public MI mi;}
 [DllImport("user32.dll", SetLastError=true)] static extern uint SendInput(uint n, INPUT[] input,int size);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 Timer timer=new Timer(); Stopwatch clock=Stopwatch.StartNew(); Point anchor,clickPoint; long since; bool enabled=false,latched=false; string mode="Left"; Control hovered,clickedControl;bool awaitingMovement=true;Point launchPointer=Cursor.Position;int movementToArm=16;
 string lockedMode; const bool GameModeAlways=true;
 CheckBox repeat=new CheckBox(),snap=new CheckBox(),visual=new CheckBox(); bool soundEnabled=true,settingsReady=false; NumericUpDown delay=new NumericUpDown(),radius=new NumericUpDown(),hold=new NumericUpDown(); Label status=new Label(); ProgressBar progress=new ProgressBar(); Button pause; Indicator ring=new Indicator();SystemCursorRing nativePointerRing=new SystemCursorRing(); string config=OpenDwellRuntime.SettingsPath;
 [STAThread] static void Main(string[] args){try{if(SystemCursorRing.TryRunWatchdog(args))return;Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);RunSingleInstance(args);}catch(Exception ex){try{OpenDwellRuntime.WriteAllText(OpenDwellRuntime.ErrorLogPath,ex.ToString());}catch{}Environment.ExitCode=10;}} static void RunSingleInstance(string[] args){if(args.Length>0){if(!OpenDwellCommandLine.IsUtility(args)){Environment.ExitCode=11;return;}Run(args);return;}bool created;string name="Local\\OpenDwell.User."+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;System.Threading.Mutex singleton;try{singleton=new System.Threading.Mutex(true,name,out created);}catch(UnauthorizedAccessException){if(OpenDwellRuntime.IsStoreBuild)return;throw;}using(singleton){if(!created)return;try{Run(args);}finally{singleton.ReleaseMutex();}}} static void Run(string[] args){SetProcessDPIAware();Application.EnableVisualStyles(); if(args.Length>0 && args[0]=="--self-test"){GamePointerSynchronizer.SelfTest();RelativeGameMotion.SelfTest();SystemCursorRing.SelfTest();if(Marshal.SizeOf(typeof(INPUT))!=(IntPtr.Size==8?40:28))Environment.Exit(1);using(var check=new DwellClicker()){check.timer.Stop();check.SelfTestForegroundRearm();var testArea=new Rectangle(-1920,40,1920,1040);for(int row=0;row<3;row++)for(int col=0;col<3;col++){var dest=PositionPicker.Destination(testArea,check.Size,col,row);if(!testArea.Contains(new Rectangle(dest,check.Size)))Environment.Exit(5);if(col==0 && dest.X!=testArea.Left)Environment.Exit(6);if(row==2 && dest.Y+check.Height!=testArea.Bottom)Environment.Exit(7);}var nativeHandle=check.Handle;if(!check.rawRegistered)Environment.Exit(9);if(check.toolbar.Controls.Count!=8)Environment.Exit(8);if(check.enabled || check.pause.Text!="Start")Environment.Exit(2);check.Toggle();if(!check.enabled || check.pause.Text!="Stop")Environment.Exit(3);check.Toggle();if(check.enabled || check.pause.Text!="Start" || check.drag || check.pulse.Busy)Environment.Exit(4);}return;} if(args.Length>1 && (args[0]=="--preview" || args[0]=="--preview-light" || args[0]=="--preview-settings-light" || args[0]=="--preview-settings" || args[0]=="--preview-games" || args[0]=="--preview-active" || args[0]=="--preview-horizontal" || args[0]=="--preview-circle" || args[0]=="--preview-locked")){OpenDwellRuntime.ConfigurePreviewData(args[1]);using(var f=new DwellClicker()){f.timer.Stop();if(args[0]=="--preview-light"||args[0]=="--preview-settings-light"){f.lightTheme=true;f.ApplyTheme();}if(f.topmostKeeper!=null)f.topmostKeeper.Dispose();if(args[0]=="--preview-active")f.Toggle();if(args[0]=="--preview-locked"){f.ApplyOrientation(true);f.SelectMode("Right");f.SelectMode("Right");f.Toggle();}if(args[0]=="--preview-horizontal"){f.ApplyOrientation(true);f.Toggle();}f.Show();f.PerformLayout();if(args[0]=="--preview-circle"){if(args.Length>2&&args[2]=="--game-pointer")f.ring.SetFrame(new Rectangle(CenteredCirclePosition(new Size(42,42),new Point(200,200)),new Size(42,42)),new Point(200,200),true);f.ring.Value=50;f.ring.Show();}if(args[0]=="--preview-settings"||args[0]=="--preview-settings-light"){f.settings.Show(f);}if(args[0]=="--preview-games"){f.gameSettings.Show(f);}Application.DoEvents();Form view=args[0]=="--preview-circle"?f.ring:args[0]=="--preview-games"?f.gameSettings:((args[0]=="--preview-settings"||args[0]=="--preview-settings-light")?f.settings:f);using(var bmp=new Bitmap(view.Width,view.Height)){view.DrawToBitmap(bmp,new Rectangle(0,0,view.Width,view.Height));if(args[0]=="--preview-circle")bmp.MakeTransparent(f.ring.TransparencyKey);bmp.Save(args[1]);}}return;} using(var live=new DwellClicker()){try{Application.Run(live);}finally{try{live.Release();}finally{live.nativePointerRing.Dispose();}}}}
 ToolbarTopmostKeeper topmostKeeper; FlowLayoutPanel toolbar; Label grip; bool horizontal,movingToolbar,placingToolbar; Point? unclippedLocation; string dockEdge="None"; Form settings; PositionPicker positions=new PositionPicker(); Timer positionSaveTimer=new Timer(); bool positionReady; string positionFile=OpenDwellRuntime.PositionPath;
 public DwellClicker(){ShutdownPolicy.Apply();Text="Open Dwell • paused";ShowInTaskbar=false;Opacity=0.99;ClientSize=new Size(64,428);ShowIcon=true;FormBorderStyle=FormBorderStyle.None;ClientSize=new Size(64,428);MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(18,18,18);Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.None;MinimumSize=new Size(64,428);MaximumSize=MinimumSize;ClientSize=MinimumSize;
 var panel=new FlowLayoutPanel(){Location=new Point(0,18),Size=new Size(64,410),FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(4)};toolbar=panel;Controls.Add(panel);grip=new Label(){Text="•••",ForeColor=Color.White,TextAlign=ContentAlignment.MiddleCenter,Bounds=new Rectangle(0,0,64,18)};grip.MouseDown+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left){toolbarDrag.End();Release();movingToolbar=true;UpdatePointerCircle(Cursor.Position,enabled,0);try{ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}finally{movingToolbar=false;FinishToolbarMove();}}};Controls.Add(grip);
 pause=Btn("Start",delegate{Toggle();});panel.Controls.Add(pause);
 foreach(string m in new[]{"Left","Right","Double","Drag"}){string choice=m;panel.Controls.Add(Btn(m,delegate{SelectMode(choice);}));}
 var oskButton=Btn("OSK",delegate{Release();nativePointerRing.Restore();try{ToggleOsk();}catch(Exception ex){MessageBox.Show(this,"Could not show or hide Windows On-Screen Keyboard.\n"+ex.Message,"On-Screen Keyboard",MessageBoxButtons.OK,MessageBoxIcon.Information);}Reset();});oskButton.AccessibleDescription="Show or hide Windows On-Screen Keyboard";panel.Controls.Add(oskButton);
 panel.Controls.Add(Btn("Settings",delegate{Release();if(settings.Visible)settings.Hide();else ShowPopup(settings);Reset();}));
 panel.Controls.Add(Btn("Close",delegate{RequestExit();}));
 try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}ApplyOrientation(false);BuildSettings();BuildGameSettings();HookInputs(this);HookInputs(settings);HookInputs(gameSettings);
 try{LoadPreferences(File.ReadAllLines(config));}catch{}
 try{lightTheme=string.Equals(File.ReadAllText(OpenDwellRuntime.ThemePath).Trim(),"Light",StringComparison.OrdinalIgnoreCase);}catch{}
 settingsReady=true;UpdateSoundButton();UpdateCircleColors();RefreshModeButtons();ApplyTheme();
 RestorePosition();
 positionSaveTimer.Interval=350;positionSaveTimer.Tick+=delegate{positionSaveTimer.Stop();SavePosition();};
 Shown+=delegate{positionReady=true;};LocationChanged+=delegate{if(positionReady && !placingToolbar && !movingToolbar && WindowState==FormWindowState.Normal){positionSaveTimer.Stop();positionSaveTimer.Start();}};
 anchor=Cursor.Position;since=clock.ElapsedMilliseconds;timer.Interval=20;timer.Tick+=Tick;timer.Start();
 grip.AccessibleName="Move toolbar";grip.AccessibleDescription="Select Drag, then dwell here to move the toolbar. Move to a new position and hold still to drop.";
 topmostKeeper=new ToolbarTopmostKeeper(this,delegate{return settings.Visible || gameSettings.Visible || positions.Visible || ExitPromptVisible;},ring);
 FormClosing+=delegate(object sender,FormClosingEventArgs e){if(ExitNeedsConfirmation(e.CloseReason,exitConfirmed)){e.Cancel=true;if(IsHandleCreated)BeginInvoke((Action)RequestExit);return;}positionSaveTimer.Stop();if(positionReady)SavePosition();timer.Stop();toolbarDrag.End();Release();nativePointerRing.Dispose();positions.Close();if(exitConfirmation!=null)exitConfirmation.Dispose();ring.Close();SaveSettings();};
 }
 Button soundButton,darkThemeButton,lightThemeButton;bool lightTheme;
 Form exitConfirmation;bool exitConfirmed;ToolbarDragState toolbarDrag=new ToolbarDragState();
 bool ExitPromptVisible{get{return exitConfirmation!=null&&!exitConfirmation.IsDisposed&&exitConfirmation.Visible;}}
 static bool ExitNeedsConfirmation(CloseReason reason,bool confirmed){return reason==CloseReason.UserClosing&&!confirmed;}
 void RequestExit(){
  if(IsDisposed||Disposing||exitConfirmed)return;
  Release();toolbarDrag.End();if(ExitPromptVisible)return;
  settings.Hide();gameSettings.Hide();positions.Close();
  if(exitConfirmation==null){
   exitConfirmation=new Form(){Text="Exit Open Dwell?",ClientSize=new Size(410,168),FormBorderStyle=FormBorderStyle.FixedToolWindow,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=true,Font=Font,StartPosition=FormStartPosition.Manual};
   var message=new Label(){Text="Do you really want to exit Open Dwell?\nAutomatic clicking will stop.",Bounds=new Rectangle(18,18,374,60)};
   var cancel=new Button(){Text="Cancel / Stay",Bounds=new Rectangle(18,99,176,46)};
   var confirm=new Button(){Text="Yes, exit",Bounds=new Rectangle(214,99,176,46)};
   cancel.Click+=delegate{exitConfirmation.Hide();FinishPlacement(false);};
   confirm.Click+=delegate{exitConfirmed=true;exitConfirmation.Hide();Close();};
   exitConfirmation.Controls.AddRange(new Control[]{message,cancel,confirm});HookInputs(exitConfirmation);
   exitConfirmation.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;exitConfirmation.Hide();FinishPlacement(false);}};
  }
  ApplyThemeTo(exitConfirmation);ShowPopup(exitConfirmation);FinishPlacement(false);
 }
 void BeginToolbarDrag(Point pointer,long now){Release();toolbarDrag.Begin(pointer,Location,now);clickedControl=null;latched=false;ClearDwellDisplay();}
 bool TickToolbarDrag(long now){
  if(!toolbarDrag.Active)return false;
  Point pointer=Cursor.Position;Point requested=toolbarDrag.Observe(pointer,now,(int)radius.Value);
  var area=Screen.FromPoint(pointer).WorkingArea;placingToolbar=true;try{Location=ClampPosition(area,Size,requested);}finally{placingToolbar=false;}
  int percent=DwellPercent(now,toolbarDrag.StillSince,(int)delay.Value);UpdatePointerCircle(pointer,true,percent);
  if(toolbarDrag.ReadyToDrop(now,(int)delay.Value)){toolbarDrag.End();FinishToolbarMove();}
  return true;
 }
 void SetTheme(bool light){lightTheme=light;ApplyTheme();try{OpenDwellRuntime.WriteAllText(OpenDwellRuntime.ThemePath,light?"Light":"Dark");}catch{status.Text="Could not save appearance preference.";}}
 void ApplyTheme(){
  foreach(Control surface in new Control[]{this,settings,gameSettings})if(surface!=null)ApplyThemeTo(surface);
  positions.LightTheme=lightTheme;
  foreach(var button in new[]{darkThemeButton,lightThemeButton})if(button!=null){bool chosen=button==lightThemeButton?lightTheme:!lightTheme;button.FlatAppearance.BorderSize=chosen?2:1;button.FlatAppearance.BorderColor=chosen?Color.FromArgb(25,160,70):Color.FromArgb(120,120,120);button.AccessibleDescription=chosen?"Selected appearance":"Select appearance";}
  if(darkThemeButton!=null)darkThemeButton.Text=lightTheme?"Dark":"✓ Dark";
  if(lightThemeButton!=null)lightThemeButton.Text=lightTheme?"✓ White":"White";
 }
 void ApplyThemeTo(Control control){
  if(circleColorButtons.Contains(control as Button))return;
  control.ForeColor=lightTheme?Color.FromArgb(24,24,24):Color.White;
  control.BackColor=control is Button||control is NumericUpDown?(lightTheme?Color.FromArgb(232,232,232):Color.FromArgb(43,43,43)):(lightTheme?Color.FromArgb(248,248,248):Color.FromArgb(18,18,18));
  if(control==targetPreview)control.BackColor=Color.FromArgb(32,32,32);
  var icon=control as IconButton;if(icon!=null)icon.LightTheme=lightTheme;
  foreach(Control child in control.Controls)ApplyThemeTo(child);
  control.Invalidate();
 }
 #if !STORE_BUILD
 static string StartupCommand(){return "\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpenDwell-Startup.exe")+"\"";}
 const string RunKey="Software\\Microsoft\\Windows\\CurrentVersion\\Run";
#endif
 void LoadPreferences(string[] s){
 delay.Value=decimal.Parse(s[0]);radius.Value=decimal.Parse(s[1]);hold.Value=decimal.Parse(s[2]);repeat.Checked=bool.Parse(s[4]);snap.Checked=bool.Parse(s[5]);
 if(s.Length>6)soundEnabled=bool.Parse(s[6]);if(s.Length>7)visual.Checked=bool.Parse(s[7]);
 bool motionV2=s.Length>13 && s[13]=="motion-v2";
 rawMotion.Checked=motionV2 && s.Length>9 && bool.Parse(s[9]);hideGameCircle.Checked=motionV2 && s.Length>10 && bool.Parse(s[10]);
 if(s.Length>11)legacy.Checked=bool.Parse(s[11]);if(s.Length>12)doubleGap.Value=decimal.Parse(s[12]);int color;if(s.Length>14&&int.TryParse(s[14],out color)&&color>=0&&color<CircleColors.Length)circleColorIndex=color;UpdateCircleColors();
 if(s.Length>15)syncGame.Checked=bool.Parse(s[15]);
 }
 void SaveSettings(){if(!settingsReady)return;try{OpenDwellRuntime.WriteAllLines(config,new[]{delay.Value.ToString(),radius.Value.ToString(),hold.Value.ToString(),"False",repeat.Checked.ToString(),snap.Checked.ToString(),soundEnabled.ToString(),visual.Checked.ToString(),"True",rawMotion.Checked.ToString(),hideGameCircle.Checked.ToString(),legacy.Checked.ToString(),doubleGap.Value.ToString(),"motion-v2",circleColorIndex.ToString(),syncGame.Checked.ToString()});}catch{}}
 void ChoosePosition(){if(positions.Visible)return;Release();settings.Hide();ring.Hide();var area=Screen.FromControl(this).WorkingArea;positions.Open(area,delegate(int col,int gridRow){DockToolbar(area,col,gridRow);},delegate{FinishPlacement(false);});launchPointer=Cursor.Position;movementToArm=16;awaitingMovement=true;hovered=null;clickedControl=null;Reset();}
 static readonly Color[] CircleColors={Color.White,Color.FromArgb(74,232,125),Color.FromArgb(72,185,255),Color.FromArgb(255,215,64),Color.FromArgb(255,115,190)};
 static readonly string[] CircleColorNames={"White","Green","Blue","Yellow","Pink"};
 readonly System.Collections.Generic.List<Button> circleColorButtons=new System.Collections.Generic.List<Button>();int circleColorIndex;Panel targetPreview;
 void SetCircleColor(int choice){if(choice<0||choice>=CircleColors.Length)return;circleColorIndex=choice;UpdateCircleColors();SaveSettings();}
 void UpdateCircleColors(){ring.CircleColor=CircleColors[circleColorIndex];if(targetPreview!=null)targetPreview.Invalidate();for(int i=0;i<circleColorButtons.Count;i++){var button=circleColorButtons[i];bool selected=i==circleColorIndex;button.Text=selected?"✓":"";button.FlatAppearance.BorderSize=selected?3:1;button.FlatAppearance.BorderColor=selected?Color.Black:Color.FromArgb(95,95,95);button.AccessibleDescription=selected?"Selected circle color":"Select this circle color";}}

 void UpdateSoundButton(){soundButton.Text=soundEnabled?"Click sound is on":"Click sound is off";}
 GroupBox Section(string title,int top,int height){var group=new GroupBox(){Text=title,ForeColor=Color.White,BackColor=BackColor};group.SetBounds(14,top,472,height);settings.Controls.Add(group);return group;}
 Label Caption(Control parent,string text,int x,int y,int w,int h){var l=new Label(){Text=text,ForeColor=Color.White,AutoSize=false};l.SetBounds(x,y,w,h);parent.Controls.Add(l);return l;}
 Button SettingButton(Control parent,string text,int x,int y,int w,int h,Action action){var b=new Button(){Text=text,BackColor=Color.FromArgb(43,43,43),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};b.SetBounds(x,y,w,h);b.Click+=delegate{action();};parent.Controls.Add(b);return b;}
 static string SecondsText(decimal milliseconds){return (milliseconds/1000m).ToString("0.0#",System.Globalization.CultureInfo.InvariantCulture)+" s";}
 void BuildSettings(){
 settings=new Form(){Text="Open Dwell — Settings • Free",ClientSize=new Size(500,710),FormBorderStyle=FormBorderStyle.FixedToolWindow,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,BackColor=BackColor,Font=Font};
 radius.Minimum=2;radius.Maximum=100;radius.Value=15;delay.Minimum=250;delay.Maximum=5000;delay.Value=800;hold.Minimum=10;hold.Maximum=500;hold.Value=60;
 var target=Section("Target size",12,112);var preview=new Panel(){Location=new Point(12,25),Size=new Size(84,74)};target.Controls.Add(preview);targetPreview=preview;
 preview.Paint+=delegate(object sender,PaintEventArgs e){e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;int d=Math.Max(10,Math.Min(66,(int)radius.Value*2));using(var pen=new Pen(CircleColors[circleColorIndex],4))e.Graphics.DrawEllipse(pen,(84-d)/2,(74-d)/2,d,d);};
 var sizeSlider=new TrackBar(){Minimum=2,Maximum=100,Value=15,TickFrequency=10,BackColor=BackColor};sizeSlider.SetBounds(155,30,244,45);target.Controls.Add(sizeSlider);var sizeText=Caption(target,"",150,78,300,24);
 SettingButton(target,"−",103,30,46,42,delegate{radius.Value=Math.Max(radius.Minimum,radius.Value-1);});SettingButton(target,"+",408,30,46,42,delegate{radius.Value=Math.Min(radius.Maximum,radius.Value+1);});
 Action updateSize=delegate{sizeSlider.Value=(int)radius.Value;sizeText.Text=radius.Value+" px movement tolerance";preview.Invalidate();Reset();SaveSettings();};radius.ValueChanged+=delegate{updateSize();};sizeSlider.ValueChanged+=delegate{radius.Value=sizeSlider.Value;};updateSize();
 var dwell=Section("Dwell time (seconds)",132,105);var dwellSlider=new TrackBar(){Minimum=250,Maximum=5000,Value=800,TickFrequency=500,SmallChange=100,LargeChange=500,BackColor=BackColor};dwellSlider.SetBounds(155,27,244,45);dwell.Controls.Add(dwellSlider);var dwellText=Caption(dwell,"",155,73,260,25);
 SettingButton(dwell,"−",103,27,46,42,delegate{delay.Value=Math.Max(delay.Minimum,delay.Value-100);});SettingButton(dwell,"+",408,27,46,42,delegate{delay.Value=Math.Min(delay.Maximum,delay.Value+100);});
 Action updateDwell=delegate{dwellSlider.Value=(int)delay.Value;dwellText.Text=SecondsText(delay.Value);Reset();SaveSettings();};delay.ValueChanged+=delegate{updateDwell();};dwellSlider.ValueChanged+=delegate{delay.Value=dwellSlider.Value;};updateDwell();
 var sound=Section("Circle color / sound",245,66);for(int colorIndex=0;colorIndex<CircleColors.Length;colorIndex++){int choice=colorIndex;var colorButton=SettingButton(sound,CircleColorNames[choice],16+choice*54,23,48,32,delegate{SetCircleColor(choice);});colorButton.Font=new Font("Segoe UI",8);colorButton.BackColor=CircleColors[choice];colorButton.ForeColor=Color.Black;colorButton.AccessibleName=CircleColorNames[choice]+" pointer circle";circleColorButtons.Add(colorButton);}soundButton=SettingButton(sound,"Sound is off",304,23,150,32,delegate{soundEnabled=!soundEnabled;UpdateSoundButton();SaveSettings();if(soundEnabled)ClickSound.Play();});
 var position=Section("Position / appearance",319,66);SettingButton(position,"Position",16,23,130,32,delegate{ChoosePosition();});
 darkThemeButton=SettingButton(position,"Dark",162,23,130,32,delegate{SetTheme(false);});darkThemeButton.AccessibleName="Dark theme";
 lightThemeButton=SettingButton(position,"White",308,23,146,32,delegate{SetTheme(true);});lightThemeButton.AccessibleName="White theme";
 var startup=Section("Start automatically",393,79);
#if STORE_BUILD
 SettingButton(startup,"Windows startup settings…",16,21,278,30,delegate{try{OpenDwellRuntime.OpenStartupSettings();}catch(Exception ex){MessageBox.Show(settings,"Could not open Windows startup settings.\n"+ex.Message,"Startup",MessageBoxButtons.OK,MessageBoxIcon.Information);}});
 Caption(startup,"Windows controls startup; the app starts OFF.",16,55,440,22);
#else
 var auto=new CheckBox(){Text="Start after Windows sign-in",ForeColor=Color.White,AutoSize=true,Location=new Point(16,23)};startup.Controls.Add(auto);
 try{using(var key=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)){auto.Checked=key!=null && key.GetValue("OpenDwell")!=null;}}catch{}
 Caption(startup,"Desktop session only; UAC/sign-in screens unsupported.",16,50,440,22);
 bool changingStartup=false;auto.CheckedChanged+=delegate{if(changingStartup)return;try{using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)){if(auto.Checked)key.SetValue("OpenDwell",StartupCommand());else key.DeleteValue("OpenDwell",false);}}catch(Exception ex){changingStartup=true;auto.Checked=!auto.Checked;changingStartup=false;MessageBox.Show(settings,"Could not change startup setting.\n"+ex.Message,"Startup",MessageBoxButtons.OK,MessageBoxIcon.Information);}};
#endif
 var clicks=Section("Click options — all included",480,111);repeat.Text="Repeat while still";repeat.Checked=false;visual.Text="Visual dwell circle";visual.Checked=true;
 int optionIndex=0;foreach(var option in new[]{repeat,visual}){option.ForeColor=Color.White;option.SetBounds(16+optionIndex*224,24,218,25);clicks.Controls.Add(option);option.CheckedChanged+=delegate{SaveSettings();};optionIndex++;}
 var lockHint=Caption(clicks,"Right / Double / Drag: select twice to lock. Left unlocks.",16,53,440,24);lockHint.Font=new Font("Segoe UI",9);
 Caption(clicks,"Press length",16,84,100,23);var pressText=Caption(clicks,SecondsText(hold.Value),237,84,80,23);SettingButton(clicks,"−",140,80,42,26,delegate{hold.Value=Math.Max(hold.Minimum,hold.Value-10);});SettingButton(clicks,"+",184,80,42,26,delegate{hold.Value=Math.Min(hold.Maximum,hold.Value+10);});hold.ValueChanged+=delegate{pressText.Text=SecondsText(hold.Value);SaveSettings();};
 status.SetBounds(16,600,468,29);status.ForeColor=Color.White;settings.Controls.Add(status);SettingButton(settings,"Game settings",16,634,150,34,delegate{Release();settings.Hide();ShowPopup(gameSettings);Reset();});Caption(settings,"All features free",185,639,180,25);SettingButton(settings,"OK",379,634,105,34,delegate{SaveSettings();settings.Hide();Reset();});
 Caption(settings,"Created by Aleksander Praprotnik",16,677,468,24);
 settings.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;SaveSettings();settings.Hide();Reset();}};
 }

 [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern bool ReleaseCapture(); [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
 [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint flags);
 [StructLayout(LayoutKind.Sequential)] struct CursorClip {public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")] static extern bool GetClipCursor(out CursorClip rect);
 [DllImport("user32.dll")] static extern bool GetPhysicalCursorPos(out Point point);
 [DllImport("user32.dll")] static extern IntPtr WindowFromPhysicalPoint(Point point);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
 [DllImport("user32.dll")] static extern bool IsProcessDPIAware();
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window,int attribute,out CursorClip rect,int size);
 [StructLayout(LayoutKind.Sequential)] struct RID {public ushort page,usage;public uint flags;public IntPtr target;}
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(RID[] devices,uint count,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint command,[Out] byte[] bytes,ref uint size,uint header);
 CheckBox rawMotion=new CheckBox(),hideGameCircle=new CheckBox(),legacy=new CheckBox(),syncGame=new CheckBox();GamePointerSynchronizer gamePointerSync=new GamePointerSynchronizer();RelativeGameMotion relativeGameMotion=new RelativeGameMotion();IntPtr supportedGameRoot;uint supportedGameProcess;bool supportedGame,gameSyncBlocked;
 NumericUpDown doubleGap=new NumericUpDown();Form gameSettings;MousePulse pulse=new MousePulse();bool rawMoved,rawRegistered;byte[] rawBuffer=new byte[256];Point? absoluteRaw;IntPtr lastForeground,clickWindow;string inputError="";
 bool drag {get{return pulse.Dragging;}}
 protected override bool ShowWithoutActivation {get{return true;}}
 // Use native TOPMOST: Form.TopMost activates during handle creation on .NET Framework.
 // NOACTIVATE also excludes the toolbar from automatic foreground fallback.
 protected override CreateParams CreateParams {get{var c=base.CreateParams;c.ExStyle=(c.ExStyle&~0x00040000)|0x08000000|0x8|0x80;return c;}}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);rawRegistered=RegisterRawInputDevices(new[]{new RID(){page=1,usage=2,flags=0x100,target=Handle}},1,(uint)Marshal.SizeOf(typeof(RID)));}
 protected override void WndProc(ref Message m){
 // Keep the dwell engine alive through the query phase. Windows still decides
 // the final shutdown order and may terminate applications after WM_ENDSESSION.
 if(m.Msg==0x11){m.Result=new IntPtr(1);return;}
 if(m.Msg==0x16 && m.WParam==IntPtr.Zero){m.Result=IntPtr.Zero;return;}
 if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
 if(m.Msg==0xFF){uint size=(uint)rawBuffer.Length;uint header=IntPtr.Size==8?24u:16u;uint got=GetRawInputData(m.LParam,0x10000003,rawBuffer,ref size,header);ObserveRaw(got,header);}

 base.WndProc(ref m);if(m.Msg==0x7E && topmostKeeper!=null)topmostKeeper.DisplayChanged();
 }
 void ObserveRaw(uint got,uint header){if(got!=uint.MaxValue && got>=header+24 && BitConverter.ToUInt32(rawBuffer,0)==0){int start=(int)header;if(BitConverter.ToUInt32(rawBuffer,start+20)==0x4F444D53u)return;int x=BitConverter.ToInt32(rawBuffer,start+12),y=BitConverter.ToInt32(rawBuffer,start+16);if((BitConverter.ToUInt16(rawBuffer,start)&1)!=0){relativeGameMotion.Reset();var point=new Point(x,y);if(absoluteRaw.HasValue && absoluteRaw.Value!=point)rawMoved=true;absoluteRaw=point;}else{relativeGameMotion.Add(x,y);if(x!=0||y!=0)rawMoved=true;}}}
 Func<uint,bool> SelectSender(){bool old=legacy.Checked;return delegate(uint flags){return SendVia(flags,old);};}
 static string InputTargetProcess(IntPtr root){uint pid;GetWindowThreadProcessId(root,out pid);try{using(var process=Process.GetProcessById((int)pid))return process.ProcessName;}catch{return "unknown";}}
 bool TryDesktopClick(IntPtr root,long now){
  string process=InputTargetProcess(root);CursorClip target;
  bool fullscreen=!GetWindowRect(root,out target)||DesktopClickCompatibility.CoversMonitor(Rectangle.FromLTRB(target.Left,target.Top,target.Right,target.Bottom),Screen.FromHandle(root).Bounds);
  bool batch=!legacy.Checked&&DesktopClickCompatibility.ShouldBatch(process,mode,fullscreen);
  if(diagnostics&&clock.ElapsedMilliseconds<=DiagnosticDuration)try{OpenDwellRuntime.AppendAllText(OpenDwellRuntime.DiagnosticsLogPath,DateTime.UtcNow.ToString("o")+" clickTargetProcess="+process+" delivery="+(batch?"paired":"timed")+"\r\n");}catch{}
  if(!batch)return false;
  if(pulse.BeginPair(mode=="Right",mode=="Double",now,SendClickPair,delegate(uint flags){return SendVia(flags,false);}))CompleteClickSequence(Cursor.Position,clock.ElapsedMilliseconds);
  return true;
 }
 uint SendClickPair(uint[] flags){
  var inputs=new INPUT[flags.Length];for(int index=0;index<flags.Length;index++)inputs[index]=new INPUT(){type=0,mi=new MI(){flags=flags[index]}};
  uint accepted=SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(INPUT)));
  if(diagnostics&&clock.ElapsedMilliseconds<=DiagnosticDuration)try{OpenDwellRuntime.AppendAllText(OpenDwellRuntime.DiagnosticsLogPath,DateTime.UtcNow.ToString("o")+" clickBatch requested="+inputs.Length+" accepted="+accepted+"\r\n");}catch{}
  if(accepted!=(uint)inputs.Length){enabled=false;pause.Text="Start";inputError="Click incomplete. Move away, then turn ON to retry.";}
  return accepted;
 }
 bool IsSystemMouseGame(IntPtr root){uint pid;GetWindowThreadProcessId(root,out pid);if(root==supportedGameRoot&&pid==supportedGameProcess)return supportedGame;supportedGameRoot=root;supportedGameProcess=pid;supportedGame=false;try{using(var process=Process.GetProcessById((int)pid))supportedGame=string.Equals(process.ProcessName,"eurotrucks2",StringComparison.OrdinalIgnoreCase);}catch{}return supportedGame;}
 IntPtr rightHoldRoot;uint rightHoldProcess;bool rightHoldGame;long rightHoldStillSince;Point rightHoldAnchor;
 bool IsRightHoldGame(IntPtr root){if(root==IntPtr.Zero)return false;uint pid;GetWindowThreadProcessId(root,out pid);if(root==rightHoldRoot&&pid==rightHoldProcess)return rightHoldGame;rightHoldRoot=root;rightHoldProcess=pid;rightHoldGame=false;try{using(var process=Process.GetProcessById((int)pid))rightHoldGame=string.Equals(process.ProcessName,"SyberiaHD",StringComparison.OrdinalIgnoreCase);}catch{}return rightHoldGame;}
 static bool ForeignButtonHeld(bool leftDown,bool rightDown,bool ownLeft,bool ownRight){return (leftDown&&!ownLeft)||(rightDown&&!ownRight);}
 void SynchronizeGamePointer(Point pointer,IntPtr pointerRoot,bool own,bool osk,long now){bool held=ForeignButtonHeld(GetAsyncKeyState(1)<0,GetAsyncKeyState(2)<0,pulse.HoldingLeft,pulse.HoldingRight);bool allowed=GamePointerSynchronizer.ShouldSync(enabled&&syncGame.Checked,IsSystemMouseGame(pointerRoot),GetAncestor(GetForegroundWindow(),2),pointerRoot,own,osk,held,pulse.Running);gamePointerSync.TrySync(allowed,pointer,SystemInformation.VirtualScreen,pointerRoot,now,delegate(int x,int y){var input=new INPUT(){type=0,mi=new MI(){x=x,y=y,flags=GamePointerSynchronizer.MoveInputFlags,extra=new UIntPtr(0x4F444D53u)}};bool sent=SendInput(1,new[]{input},Marshal.SizeOf(typeof(INPUT)))==1;gameSyncBlocked=!sent;TraceMouseInput(GamePointerSynchronizer.MoveInputFlags,sent,false);return sent;});}
 bool SendVia(uint flags,bool old){if(old){mouse_event(flags,0,0,0,UIntPtr.Zero);TraceMouseInput(flags,true,true);return true;}var i=new INPUT(){type=0,mi=new MI(){flags=flags}};bool accepted=SendInput(1,new[]{i},Marshal.SizeOf(typeof(INPUT)))==1;TraceMouseInput(flags,accepted,false);if(accepted)return true;enabled=false;pause.Text="Start";inputError="Input blocked. Check game permissions or input method.";return false;}
 void BuildGameSettings(){
 gameSettings=new Form(){Text="Open Dwell — Game settings • Free",ClientSize=new Size(500,540),FormBorderStyle=FormBorderStyle.FixedToolWindow,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,BackColor=BackColor,Font=Font};
 rawMotion.Text="Locked-cursor movement check (advanced)";rawMotion.Checked=false;hideGameCircle.Text="Hide dwell circle outside the toolbar";hideGameCircle.Checked=false;legacy.Text="Legacy mouse input (optional alternative)";
 syncGame.Text="Synchronize ETS2 pointer (system mouse)";syncGame.Checked=true;
 Caption(gameSettings,"Game Mode: always ON",18,16,465,28);int y=50;foreach(var option in new[]{rawMotion,hideGameCircle,legacy,syncGame}){option.ForeColor=Color.White;option.SetBounds(18,y,465,28);gameSettings.Controls.Add(option);option.CheckedChanged+=delegate{Release();Reset();inputError="";gameSyncBlocked=false;SaveSettings();};y+=34;}
 Caption(gameSettings,"Game Mode is always ON. Timed game presses last at least 0.12 s; desktop clicks use a press/release pair.",18,199,465,40);
 doubleGap.Minimum=40;doubleGap.Maximum=500;doubleGap.Value=100;Caption(gameSettings,"Double-click gap",18,244,160,25);var gapLabel=Caption(gameSettings,SecondsText(doubleGap.Value),310,244,160,25);SettingButton(gameSettings,"−",186,237,48,35,delegate{doubleGap.Value=Math.Max(doubleGap.Minimum,doubleGap.Value-10);});SettingButton(gameSettings,"+",242,237,48,35,delegate{doubleGap.Value=Math.Min(doubleGap.Maximum,doubleGap.Value+10);});doubleGap.ValueChanged+=delegate{gapLabel.Text=SecondsText(doubleGap.Value);SaveSettings();};
 SettingButton(gameSettings,"Apply game defaults",18,288,220,35,delegate{Release();rawMotion.Checked=false;hideGameCircle.Checked=true;legacy.Checked=false;syncGame.Checked=true;snap.Checked=false;hold.Value=120;doubleGap.Value=100;Reset();SaveSettings();});
 Caption(gameSettings,"Administrator access required at startup",252,288,230,42);
 Caption(gameSettings,"Use borderless fullscreen. ETS2 sync needs system-mouse mode; turn it off if movement behaves differently. Try Legacy if standard clicks fail.\nSyberia Remastered: lock Right, then dwell in the game to hold while moving. Pause for a dwell, or choose Left / Release / OFF, to release.",18,340,465,141);
 SettingButton(gameSettings,"Done",368,493,114,34,delegate{SaveSettings();gameSettings.Hide();Reset();});
 gameSettings.FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;gameSettings.Hide();SaveSettings();Reset();}};
 }

 void HookInputs(Control root){foreach(Control c in root.Controls){if(c is ButtonBase){c.MouseDown+=delegate(object sender,MouseEventArgs e){clickedControl=(Control)sender;};c.Click+=delegate(object sender,EventArgs e){clickedControl=(Control)sender;};}HookInputs(c);}}
 void ApplyOrientation(bool wide){
  horizontal=wide;var target=wide?new Size(474,58):new Size(64,428);
  SuspendLayout();toolbar.SuspendLayout();try{
   MinimumSize=Size.Empty;MaximumSize=Size.Empty;
   toolbar.FlowDirection=wide?FlowDirection.LeftToRight:FlowDirection.TopDown;
   toolbar.Bounds=wide?new Rectangle(18,0,456,58):new Rectangle(0,18,64,410);
   grip.Bounds=wide?new Rectangle(0,0,18,58):new Rectangle(0,0,64,18);grip.Text=wide?"⋮":"•••";
   ClientSize=target;MinimumSize=target;MaximumSize=target;
  }finally{toolbar.ResumeLayout(true);ResumeLayout(true);}
 }
 static int PopupAxis(long value,int start,int span,int popupSpan){long last=(long)start+Math.Max(0L,(long)span-popupSpan);return (int)Math.Max((long)start,Math.Min(last,value));}
 static Point PopupLocation(Rectangle area,Rectangle bar,Size popup){
  if(popup.Width<=0||popup.Height<=0)throw new ArgumentOutOfRangeException("popup");
  int x=PopupAxis(bar.Left,area.Left,area.Width,popup.Width),y=PopupAxis(bar.Top,area.Top,area.Height,popup.Height);
  long right=(long)bar.Left+bar.Width,bottom=(long)bar.Top+bar.Height;
  var atRight=new Point(PopupAxis(right+8,area.Left,area.Width,popup.Width),y);
  bool fits=popup.Width<=area.Width&&popup.Height<=area.Height;
  if(fits&&atRight.X>=right)return atRight;
  var atLeft=new Point(PopupAxis((long)bar.Left-popup.Width-8,area.Left,area.Width,popup.Width),y);
  if(fits&&(long)atLeft.X+popup.Width<=bar.Left)return atLeft;
  var below=new Point(x,PopupAxis(bottom+8,area.Top,area.Height,popup.Height));
  if(fits&&below.Y>=bottom)return below;
  var above=new Point(x,PopupAxis((long)bar.Top-popup.Height-8,area.Top,area.Height,popup.Height));
  if(fits&&(long)above.Y+popup.Height<=bar.Top)return above;
  return atRight;
 }
 void ShowPopup(Form popup){var area=Screen.FromControl(this).WorkingArea;popup.StartPosition=FormStartPosition.Manual;popup.Location=PopupLocation(area,Bounds,popup.Size);popup.Show(this);popup.Location=PopupLocation(area,Bounds,popup.Size);}
 static Point ClampPosition(Rectangle area,Size size,Point point){return new Point(Math.Max(area.Left,Math.Min(point.X,area.Right-size.Width)),Math.Max(area.Top,Math.Min(point.Y,area.Bottom-size.Height)));}
 void FinishPlacement(bool commitUserPosition=true){if(commitUserPosition)unclippedLocation=null;positionSaveTimer.Stop();hovered=null;clickedControl=null;launchPointer=Cursor.Position;movementToArm=16;awaitingMovement=true;Reset();if(positionReady)SavePosition();if(topmostKeeper!=null)topmostKeeper.Refresh();}
 void KeepToolbarReachable(){
  if(!positionReady||!Visible||movingToolbar||placingToolbar||settings.Visible||gameSettings.Visible||positions.Visible)return;
  CursorClip native;if(!GetClipCursor(out native)||native.Right<=native.Left||native.Bottom<=native.Top)return;
  var clip=Rectangle.FromLTRB(native.Left,native.Top,native.Right,native.Bottom);ApplyCursorClip(clip,Screen.FromRectangle(clip).WorkingArea);
 }
 void ApplyCursorClip(Rectangle clip,Rectangle workingArea){
  if(pulse.Running)return;
  var preferred=unclippedLocation??Location;Point destination;
  if(!ClipToolbarPlacement.TryLocation(clip,workingArea,new Rectangle(preferred,Size),out destination))return;
  if(destination==Location){if(destination==preferred)unclippedLocation=null;return;}
  if(!unclippedLocation.HasValue)unclippedLocation=Location;
  positionSaveTimer.Stop();placingToolbar=true;try{Location=destination;}finally{placingToolbar=false;}
  if(destination==preferred)unclippedLocation=null;
  hovered=null;clickedControl=null;launchPointer=Cursor.Position;movementToArm=16;awaitingMovement=true;ResetDwell("toolbar kept inside pointer area");if(topmostKeeper!=null)topmostKeeper.Refresh();
 }
 void DockToolbar(Rectangle area,int col,int row){ApplyToolbarPlacement(ToolbarPlacement.Grid(area,col,row));}
 void ApplyToolbarPlacement(ToolbarPlacement.Result placement){placingToolbar=true;try{ApplyOrientation(placement.Horizontal);dockEdge=placement.Edge;Location=placement.Location;}finally{placingToolbar=false;}FinishPlacement();}
 void PlaceAfterDrag(Rectangle area,Rectangle before){
  ApplyToolbarPlacement(ToolbarPlacement.AfterMove(area,before));
 }
 void FinishToolbarMove(){PlaceAfterDrag(Screen.FromRectangle(Bounds).WorkingArea,Bounds);}
 void RestorePosition(){try{
  string[] saved=File.ReadAllLines(positionFile);int x,y;if(saved.Length<2||!int.TryParse(saved[0],out x)||!int.TryParse(saved[1],out y))return;
  var area=Screen.FromPoint(new Point(x,y)).WorkingArea;StartPosition=FormStartPosition.Manual;
  if(saved.Length>=3 && (saved[2]=="Horizontal"||saved[2]=="Vertical")){
   var savedSize=saved[2]=="Horizontal"?ToolbarPlacement.WideSize:ToolbarPlacement.TallSize;
   PlaceAfterDrag(area,new Rectangle(new Point(x,y),savedSize));
  }else{PlaceAfterDrag(area,new Rectangle(new Point(x,y),Size));}
 }catch{}}
 void SavePosition(){try{var preferred=unclippedLocation??Location;OpenDwellRuntime.WriteAllLines(positionFile,new[]{preferred.X.ToString(),preferred.Y.ToString(),horizontal?"Horizontal":"Vertical",dockEdge});}catch{}}

 Button Btn(string text,EventHandler action){var b=new IconButton(){Text=text,Width=52,Height=46,Margin=new Padding(2,1,2,3)};b.Click+=action;return b;}
 class IconButton:Button{
 public bool LightTheme{get;set;}
 bool isLocked;public bool Locked{get{return isLocked;}set{if(isLocked==value)return;isLocked=value;Invalidate();}}
 bool selected;public bool Selected {get{return selected;}set{if(selected==value)return;selected=value;Invalidate();}}
 public void PerformDwellClick(){if(Enabled && Visible)OnClick(EventArgs.Empty);}
 public IconButton(){SetStyle(ControlStyles.Selectable,false);TabStop=false;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Color.FromArgb(40,40,40);ForeColor=Color.White;SetStyle(ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;bool hover=ClientRectangle.Contains(PointToClient(Cursor.Position));g.Clear(Selected?(hover?Color.FromArgb(29,82,47):Color.FromArgb(19,54,32)):(hover?(LightTheme?Color.FromArgb(210,210,210):Color.FromArgb(65,65,65)):BackColor));if(Selected){using(var selection=new Pen(Color.FromArgb(74,232,125),2))g.DrawRectangle(selection,1,1,Width-3,Height-3);}var state=g.Save();g.ScaleTransform(52f/66f,0.72f);Color accent=Selected?Color.FromArgb(74,232,125):ForeColor;using(var p=new Pen(accent,2.4f))using(var f=new SolidBrush(accent)){
 string t=Text;if(t=="Left"||t=="Right"||t=="Double"||t=="Drag"){
 if(t=="Left"||t=="Double")g.FillRectangle(f,23,9,10,14);if(t=="Right")g.FillRectangle(f,34,9,10,14);
 g.DrawArc(p,22,6,23,18,180,180);g.DrawLine(p,22,15,22,33);g.DrawArc(p,22,23,23,20,0,180);g.DrawLine(p,45,15,45,33);g.DrawLine(p,33,7,33,24);g.DrawLine(p,23,24,44,24);
 if(t=="Double")g.DrawString("2",new Font("Segoe UI",12,FontStyle.Bold),f,46,16);
 if(t=="Drag"){g.DrawLine(p,9,20,19,20);g.DrawLine(p,14,15,19,20);g.DrawLine(p,14,25,19,20);}
 }else if(t=="Start" || t=="Stop"){bool running=t=="Stop";Color powerColor=running?Color.FromArgb(74,232,125):Color.FromArgb(239,83,80);using(var light=new SolidBrush(powerColor))using(var outline=new Pen(Color.FromArgb(220,220,220),1.2f))using(var power=new Pen(Color.White,2.4f)){g.FillEllipse(light,18,6,32,32);g.DrawEllipse(outline,18,6,32,32);g.DrawArc(power,25,13,18,18,-45,270);g.DrawLine(power,34,10,34,22);}}else if(t=="Release"){g.DrawArc(p,22,9,25,28,30,290);g.DrawLine(p,22,9,22,20);g.DrawLine(p,22,20,32,20);}else if(t=="OSK"){g.DrawRectangle(p,11,11,44,25);for(int row=0;row<2;row++)for(int col=0;col<6;col++)g.FillRectangle(f,16+col*6,16+row*6,3,3);g.DrawLine(p,23,31,43,31);}else if(t=="Position"){g.DrawLine(p,14,22,52,22);g.DrawLine(p,33,5,33,39);g.DrawLine(p,14,22,21,15);g.DrawLine(p,14,22,21,29);g.DrawLine(p,52,22,45,15);g.DrawLine(p,52,22,45,29);g.DrawLine(p,33,5,26,12);g.DrawLine(p,33,5,40,12);g.DrawLine(p,33,39,26,32);g.DrawLine(p,33,39,40,32);}else if(t=="Settings"){g.DrawEllipse(p,23,10,22,22);g.DrawEllipse(p,30,17,8,8);for(int i=0;i<8;i++){double a=i*Math.PI/4;g.DrawLine(p,34+(float)Math.Cos(a)*13,21+(float)Math.Sin(a)*13,34+(float)Math.Cos(a)*18,21+(float)Math.Sin(a)*18);}}else{g.DrawLine(p,24,12,43,32);g.DrawLine(p,43,12,24,32);}
  }g.Restore(state);if(Locked){int x=Width-14,y=3;using(var bg=new SolidBrush(Color.FromArgb(19,54,32)))g.FillRectangle(bg,x-1,y-1,13,16);using(var lockPen=new Pen(Color.White,1.7f)){g.DrawArc(lockPen,x+3,y,6,9,180,180);g.DrawRectangle(lockPen,x+1,y+5,10,8);}}using(var label=new Font("Segoe UI",7))TextRenderer.DrawText(g,Text=="Stop"?"ON":Text=="Start"?"OFF":Text,label,new Rectangle(0,32,Width,14),Selected?Color.FromArgb(74,232,125):ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPadding);}
 }
 void AddNumber(string title,NumericUpDown n,int x,int y,int value,int min,int max){var l=new Label(){Text=title};l.SetBounds(x,y,112,26);Controls.Add(l);n.Minimum=min;n.Maximum=max;n.Value=value;n.Increment=title.Contains("px")?1:50;n.SetBounds(x+112,y,75,27);Controls.Add(n);}
 static Point CenteredCirclePosition(Size size,Point pointer){return new Point(pointer.X-size.Width/2,pointer.Y-size.Height/2);}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out CursorClip rectangle);
 static Form MatchingSurface(IntPtr root,Point pointer,params Form[] forms){if(root==IntPtr.Zero)return null;foreach(var form in forms)if(form!=null&&!form.IsDisposed&&form.IsHandleCreated&&form.Visible&&form.Handle==root&&form.Bounds.Contains(pointer))return form;return null;}
 Form OwnSurfaceAt(IntPtr root,Point pointer){return MatchingSurface(root,pointer,positions.At(pointer),exitConfirmation,gameSettings,settings,this);}
 bool PointerOverOwnControls(Point pointer){IntPtr root=GetAncestor(WindowFromPoint(pointer),2);var direction=positions.At(pointer);foreach(var form in new Form[]{this,exitConfirmation,settings,gameSettings,direction})if(form!=null&&!form.IsDisposed&&form.IsHandleCreated&&form.Visible&&form.Handle==root)return true;return false;}
 void UpdatePointerCircle(Point pointer,bool visible,int percent){
  IntPtr pointerRoot=GetAncestor(WindowFromPoint(pointer),2);bool overOsk=IsWindowsOsk(pointerRoot),gamePointer=IsRightHoldGame(pointerRoot)&&pointerRoot==GetAncestor(GetForegroundWindow(),2);
  bool showProgress=visual.Checked&&(!GameModeAlways||!hideGameCircle.Checked||overOsk||PointerOverOwnControls(pointer));
  if(!Enabled||IsDisposed||Disposing||ring.IsDisposed||(!gamePointer&&(!visible||!showProgress))){nativePointerRing.Restore();if(!ring.IsDisposed&&ring.Visible)ring.Hide();return;}
  int shownPercent=showProgress&&(!gamePointer||enabled)?percent:0;
  bool nativePointer=enabled&&showProgress&&(overOsk||gamePointer);
  if(nativePointer){if(nativePointerRing.Show(shownPercent,CircleColors[circleColorIndex],(int)radius.Value,overOsk,(int)delay.Value)){if(ring.Visible)ring.Hide();return;}nativePointerRing.YieldToOverlay();}else nativePointerRing.Restore();
  int diameter=Math.Max(14,(int)radius.Value*2);var size=new Size(diameter+12,diameter+12);
  Point location=CenteredCirclePosition(size,pointer);ring.SetFrame(new Rectangle(location,size),pointer,gamePointer);ring.Value=shownPercent;
  ring.ShowAbove(this,overOsk?pointerRoot:IntPtr.Zero);
 }

 // Windows OSK is a protected UIAccess application. Direct mouse clicks are
 // retained; the user can approve administrator permission for compatibility.
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint processId);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr window,int command);
 void ToggleOsk(){IntPtr keyboard=IntPtr.Zero;foreach(var process in Process.GetProcessesByName("osk"))using(process){try{if(process.SessionId==Process.GetCurrentProcess().SessionId&&process.MainWindowHandle!=IntPtr.Zero){keyboard=process.MainWindowHandle;break;}}catch{}}if(keyboard!=IntPtr.Zero&&IsWindowVisible(keyboard)&&!IsIconic(keyboard)){ShowWindowAsync(keyboard,6);return;}if(keyboard!=IntPtr.Zero){ShowWindowAsync(keyboard,9);return;}Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","osk.exe")){UseShellExecute=true});}
 IntPtr oskRoot;uint oskProcess;bool oskRootMatches;
 static bool IsAdministrator(){using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())return new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator); }
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 [DllImport("advapi32.dll")]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
 [DllImport("advapi32.dll")]static extern bool GetTokenInformation(IntPtr token,int info,out int value,int size,out int needed);
 static readonly bool inputUiAccess=ReadUiAccess();
 static bool ReadUiAccess(){IntPtr token;if(!OpenProcessToken(GetCurrentProcess(),8,out token))return false;try{int value,needed;return GetTokenInformation(token,26,out value,4,out needed)&&value!=0;}finally{CloseHandle(token);}}
 bool IsWindowsOsk(IntPtr root){
  if(root==IntPtr.Zero)return false;uint pid;GetWindowThreadProcessId(root,out pid);
  if(root==oskRoot&&pid==oskProcess)return oskRootMatches;oskRoot=root;oskProcess=pid;oskRootMatches=false;
  try{using(var process=Process.GetProcessById((int)pid))oskRootMatches=string.Equals(process.ProcessName,"osk",StringComparison.OrdinalIgnoreCase);}catch{}
  return oskRootMatches;
 }

 static bool SpecialMode(string choice){return choice=="Right"||choice=="Double"||choice=="Drag";}
 bool ModeIsLocked {get{return SpecialMode(mode)&&lockedMode==mode;}}
 void RefreshModeButtons(){foreach(Control c in toolbar.Controls){var button=c as IconButton;if(button==null)continue;button.Selected=button.Text==mode;button.Locked=button.Selected&&ModeIsLocked;if(SpecialMode(button.Text))button.AccessibleDescription=button.Locked?(button.Text=="Right"?"Locked. In Syberia Remastered, dwell in the game to hold Right. Select Left to unlock.":"Locked. Select Left to unlock."):"Select once for one use. Select again to lock.";}}
 void ReturnToLeftAfterUse(){if(!ModeIsLocked&&!pulse.Dragging){lockedMode=null;mode="Left";RefreshModeButtons();}}
 void SelectMode(string choice){
  if(choice!="Left"&&!SpecialMode(choice))return;
  bool selectAgain=mode==choice&&SpecialMode(choice);Release();
  if(choice=="Left"){lockedMode=null;mode="Left";}
  else{lockedMode=selectAgain?choice:null;mode=choice;}
  RefreshModeButtons();Reset();
 }
 void Toggle(){enabled=!enabled;if(!enabled)nativePointerRing.Restore();Release();inputError="";RefreshModeButtons();Reset();pause.Text=enabled?"Stop":"Start";}
 static bool UseRightHold(string choice,bool locked,bool syberia){return choice=="Right"&&locked&&syberia;}
 static bool RightHoldStaysInGame(bool on,string choice,bool locked,bool syberia,IntPtr pointerRoot,IntPtr foregroundRoot,IntPtr heldWindow){return on&&UseRightHold(choice,locked,syberia)&&heldWindow!=IntPtr.Zero&&pointerRoot==heldWindow&&foregroundRoot==heldWindow;}
 bool UpdateRightHoldScope(IntPtr pointerRoot,IntPtr foregroundRoot,bool syberia){if(!pulse.HoldingRight)return false;rawMoved=false;if(RightHoldStaysInGame(enabled,mode,ModeIsLocked,syberia,pointerRoot,foregroundRoot,clickWindow))return true;Release();ResetDwell("right hold left game");return false;}
 bool ObserveRightHoldActivity(Point pointer,bool rawMovement,long now){if(!pulse.HoldingRight)return false;rawMoved=false;int tolerance=Math.Max(2,Math.Min(4,(int)radius.Value));if(rawMovement||MovedBeyond(pointer,rightHoldAnchor,tolerance)){rightHoldAnchor=pointer;rightHoldStillSince=now;}if(now-rightHoldStillSince<(long)delay.Value)return true;Release();ResetDwell("right hold released after pause");latched=true;anchor=pointer;return false;}
 bool MaintainRightHold(long now){if(!pulse.HoldingRight)return false;Point pointer=Cursor.Position;IntPtr root=GetAncestor(WindowFromPoint(pointer),2);if(!UpdateRightHoldScope(root,GetAncestor(GetForegroundWindow(),2),IsRightHoldGame(root)))return false;return ObserveRightHoldActivity(pointer,relativeGameMotion.Consume(Math.Max(2,Math.Min(4,(int)radius.Value))),now);}
 void BeginSelectedClick(bool syberia,long now,Func<uint,bool> sender){if(mode=="Drag"){if(drag)Release();else pulse.BeginDrag(sender);}else if(UseRightHold(mode,ModeIsLocked,syberia)){relativeGameMotion.Reset();rightHoldAnchor=Cursor.Position;rightHoldStillSince=now;pulse.BeginDrag(true,sender);}else pulse.Begin(mode=="Right",mode=="Double",Math.Max((int)hold.Value,GameModeAlways?120:10),(int)doubleGap.Value,now,sender);}

 static int DwellPercent(long now,long started,int dwellMs){if(dwellMs<=0||now<=started)return 0;long elapsed=now-started;return elapsed>=dwellMs?100:(int)(elapsed*100/dwellMs);}
 static bool MovedBeyond(Point point,Point origin,int tolerance){long dx=Math.Abs((long)point.X-origin.X),dy=Math.Abs((long)point.Y-origin.Y);return dx>tolerance||dy>tolerance||dx*dx+dy*dy>(long)tolerance*tolerance;}
 void ClearDwellDisplay(){progress.Value=0;ring.Value=0;nativePointerRing.ClearProgress();}
 void CompleteClickSequence(Point pointer,long completedAt){ClearDwellDisplay();relativeGameMotion.Reset();since=completedAt;latched=(!repeat.Checked||IsTaskbarRoot(clickWindow))&&!MovedBeyond(pointer,clickPoint,(int)radius.Value);anchor=latched?clickPoint:pointer;ReturnToLeftAfterUse();}
 void ObservePointerMovement(Point pointer){if(pulse.Running&&MovedBeyond(pointer,clickPoint,(int)radius.Value)){Release();ResetDwell("movement during press");anchor=pointer;}else if(latched&&MovedBeyond(pointer,anchor,(int)radius.Value)){ResetDwell("movement after click");anchor=pointer;}}

 // Activation can briefly have no foreground window. That is not a new target.
 // A press that activates its own target must also finish before we reset dwell.
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr window,System.Text.StringBuilder name,int length);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string className,string title);
 static bool IsTaskbarClass(string name){return name=="Shell_TrayWnd"||name=="Shell_SecondaryTrayWnd"||name=="NotifyIconOverflowWindow";}
 static bool IsTaskbarRoot(IntPtr window){if(window==IntPtr.Zero)return false;var name=new System.Text.StringBuilder(128);return GetClassName(window,name,name.Capacity)>0&&IsTaskbarClass(name.ToString());}
 static bool ExpectedClickActivation(bool busy,bool targetMatch,bool taskbar){return busy&&(targetMatch||taskbar);}
 void ObserveForegroundChange(IntPtr foreground){
  if(foreground==IntPtr.Zero || foreground==lastForeground)return;
  bool activatingClickTarget=ExpectedClickActivation(pulse.Busy,clickWindow!=IntPtr.Zero&&GetAncestor(foreground,2)==clickWindow,IsTaskbarRoot(clickWindow));
  if(GameModeAlways && !activatingClickTarget){bool waitForMovement=latched||clickedControl!=null||pulse.Busy;Release();ResetDwell("foreground changed");if(waitForMovement){awaitingMovement=true;launchPointer=Cursor.Position;movementToArm=(int)radius.Value;}}
  lastForeground=foreground;
 }
 static void RequireRightHold(bool condition,string message){if(!condition)throw new InvalidOperationException("Right-hold self-test: "+message);}
 void SelfTestRightHold(){
  bool originalEnabled=enabled,originalRaw=rawMotion.Checked,originalReady=settingsReady;string originalMode=mode,originalLocked=lockedMode,originalPause=pause.Text;settingsReady=false;
  var events=new System.Collections.Generic.List<uint>();Func<uint,bool> fake=delegate(uint flags){events.Add(flags);return true;};
  var game=new IntPtr(101);var other=new IntPtr(102);
  Action startLocked=delegate{SelectMode("Left");SelectMode("Right");SelectMode("Right");enabled=true;clickWindow=game;clickPoint=Cursor.Position;events.Clear();BeginSelectedClick(true,0,fake);};
  try{
   RequireRightHold(UseRightHold("Right",true,true)&&!UseRightHold("Right",false,true)&&!UseRightHold("Right",true,false)&&!UseRightHold("Double",true,true),"only locked Syberia Right becomes a hold");
   startLocked();RequireRightHold(pulse.HoldingRight&&!pulse.HoldingLeft&&pulse.Dragging&&events.Count==1&&events[0]==8,"one right-down starts the camera hold");
   for(int index=1;index<=5;index++){RequireRightHold(UpdateRightHoldScope(game,game,true),"hold remains in its game");RequireRightHold(!pulse.Tick(index*1000000L),"stationary dwell must not end the hold");}
   RequireRightHold(events.Count==1,"holding must not repeat right-down or send right-up");
   startLocked();long dwell=(long)delay.Value;RequireRightHold(ObserveRightHoldActivity(Cursor.Position,false,dwell-1),"hold allows a full dwell to start moving");
   RequireRightHold(!ObserveRightHoldActivity(Cursor.Position,false,dwell)&&!pulse.Busy&&latched&&ModeIsLocked&&events.Count==2&&events[1]==16,"stationary pause releases a camera-locked cursor without unlocking the mode");
   rawMotion.Checked=true;startLocked();rawMoved=true;RequireRightHold(!ObserveRightHoldActivity(Cursor.Position,false,dwell)&&latched&&!rawMoved,"advanced raw checking must not rearm from stale camera movement");rawMotion.Checked=originalRaw;
   startLocked();long step=Math.Max(1,dwell/2);for(int index=1;index<=5;index++)RequireRightHold(ObserveRightHoldActivity(Cursor.Position,true,index*step),"raw physical motion keeps a recentered camera cursor held");
   RequireRightHold(events.Count==1&&!ObserveRightHoldActivity(Cursor.Position,false,5*step+dwell)&&events.Count==2&&events[1]==16,"camera hold ends when physical motion stops");
   for(int scenario=0;scenario<4;scenario++){
    startLocked();if(scenario==3)enabled=false;
    bool retained=UpdateRightHoldScope(scenario==0?other:game,scenario==1?other:game,scenario!=2);
    RequireRightHold(!retained&&!pulse.Busy&&!pulse.HoldingRight&&events.Count==2&&events[1]==16,"leaving pointer/focus/game/power scope releases once");
    RequireRightHold(mode=="Right"&&ModeIsLocked,"scope release preserves the locked click type");
    UpdateRightHoldScope(other,other,false);RequireRightHold(events.Count==2,"scope release is not repeated");
   }
   startLocked();SelectMode("Left");RequireRightHold(!pulse.Busy&&mode=="Left"&&!ModeIsLocked&&events.Count==2&&events[1]==16,"Left releases and unlocks Right");
   startLocked();ReleaseAllButtons(fake);RequireRightHold(!pulse.Busy&&events.Count==4&&events[1]==16&&events[2]==4&&events[3]==16,"Release clears both mouse buttons");
   startLocked();Toggle();RequireRightHold(!enabled&&!pulse.Busy&&events.Count==2&&events[1]==16,"OFF releases Right");
   enabled=true;SelectMode("Left");SelectMode("Right");clickWindow=game;events.Clear();BeginSelectedClick(true,0,fake);
   RequireRightHold(!pulse.HoldingRight&&pulse.Running&&pulse.Tick(120)&&events.Count==2&&events[0]==8&&events[1]==16,"unlocked Right remains a short click");
   CompleteClickSequence(Cursor.Position,120);RequireRightHold(mode=="Left","one-use Right returns to Left");
   SelectMode("Right");SelectMode("Right");clickWindow=other;events.Clear();BeginSelectedClick(false,0,fake);
   RequireRightHold(!pulse.HoldingRight&&pulse.Tick(120)&&events.Count==2&&events[0]==8&&events[1]==16,"locked Right outside Syberia remains a short click");
   CompleteClickSequence(Cursor.Position,120);RequireRightHold(mode=="Right"&&ModeIsLocked,"ordinary locked clicks keep Right selected");
   SelectMode("Left");SelectMode("Drag");events.Clear();BeginSelectedClick(true,0,fake);
   RequireRightHold(pulse.HoldingLeft&&!pulse.HoldingRight&&events.Count==1&&events[0]==2,"ordinary Drag still holds Left");Release();RequireRightHold(!pulse.Busy&&events.Count==2&&events[1]==4,"ordinary Drag releases Left");
   startLocked();Release();events.Clear();int failures=1;Func<uint,bool> failing=delegate(uint flags){events.Add(flags);if(flags==16&&failures>0){failures--;return false;}return true;};
   BeginSelectedClick(true,0,failing);UpdateRightHoldScope(other,game,false);
   RequireRightHold(pulse.Busy&&pulse.Running&&!pulse.HoldingRight&&events.Count==2&&events[1]==16,"failed right-up remains pending");
   RequireRightHold(pulse.Tick(20)&&!pulse.Busy&&events.Count==3&&events[2]==16,"failed right-up is retried without another down");
   RequireRightHold(!ForeignButtonHeld(false,true,false,true)&&ForeignButtonHeld(true,true,false,true)&&ForeignButtonHeld(true,true,true,false),"owned hold never masks the other physical button");
   RequireRightHold(!MouseBlocksDwell(RecoveryControl(toolbar.Controls[1],true),true),"toolbar Left remains a recovery control");
  }finally{pulse.Cancel();rawMotion.Checked=originalRaw;settingsReady=originalReady;enabled=originalEnabled;mode=originalMode;lockedMode=originalLocked;pause.Text=originalPause;clickWindow=IntPtr.Zero;RefreshModeButtons();Reset();}
 }
 void SelfTestForegroundRearm(){
  Indicator.SelfTest(this);
  SelfTestRightHold();
  if(!IsTaskbarClass("Shell_TrayWnd")||!IsTaskbarClass("Shell_SecondaryTrayWnd")||IsTaskbarClass("WindowsForms10.Window"))throw new InvalidOperationException("Taskbar identity check failed.");
  if(!ExpectedClickActivation(true,false,true)||!ExpectedClickActivation(true,true,false)||ExpectedClickActivation(false,false,true)||ExpectedClickActivation(true,false,false))throw new InvalidOperationException("Taskbar activation check failed.");
  using(var a=new Form())using(var b=new Form()){IntPtr first=a.Handle,second=b.Handle;latched=true;awaitingMovement=false;lastForeground=first;ObserveForegroundChange(IntPtr.Zero);if(!latched||awaitingMovement)throw new InvalidOperationException("Transient focus loss must preserve the click latch.");ObserveForegroundChange(second);if(!awaitingMovement)throw new InvalidOperationException("Focus changes must not repeat a stationary click.");
   var events=new System.Collections.Generic.List<uint>();Func<uint,bool> fake=delegate(uint flags){events.Add(flags);return true;};lastForeground=second;clickWindow=first;awaitingMovement=false;pulse.Begin(false,false,120,100,0,fake);ObserveForegroundChange(first);if(!pulse.Running||awaitingMovement||!pulse.Tick(120)||events.Count!=2||events[0]!=2||events[1]!=4)throw new InvalidOperationException("Target activation must complete the original click.");
  }
  bool wasReady=settingsReady,wasRepeat=repeat.Checked;settingsReady=false;try{var taskbar=FindWindow("Shell_TrayWnd",null);if(taskbar!=IntPtr.Zero){repeat.Checked=true;clickWindow=taskbar;clickPoint=Cursor.Position;CompleteClickSequence(clickPoint,clock.ElapsedMilliseconds);if(!latched)throw new InvalidOperationException("Taskbar must not repeat while still.");}}finally{repeat.Checked=wasRepeat;settingsReady=wasReady;}
  relativeGameMotion.Add(10,0);ResetDwell("self-test anchor reset");relativeGameMotion.Add(6,0);if(relativeGameMotion.Consume(15))throw new InvalidOperationException("Dwell reset must discard previous raw movement.");
  relativeGameMotion.Reset();relativeGameMotion.Add(10,0);clickWindow=IntPtr.Zero;clickPoint=Cursor.Position;CompleteClickSequence(clickPoint,clock.ElapsedMilliseconds);relativeGameMotion.Add(6,0);if(relativeGameMotion.Consume(15))throw new InvalidOperationException("Click completion must discard previous raw movement.");relativeGameMotion.Reset();
  lastForeground=IntPtr.Zero;clickWindow=IntPtr.Zero;clickedControl=null;latched=false;awaitingMovement=true;launchPointer=Cursor.Position;movementToArm=16;Reset();
 }

 const long DiagnosticDuration=1800000;
 bool diagnostics;long nextDiagnosticsCheck;bool DiagnosticsEnabled{get{long now=clock.ElapsedMilliseconds;if(now>=nextDiagnosticsCheck){diagnostics=File.Exists(OpenDwellRuntime.DiagnosticsEnabledPath);nextDiagnosticsCheck=now+1000;}return diagnostics;}}long nextDiagnostic,nextMoveDiagnostic;int diagnosticResets;string diagnosticReason="startup",diagnosticTarget="none";bool diagnosticStarted,diagnosticOwnRoot;
 static string OwnControlName(Control control){return control==null?"none":control is ButtonBase?control.Text.Replace("\r"," ").Replace("\n"," "):control.GetType().Name;}
 void TraceMouseInput(uint flags,bool accepted,bool old){
  if(!DiagnosticsEnabled || clock.ElapsedMilliseconds>DiagnosticDuration)return;
  if(flags==GamePointerSynchronizer.MoveInputFlags){long now=clock.ElapsedMilliseconds;if(now<nextMoveDiagnostic)return;nextMoveDiagnostic=now+250;}
  try{OpenDwellRuntime.AppendAllText(OpenDwellRuntime.DiagnosticsLogPath,DateTime.UtcNow.ToString("o")+" mouseFlags="+flags+" accepted="+accepted+" legacy="+old+"\r\n");}catch{}
  nextDiagnostic=0;
 }
 void TraceDwell(string phase,int percent){
  long elapsed=clock.ElapsedMilliseconds;if(!DiagnosticsEnabled || elapsed<nextDiagnostic || elapsed>DiagnosticDuration)return;nextDiagnostic=elapsed+250;
  try{string path=OpenDwellRuntime.DiagnosticsLogPath;if(!diagnosticStarted){OpenDwellRuntime.WriteAllText(path,"OpenDwell temporary diagnostics: states only, no window titles or screen content.\r\nDpiAware="+IsProcessDPIAware()+" windowDpi="+GetDpiForWindow(Handle)+" managedScreen="+Screen.FromControl(this).Bounds.Width+","+Screen.FromControl(this).Bounds.Height+"\r\n");diagnosticStarted=true;}
   Point pointer=Cursor.Position;CursorClip clip;string clipText=GetClipCursor(out clip)?(clip.Left-Left)+","+(clip.Top-Top)+","+(clip.Right-clip.Left)+","+(clip.Bottom-clip.Top):"unavailable";
   Point physical;CursorClip physicalBar;string physicalText="unavailable";if(GetPhysicalCursorPos(out physical) && DwmGetWindowAttribute(Handle,9,out physicalBar,16)==0)physicalText=(physical.X-physicalBar.Left)+","+(physical.Y-physicalBar.Top)+" physicalBarSize="+(physicalBar.Right-physicalBar.Left)+","+(physicalBar.Bottom-physicalBar.Top)+" physicalOwnRoot="+(GetAncestor(WindowFromPhysicalPoint(physical),2)==Handle);
   bool rightPointOwn=false;foreach(Control button in toolbar.Controls)if(button.Text=="Right"){var sample=button.PointToScreen(new Point(button.Width/2,button.Height/2));rightPointOwn=GetAncestor(WindowFromPoint(sample),2)==Handle;break;}
   IntPtr pointerRoot=GetAncestor(WindowFromPoint(pointer),2),foregroundRoot=GetAncestor(GetForegroundWindow(),2);OpenDwellRuntime.AppendAllText(path,"display ringVisible="+ring.Visible+" visual="+visual.Checked+" hideGame="+hideGameCircle.Checked+" ringRel="+(ring.Left-pointer.X)+","+(ring.Top-pointer.Y)+" ownLeft="+pulse.HoldingLeft+" ownRight="+pulse.HoldingRight+" modeLocked="+ModeIsLocked+" pointerSyberia="+IsRightHoldGame(pointerRoot)+" foregroundSyberia="+IsRightHoldGame(foregroundRoot)+" sameForeground="+(pointerRoot==foregroundRoot)+" nativeRing="+nativePointerRing.DiagnosticState+" oskOverlayCovered="+(IsWindowsOsk(pointerRoot)&&ring.Visible&&ToolbarTopmostKeeper.IsBehindTarget(ring.Handle,pointerRoot))+"\r\n");
   OpenDwellRuntime.AppendAllText(path,DateTime.UtcNow.ToString("o")+" phase="+phase+" on="+enabled+" appEnabled="+Enabled+" mode="+mode+" latched="+latched+" percent="+percent+" elapsedDwell="+(elapsed-since)+" resets="+diagnosticResets+" lastReset="+diagnosticReason+" pulse="+pulse.Busy+" leftHeld="+(GetAsyncKeyState(1)<0)+" rightHeld="+(GetAsyncKeyState(2)<0)+" raw="+rawMotion.Checked+" inputError="+(!string.IsNullOrEmpty(inputError))+" pointerRel="+(pointer.X-Left)+","+(pointer.Y-Top)+" barContains="+Bounds.Contains(pointer)+" barVisible="+Visible+" barSize="+Width+","+Height+" ownRoot="+diagnosticOwnRoot+" target="+diagnosticTarget+" clicked="+OwnControlName(clickedControl)+" hovered="+OwnControlName(hovered)+" gameSync="+syncGame.Checked+" syncBlocked="+gameSyncBlocked+" pointerOsk="+IsWindowsOsk(GetAncestor(WindowFromPoint(pointer),2))+" rightPointOwn="+rightPointOwn+" settingsVisible="+settings.Visible+" gameSettingsVisible="+gameSettings.Visible+" clipRel="+clipText+" physicalRel="+physicalText+"\r\n");
  }catch{}
 }
 void Reset(){ResetDwell("control");}
 void ResetDwell(string reason){anchor=Cursor.Position;relativeGameMotion.Reset();since=clock.ElapsedMilliseconds;latched=false;ClearDwellDisplay();diagnosticReason=reason;diagnosticResets++;}
 void Release(){bool hadActive=pulse.Busy;pulse.Cancel();if(hadActive&&!pulse.Busy)ReturnToLeftAfterUse();}
 void ReleaseAllButtons(Func<uint,bool> sender){Release();sender(4);sender(16);Reset();}
 bool RecoveryControl(Control target,bool toolbarTarget){return toolbarTarget && (target is Button || target is CheckBox);}
 bool MouseBlocksDwell(bool recoveryControl,bool buttonHeld){return !recoveryControl && (pulse.Running || buttonHeld);}
 void Tick(object sender,EventArgs e){long now=clock.ElapsedMilliseconds;if(TickToolbarDrag(now))return;KeepToolbarReachable();bool keepRight=MaintainRightHold(now);Text="Open Dwell • "+(enabled?mode:"stopped")+(pulse.HoldingRight?" • holding right":"");status.Text=inputError!=""?inputError:(enabled?"ON — "+mode+(pulse.HoldingRight?" (holding right)":""):"OFF — start to enable clicks");if(movingToolbar || placingToolbar){since=now;UpdatePointerCircle(Cursor.Position,enabled,0);TraceDwell("positioning toolbar",0);return;}
 ObserveForegroundChange(GetForegroundWindow());
 if(pulse.Tick(now))CompleteClickSequence(Cursor.Position,clock.ElapsedMilliseconds);
 if(keepRight&&pulse.HoldingRight){since=now;int releaseProgress=DwellPercent(now,rightHoldStillSince,(int)delay.Value);progress.Value=releaseProgress;UpdatePointerCircle(Cursor.Position,enabled,releaseProgress);TraceDwell("holding right in Syberia",releaseProgress);return;}
 Point p=Cursor.Position;ObservePointerMovement(p);IntPtr pointerRoot=GetAncestor(WindowFromPoint(p),2);bool rawGame=enabled&&syncGame.Checked&&IsSystemMouseGame(pointerRoot)&&pointerRoot==GetAncestor(GetForegroundWindow(),2);bool gameMotion=false;if(rawGame)gameMotion=relativeGameMotion.Consume((int)radius.Value);else relativeGameMotion.Reset();if(gameMotion){if(pulse.Running)Release();ResetDwell("game mouse moved");}if(awaitingMovement){if(!MovedBeyond(p,launchPointer,movementToArm)&&!gameMotion){UpdatePointerCircle(p,enabled,0);TraceDwell("waiting for initial movement",0);return;}awaitingMovement=false;}Form direction=positions.At(p);Form surface=OwnSurfaceAt(pointerRoot,p);bool own=surface!=null;Control target=null;if(own){Point local=surface.PointToClient(p);target=surface.GetChildAtPoint(local);while(target!=null && target.HasChildren && !(target is Button) && !(target is CheckBox) && !(target is TrackBar) && !(target is NumericUpDown)){var child=target.GetChildAtPoint(target.PointToClient(p));if(child==null)break;target=child;}}
 bool overOsk=IsWindowsOsk(pointerRoot);SynchronizeGamePointer(p,pointerRoot,own,overOsk,now);if(overOsk&&(OpenDwellRuntime.IsStoreBuild||(!inputUiAccess&&!IsAdministrator())))status.Text=OpenDwellRuntime.IsStoreBuild?"Protected-window input is unsupported in this Store build":"OSK input needs the trusted accessibility installation.";diagnosticOwnRoot=own;diagnosticTarget=OwnControlName(target);if(clickedControl!=null){if(own && target==clickedControl){UpdatePointerCircle(p,enabled||own,0);since=now;TraceDwell("waiting to leave toolbar button",0);return;}clickedControl=null;}bool moved=rawMoved;rawMoved=false;if(GameModeAlways && rawMotion.Checked && moved && !own)ResetDwell("raw movement");if(target!=hovered){hovered=target;ResetDwell("toolbar target changed");}
 if(MovedBeyond(p,anchor,(int)radius.Value))ResetDwell("pointer moved");
 bool moveGrip=own&&target==grip&&mode=="Drag";bool toolbar=own && (target is Button || target is CheckBox) && (!positions.Visible || direction!=null);bool active=Enabled && (toolbar || moveGrip || (enabled && !positions.Visible && !ExitPromptVisible && !own));
 bool buttonHeld=ForeignButtonHeld(GetAsyncKeyState(1)<0,GetAsyncKeyState(2)<0,pulse.HoldingLeft,pulse.HoldingRight);
 if(!active || MouseBlocksDwell(RecoveryControl(target,toolbar),buttonHeld)){since=now;progress.Value=0;UpdatePointerCircle(p,enabled||toolbar||moveGrip,0);TraceDwell(!active?(!enabled?"power off":positions.Visible?"position picker":"own background or disabled"):pulse.Running?"sending click":"mouse button held",0);return;}
 int pct=DwellPercent(clock.ElapsedMilliseconds,since,(int)delay.Value);progress.Value=latched?0:pct;
 UpdatePointerCircle(p,enabled||toolbar||moveGrip,latched?0:pct);
 TraceDwell(latched?"waiting for movement":"counting",latched?0:pct);
 if(pct>=100 && !latched){latched=true;ClearDwellDisplay();if(soundEnabled)ClickSound.Play();if(moveGrip){BeginToolbarDrag(p,now);return;}if(toolbar){if(target is CheckBox)((CheckBox)target).Checked=!((CheckBox)target).Checked;else if(target is IconButton)((IconButton)target).PerformDwellClick();else ((Button)target).PerformClick();latched=true;return;}
 clickPoint=Cursor.Position;clickWindow=pointerRoot;
 if(!TryDesktopClick(pointerRoot,now))BeginSelectedClick(IsRightHoldGame(pointerRoot)&&pointerRoot==GetAncestor(GetForegroundWindow(),2),now,SelectSender());
 anchor=Cursor.Position;



 }
 Text="Open Dwell • "+(enabled?mode:"paused")+(pulse.HoldingRight?" • holding right":drag?" • dragging":"");status.Text=inputError!=""?inputError:(enabled?"Active":"Paused")+" | "+mode+(pulse.HoldingRight?" (holding right)":pulse.HoldingLeft?" (holding left)":"")+" | Hover Start/Stop or Release";
 }
 class Indicator:Form {
  int value;Color circleColor=Color.White;Rectangle circleFrame;Point pointerHotspot;bool drawPointer;
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr insertAfter,int x,int y,int width,int height,uint flags);
  public int Value{get{return value;}set{int next=Math.Max(0,Math.Min(100,value));if(this.value==next)return;this.value=next;Invalidate();}}
  public Color CircleColor{get{return circleColor;}set{if(circleColor==value)return;circleColor=value;Invalidate();}}
  public Indicator(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;MinimumSize=new Size(42,42);MaximumSize=MinimumSize;Size=MinimumSize;BackColor=Color.FromArgb(1,1,1);TransparencyKey=BackColor;Enabled=false;}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000000|0x20|0x8|0x80;return c;}}
  protected override void WndProc(ref Message m){if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}if(m.Msg==0x21){m.Result=new IntPtr(3);return;}base.WndProc(ref m);}
  static Rectangle InkBounds(Rectangle circleScreen,Rectangle frame){return new Rectangle(circleScreen.Left-frame.Left+6,circleScreen.Top-frame.Top+6,circleScreen.Width-12,circleScreen.Height-12);}
  public void SetFrame(Rectangle circleScreen,Point pointer,bool showPointer){
   Rectangle frame=showPointer?Rectangle.Union(circleScreen,new Rectangle(pointer.X-2,pointer.Y-2,24,30)):circleScreen;
   var localCircle=InkBounds(circleScreen,frame);
   var localHotspot=showPointer?new Point(pointer.X-frame.Left,pointer.Y-frame.Top):Point.Empty;
   bool repaint=circleFrame!=localCircle||pointerHotspot!=localHotspot||drawPointer!=showPointer;
   circleFrame=localCircle;pointerHotspot=localHotspot;drawPointer=showPointer;
   if(Size!=frame.Size){MinimumSize=Size.Empty;MaximumSize=Size.Empty;Bounds=frame;MinimumSize=frame.Size;MaximumSize=frame.Size;repaint=true;}else if(Location!=frame.Location)Location=frame.Location;
   if(repaint)Invalidate();
  }
  public void PinAboveTarget(){ToolbarTopmostKeeper.PinIfNeeded(this);}
  public void ShowAbove(Form owner){ShowAbove(owner,IntPtr.Zero);}
  public void ShowAbove(Form owner,IntPtr oskTarget){if(Owner!=owner)Owner=owner;if(!Visible)Show();PinAboveTarget();if(oskTarget!=IntPtr.Zero)ToolbarTopmostKeeper.PinOverOsk(this,oskTarget);}
  public static void SelfTest(DwellClicker owner){
   bool ownerWasVisible=owner.Visible,ownerPositionReady=owner.positionReady;IntPtr foregroundBefore=GetForegroundWindow();
   try{if(!ownerWasVisible)owner.Show();using(var overlay=new Indicator()){
    var area=Screen.PrimaryScreen.Bounds;var size=new Size(42,42);
    foreach(var point in new[]{new Point(area.Left+10,area.Top+10),new Point(area.Right-1,area.Bottom-1),new Point(area.Left+area.Width/2,area.Top+area.Height/2)}){
     var circle=new Rectangle(CenteredCirclePosition(size,point),size);overlay.SetFrame(circle,point,true);
     Rectangle localCircle=overlay.circleFrame;Point hotspot=overlay.pointerHotspot;
     if(!overlay.Bounds.Contains(point)||!overlay.Bounds.Contains(circle)||localCircle.Size!=new Size(30,30)||new Point(overlay.Left+hotspot.X,overlay.Top+hotspot.Y)!=point||localCircle.Left+localCircle.Width/2!=hotspot.X||localCircle.Top+localCircle.Height/2!=hotspot.Y)throw new InvalidOperationException("Game pointer overlay geometry failed.");
    }
    overlay.Value=50;IntPtr foregroundBeforeOverlay=GetForegroundWindow();overlay.ShowAbove(owner);IntPtr foregroundAfterShow=GetForegroundWindow();Application.DoEvents();if(overlay.Enabled||overlay.Owner!=owner)throw new InvalidOperationException("Pointer overlay must remain disabled and owned while shown.");
    Point arrowHotspot=overlay.pointerHotspot;Point opaqueArrowPixel=new Point(overlay.Left+arrowHotspot.X+3,overlay.Top+arrowHotspot.Y+6);
    if(GetAncestor(WindowFromPoint(opaqueArrowPixel),2)==overlay.Handle)throw new InvalidOperationException("Game pointer overlay must pass mouse hit testing through.");
    if(GetForegroundWindow()==overlay.Handle)throw new InvalidOperationException("Game pointer overlay must not activate. Before="+foregroundBefore+" BeforeOverlay="+foregroundBeforeOverlay+" AfterShow="+foregroundAfterShow+" Overlay="+overlay.Handle+" Owner="+owner.Handle+" Visible="+overlay.Visible+" Enabled="+overlay.Enabled);
    using(var bitmap=new Bitmap(overlay.Width,overlay.Height)){overlay.DrawToBitmap(bitmap,new Rectangle(Point.Empty,overlay.Size));if(bitmap.GetPixel(arrowHotspot.X+3,arrowHotspot.Y+6).ToArgb()==overlay.TransparencyKey.ToArgb())throw new InvalidOperationException("Game pointer arrow did not render.");}
    overlay.Value=0;using(var idle=new Bitmap(overlay.Width,overlay.Height)){overlay.DrawToBitmap(idle,new Rectangle(Point.Empty,overlay.Size));Rectangle circle=overlay.circleFrame;if(idle.GetPixel(circle.Left+circle.Width/2,circle.Top).ToArgb()!=overlay.TransparencyKey.ToArgb())throw new InvalidOperationException("Idle pointer must not show a permanent ring.");if(idle.GetPixel(arrowHotspot.X+3,arrowHotspot.Y+6).ToArgb()==overlay.TransparencyKey.ToArgb())throw new InvalidOperationException("Idle pointer arrow must remain visible.");}
    overlay.Hide();
   }}finally{if(!ownerWasVisible)owner.Hide();owner.positionReady=ownerPositionReady;owner.positionSaveTimer.Stop();}
  }
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;var bounds=circleFrame.IsEmpty?new Rectangle(6,6,Width-12,Height-12):circleFrame;
   if(drawPointer){float x=pointerHotspot.X,y=pointerHotspot.Y;using(var arrow=new System.Drawing.Drawing2D.GraphicsPath()){arrow.AddPolygon(new[]{new PointF(x,y),new PointF(x,y+20),new PointF(x+5,y+15),new PointF(x+10,y+24),new PointF(x+14,y+22),new PointF(x+10,y+14),new PointF(x+19,y+14)});using(var outline=new Pen(Color.Black,3))e.Graphics.DrawPath(outline,arrow);e.Graphics.FillPath(Brushes.White,arrow);using(var edge=new Pen(Color.Black,1))e.Graphics.DrawPath(edge,arrow);}}
   int percent=Math.Max(0,Math.Min(100,Value));
   if(percent>0)using(var progress=new Pen(CircleColor,5))e.Graphics.DrawArc(progress,bounds,-90,percent*3.6f);
  }
 }

}





// Standalone replacement; fully-qualified names allow direct insertion into DwellClicker.cs.
class PositionPicker : System.IDisposable {
 public bool LightTheme{get;set;}
 public readonly System.Collections.Generic.List<System.Windows.Forms.Form> Windows=new System.Collections.Generic.List<System.Windows.Forms.Form>();
 System.Action<int,int> selected;System.Action cancelled;
 System.Drawing.Point openingPointer;
 bool open,opening,completing,armed,disposed;
 public bool Visible {get{return open;}}
 public bool Armed {get{return open&&armed;}}
 public void Open(System.Drawing.Rectangle area,System.Action<int,int> choose,System.Action onCancelled=null){
  if(disposed)throw new System.ObjectDisposedException("PositionPicker");
  if(open||opening||completing)return;
  if(choose==null)throw new System.ArgumentNullException("choose");
  opening=true;
  try{
   openingPointer=System.Windows.Forms.Cursor.Position;armed=false;selected=choose;cancelled=onCancelled;open=true;
   int side=System.Math.Max(54,System.Math.Min(100,System.Math.Min(area.Width,area.Height)/7));
   string[] symbols={"↖","↑","↗","←","Cancel","→","↙","↓","↘"};
   for(int row=0;row<3;row++)for(int col=0;col<3;col++){
    int r=row,c=col;
    var f=new System.Windows.Forms.Form(){FormBorderStyle=System.Windows.Forms.FormBorderStyle.None,ShowInTaskbar=false,TopMost=true,StartPosition=System.Windows.Forms.FormStartPosition.Manual,BackColor=LightTheme?System.Drawing.Color.White:System.Drawing.Color.FromArgb(25,25,25),Size=new System.Drawing.Size(side,side),Location=new System.Drawing.Point(area.Left+col*(area.Width-side)/2,area.Top+row*(area.Height-side)/2)};
    var b=new System.Windows.Forms.Button(){Dock=System.Windows.Forms.DockStyle.Fill,Text=symbols[row*3+col],Font=new System.Drawing.Font("Segoe UI",row==1&&col==1?11:30,System.Drawing.FontStyle.Bold),BackColor=LightTheme?System.Drawing.Color.FromArgb(235,235,235):System.Drawing.Color.FromArgb(35,35,35),ForeColor=LightTheme?System.Drawing.Color.Black:System.Drawing.Color.White,FlatStyle=System.Windows.Forms.FlatStyle.Flat};
    b.Click+=delegate{ObservePointer(System.Windows.Forms.Cursor.Position);Select(c,r);};
    f.FormClosed+=delegate{if(open&&!completing)Complete(null,f);};
    f.Controls.Add(b);Windows.Add(f);f.Show();
   }
  }catch{Close();throw;}finally{opening=false;}
 }
 // Ignore the point that opened Settings/Position, including ordinary tracker jitter.
 // Main may also gate its dwell timer until pointer movement after opening/closing.
 public bool ObservePointer(System.Drawing.Point pointer){
  if(!open)return false;
  long dx=System.Math.Abs((long)pointer.X-openingPointer.X),dy=System.Math.Abs((long)pointer.Y-openingPointer.Y);
  if(!armed&&(dx>16||dy>16||dx*dx+dy*dy>256))armed=true;
  return armed;
 }
 public System.Windows.Forms.Form At(System.Drawing.Point pointer){
  if(!ObservePointer(pointer))return null;
  foreach(var f in Windows)if(!f.IsDisposed&&f.Visible&&f.Bounds.Contains(pointer))return f;
  return null;
 }
 // Used by both mouse clicks and dwell activation. A completed picker consumes one action.
 public bool Select(int col,int row){
  if(col<0||col>2||row<0||row>2)throw new System.ArgumentOutOfRangeException("col/row");
  if(!open||opening||!armed||completing)return false;
  if(col==1&&row==1)Complete(null,null);
  else{var callback=selected;Complete(delegate{callback(col,row);},null);}
  return true;
 }
 public bool Cancel(){if(!open||opening||completing)return false;Complete(null,null);return true;}
 void Complete(System.Action choice,System.Windows.Forms.Form alreadyClosed){
  if(!open||completing)return;
  completing=true;var cancelCallback=cancelled;
  try{CloseWindows(alreadyClosed);if(choice!=null)choice();else if(cancelCallback!=null)cancelCallback();}
  finally{completing=false;}
 }
 void CloseWindows(System.Windows.Forms.Form alreadyClosed){
  open=false;armed=false;selected=null;cancelled=null;
  var windows=Windows.ToArray();Windows.Clear();
  foreach(var f in windows){if(f==alreadyClosed||f.IsDisposed||f.Disposing)continue;f.Close();f.Dispose();}
 }
 // Programmatic shutdown is silent. User selection/cancel always invokes exactly one callback.
 public void Close(){CloseWindows(null);}
 public static System.Drawing.Point Destination(System.Drawing.Rectangle area,System.Drawing.Size size,int col,int row){return new System.Drawing.Point(area.Left+col*System.Math.Max(0,area.Width-size.Width)/2,area.Top+row*System.Math.Max(0,area.Height-size.Height)/2);}
 public void Dispose(){if(disposed)return;disposed=true;Close();}
}


// Ordinary desktop clicks queue the complete press/release sequence together.
// Keep established game/OSK timing and stateful drag/hold operations intact.
static class DesktopClickCompatibility {
 public static bool CoversMonitor(Rectangle target,Rectangle monitor){
  if(target.Width<=0||target.Height<=0||monitor.Width<=0||monitor.Height<=0)return true;
  return target.Left<=monitor.Left+1&&target.Top<=monitor.Top+1&&(long)target.Right>=monitor.Right-1&&(long)target.Bottom>=monitor.Bottom-1;
 }
 public static bool ShouldBatch(string process,string mode,bool fullscreen){
  if(mode!="Left"&&mode!="Right"&&mode!="Double")return false;
  if(string.Equals(process,"explorer",StringComparison.OrdinalIgnoreCase)||string.Equals(process,"NortonUI",StringComparison.OrdinalIgnoreCase))return true;
  foreach(string timed in new[]{"osk","Anno1404","Anno1404Addon","eurotrucks2","SyberiaHD"})if(string.Equals(process,timed,StringComparison.OrdinalIgnoreCase))return false;
  return !fullscreen;
 }
}

// Timed games and held buttons capture the sender for the entire sequence.
class MousePulse {
 System.Func<uint,bool> send; long due; int hold,gap,left; bool down,dragging;uint up;
 public bool Dragging {get{return dragging;}}
 public bool HoldingLeft {get{return down&&dragging&&up==4;}}
 public bool HoldingRight {get{return down&&dragging&&up==16;}}
 public bool Busy {get{return down || left>0;}}
 public bool Running {get{return Busy && !dragging;}}
 public bool Failed {get;private set;}
 public bool BeginPair(bool right,bool twice,long now,System.Func<uint[],uint> batch,System.Func<uint,bool> release){if(Busy)return false;if(right&&twice)throw new ArgumentException("Double clicks use the left button.");send=release;up=right?16u:4u;left=0;dragging=false;Failed=false;uint press=right?8u:2u;uint[] inputs=twice?new[]{press,up,press,up}:new[]{press,up};uint count=batch(inputs);if(count==inputs.Length)return true;Failed=true;if(count<inputs.Length&&(count&1)!=0){down=true;due=now;}return false;}
 public void Begin(bool right,bool twice,int holdMs,int gapMs,long now,System.Func<uint,bool> sender){if(Busy)return;send=sender;up=right?16u:4u;hold=holdMs;gap=gapMs;left=twice?1:0;Failed=false;if(send(right?8u:2u)){down=true;due=now+hold;}else{left=0;Failed=true;}}
 public void BeginDrag(System.Func<uint,bool> sender){BeginDrag(false,sender);}
 public void BeginDrag(bool right,System.Func<uint,bool> sender){if(Busy)return;send=sender;up=right?16u:4u;left=0;Failed=false;if(send(right?8u:2u)){down=true;dragging=true;}else Failed=true;}
 public bool Tick(long now){if(!Busy || dragging || now<due)return false;if(down){if(!send(up)){Failed=true;due=now+20;return false;}down=false;if(left>0){due=now+gap;return false;}return true;}left--;if(send(2)){down=true;due=now+hold;}else{left=0;Failed=true;return true;}return false;}
 public void Cancel(){left=0;dragging=false;if(down){if(send(up)){down=false;Failed=false;}else{Failed=true;due=0;}}}
}






static class ClipToolbarPlacement {
 public static bool TryLocation(Rectangle clip,Rectangle workingArea,Rectangle preferredBounds,out Point destination){
  destination=preferredBounds.Location;
  if(preferredBounds.Width<=0||preferredBounds.Height<=0)return false;
  if(clip.Contains(preferredBounds))return true;
  Rectangle available=Rectangle.Intersect(clip,workingArea);
  if(available.Width<preferredBounds.Width||available.Height<preferredBounds.Height)return false;
  long lastX=(long)available.Left+available.Width-preferredBounds.Width,lastY=(long)available.Top+available.Height-preferredBounds.Height;
  destination=new Point((int)Math.Max((long)available.Left,Math.Min(lastX,preferredBounds.Left)),(int)Math.Max((long)available.Top,Math.Min(lastY,preferredBounds.Top)));return true;
 }
}

// Reassert the toolbar's Z-order without activating it or changing its bounds.
// A separate timer keeps this running even when dwell processing returns early.
sealed class ToolbarTopmostKeeper : IDisposable {
 [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr window,IntPtr insertAfter,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr window,int index);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr parent);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint command);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
 internal static bool MayRaiseAfterTransition(Rectangle foreground,Rectangle monitor,bool sameProcess){
  if(sameProcess)return true;
  if(foreground.Width<=0||foreground.Height<=0||monitor.Width<=0||monitor.Height<=0)return false;
  return !(foreground.Left<=monitor.Left+1&&foreground.Top<=monitor.Top+1&&(long)foreground.Right>=monitor.Right-1&&(long)foreground.Bottom>=monitor.Bottom-1);
 }
 static bool MayRaiseOverForeground(IntPtr foreground,Rectangle bounds){
  if(foreground==IntPtr.Zero)return false;
  uint pid;GetWindowThreadProcessId(foreground,out pid);
  return MayRaiseAfterTransition(bounds,Screen.FromHandle(foreground).Bounds,pid==(uint)Process.GetCurrentProcess().Id);
 }
 static bool CoveredByForeground(Form surface,IntPtr foreground){if(foreground==IntPtr.Zero||foreground==surface.Handle)return false;IntPtr window=GetTopWindow(IntPtr.Zero);for(int count=0;window!=IntPtr.Zero&&count<512;count++,window=GetWindow(window,2)){if(window==surface.Handle)return false;if(window==foreground)return true;}return false;}
 // OSK may be topmost above an already-topmost fallback circle. Raise only the
 // click-through circle when OSK actually covers it; never activate either app.
 public static void PinOverOsk(Form surface,IntPtr osk){if(surface.IsDisposed||!surface.IsHandleCreated||!surface.Visible)return;if(IsBehindTarget(surface.Handle,osk))SetWindowPos(surface.Handle,new IntPtr(-1),0,0,0,0,PinFlags);}
 public static bool IsBehindTarget(IntPtr surface,IntPtr target){return OverlayZOrder.IsBehind(surface,target,WindowOrder());}
 static System.Collections.Generic.IEnumerable<IntPtr> WindowOrder(){IntPtr window=GetTopWindow(IntPtr.Zero);for(int count=0;window!=IntPtr.Zero&&count<512;count++,window=GetWindow(window,2))yield return window;}
 IntPtr observedForeground;
 [StructLayout(LayoutKind.Sequential)] struct ForegroundRect{public int Left,Top,Right,Bottom;public Rectangle Bounds{get{return Rectangle.FromLTRB(Left,Top,Right,Bottom);}}}
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out ForegroundRect bounds);
 Rectangle observedForegroundBounds;long displayRecoveryAt,recoveryAt;
 public void DisplayChanged(){displayRecoveryAt=Stopwatch.GetTimestamp()+Stopwatch.Frequency*2;}
 // Repeated HWND_TOPMOST calls can disturb exclusive fullscreen games even with
 // NOACTIVATE. Recover only a lost native style; never fight another window's Z-order.
 public static void PinIfNeeded(Form surface){if(surface.IsDisposed||surface.Disposing||!surface.IsHandleCreated||!surface.Visible)return;IntPtr window=surface.Handle;if((GetWindowLong(window,-20)&8)!=0)return;SetWindowPos(window,new IntPtr(-1),0,0,0,0,PinFlags);}
 const uint PinFlags=0x0001|0x0002|0x0010|0x0200; // NOSIZE | NOMOVE | NOACTIVATE | NOOWNERZORDER
 readonly Form host,pointerOverlay;readonly Func<bool> popupOpen;readonly Timer pinTimer=new Timer();bool disposed,queued;
 public ToolbarTopmostKeeper(Form toolbar,Func<bool> hasPopup,Form overlay=null){host=toolbar;pointerOverlay=overlay;popupOpen=hasPopup;pinTimer.Interval=750;pinTimer.Tick+=OnTimer;host.Shown+=OnChanged;host.VisibleChanged+=OnChanged;host.Deactivate+=OnChanged;host.Disposed+=OnDisposed;pinTimer.Start();}
 bool CanPin(){return !disposed && !host.IsDisposed && !host.Disposing && host.IsHandleCreated && host.Visible && host.Enabled && host.WindowState!=FormWindowState.Minimized;}
 public void Refresh(){if(!CanPin())return;IntPtr foreground=GetForegroundWindow();ForegroundRect rectangle=new ForegroundRect();bool hasBounds=foreground!=IntPtr.Zero&&GetWindowRect(foreground,out rectangle);if(!hasBounds)rectangle=new ForegroundRect();bool changed=foreground!=IntPtr.Zero&&(foreground!=observedForeground||(hasBounds&&rectangle.Bounds!=observedForegroundBounds));observedForeground=foreground;if(hasBounds)observedForegroundBounds=rectangle.Bounds;long now=Stopwatch.GetTimestamp();if(changed)recoveryAt=now+Stopwatch.Frequency*2;if(displayRecoveryAt>recoveryAt)recoveryAt=displayRecoveryAt;displayRecoveryAt=0;bool pending=recoveryAt!=0&&now<recoveryAt;bool recover=recoveryAt!=0&&!pending;if(recover)recoveryAt=0;if(!popupOpen()&&!pending){PinIfNeeded(host);if(recover&&hasBounds&&MayRaiseOverForeground(foreground,rectangle.Bounds)&&CoveredByForeground(host,foreground))SetWindowPos(host.Handle,new IntPtr(-1),0,0,0,0,PinFlags);}if(pointerOverlay!=null&&!pending)PinIfNeeded(pointerOverlay);}
 void OnTimer(object sender,EventArgs e){Refresh();}
 void OnChanged(object sender,EventArgs e){if(queued || !CanPin())return;queued=true;try{host.BeginInvoke(new MethodInvoker(delegate{queued=false;Refresh();}));}catch(InvalidOperationException){queued=false;}}
 void OnDisposed(object sender,EventArgs e){Dispose();}
 public void Dispose(){if(disposed)return;disposed=true;pinTimer.Stop();pinTimer.Tick-=OnTimer;pinTimer.Dispose();host.Shown-=OnChanged;host.VisibleChanged-=OnChanged;host.Deactivate-=OnChanged;host.Disposed-=OnDisposed;}
}

static class OverlayZOrder {
 public static bool IsBehind(IntPtr overlay,IntPtr target,System.Collections.Generic.IEnumerable<IntPtr> order){
  if(overlay==IntPtr.Zero||target==IntPtr.Zero||overlay==target)return false;
  foreach(var window in order){if(window==overlay)return false;if(window==target)return true;}
  return false;
 }
}









// Requires the existing System and System.Drawing imports. No Win32 calls here.
sealed class GamePointerSynchronizer {
 // MOVE | MOVE_NOCOALESCE | VIRTUALDESK | ABSOLUTE. No button or wheel flags.
 public const uint MoveInputFlags=0xE001;
 bool hasLastPosition;Point lastPosition;IntPtr lastWindow;long nextAttemptAt;

 // knownGame must mean a game configured to use its supported sys.mouse backend.
 public static bool ShouldSync(bool enabled,bool knownGame,IntPtr foregroundRoot,IntPtr pointerRoot,bool own,bool osk,bool physicalHeld,bool pulseRunning){
  return enabled&&knownGame&&foregroundRoot!=IntPtr.Zero&&foregroundRoot==pointerRoot&&!own&&!osk&&!physicalHeld&&!pulseRunning;
 }

 // Windows maps absolute coordinates to pixel cells using a 65536-wide domain.
 // Aim at the cell's centre so forwarding the same position does not move it
 // to an adjacent pixel. Origins may be negative on multi-monitor desktops.
 public static int NormalizePixel(int pixel,int origin,int extent){
  if(extent<=0)throw new ArgumentOutOfRangeException("extent");
  long relative=Math.Max(0L,Math.Min((long)extent-1,(long)pixel-origin));
  long value=((relative*2+1)*65536L)/(2L*extent);
  return (int)Math.Max(0L,Math.Min(65535L,value));
 }

 // Returns true only when a MOVE was sent successfully. The caller supplies
 // the normal SendInput binding; this class cannot send any mouse buttons.
 public bool TrySync(bool allowed,Point point,Rectangle virtualDesktop,IntPtr root,long now,Func<int,int,bool> send){
  bool inside=virtualDesktop.Width>0&&virtualDesktop.Height>0&&(long)point.X>=virtualDesktop.Left&&(long)point.X<(long)virtualDesktop.Left+virtualDesktop.Width&&(long)point.Y>=virtualDesktop.Top&&(long)point.Y<(long)virtualDesktop.Top+virtualDesktop.Height;
  if(!allowed||root==IntPtr.Zero||!inside){hasLastPosition=false;return false;}
  // Retain a failure cooldown even when eligibility briefly leaves/re-enters.
  if(now<nextAttemptAt)return false;
  if(hasLastPosition&&point==lastPosition&&root==lastWindow)return false;
  if(send==null)throw new ArgumentNullException("send");
  bool success;
  try{success=send(NormalizePixel(point.X,virtualDesktop.Left,virtualDesktop.Width),NormalizePixel(point.Y,virtualDesktop.Top,virtualDesktop.Height));}catch{success=false;}
  if(success){hasLastPosition=true;lastPosition=point;lastWindow=root;nextAttemptAt=0;}
  else{hasLastPosition=false;nextAttemptAt=now>long.MaxValue-250?long.MaxValue:now+250;}
  return success;
 }

 static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("Game pointer synchronization self-test: "+message);}
 public static void SelfTest(){
  var desktop=new Rectangle(-1920,-1080,3840,2160);
  foreach(var point in new[]{new Point(-1920,-1080),new Point(1919,1079),new Point(-1,-1),new Point(0,0),new Point(1100,550)}){
   int x=NormalizePixel(point.X,desktop.Left,desktop.Width),y=NormalizePixel(point.Y,desktop.Top,desktop.Height);
   Require(x>=0&&x<=65535&&y>=0&&y<=65535,"normalized range");
   Require(desktop.Left+(long)x*desktop.Width/65536==point.X&&desktop.Top+(long)y*desktop.Height/65536==point.Y,"exact pixel-centre inverse including negative coordinates and edges");
  }
  Require(NormalizePixel(7,7,1)==32768,"single-pixel centre");
  Require(NormalizePixel(0,0,65536)==0&&NormalizePixel(65535,0,65536)==65535,"full absolute-coordinate domain");
  Require(MoveInputFlags==(0x0001u|0x2000u|0x4000u|0x8000u),"movement-only flags");
  var a=new IntPtr(1);var b=new IntPtr(2);
  Require(ShouldSync(true,true,a,a,false,false,false,false),"eligible foreground game");
  Require(!ShouldSync(false,true,a,a,false,false,false,false)&&!ShouldSync(true,false,a,a,false,false,false,false),"power and known-game filters");
  Require(!ShouldSync(true,true,IntPtr.Zero,IntPtr.Zero,false,false,false,false)&&!ShouldSync(true,true,a,b,false,false,false,false),"nonzero matching roots");
  Require(!ShouldSync(true,true,a,a,true,false,false,false)&&!ShouldSync(true,true,a,a,false,true,false,false),"own toolbar and OSK exclusions");
  Require(!ShouldSync(true,true,a,a,false,false,true,false)&&!ShouldSync(true,true,a,a,false,false,false,true),"held-button and active finite-pulse exclusions");
  var moves=new System.Collections.Generic.List<Point>();Func<int,int,bool> sender=delegate(int x,int y){moves.Add(new Point(x,y));return true;};
  var sync=new GamePointerSynchronizer();var p=new Point(500,400);var q=new Point(501,400);
  Require(!sync.TrySync(false,p,desktop,a,0,sender)&&moves.Count==0,"ineligible state does not send");
  Require(sync.TrySync(true,p,desktop,a,0,sender)&&moves.Count==1,"first eligible position");
  Require(!sync.TrySync(true,p,desktop,a,20,sender)&&moves.Count==1,"duplicate suppression");
  Require(sync.TrySync(true,q,desktop,a,40,sender)&&moves.Count==2,"position change");
  Require(sync.TrySync(true,q,desktop,b,60,sender)&&moves.Count==3,"window change");
  Require(!sync.TrySync(false,q,desktop,b,80,sender)&&sync.TrySync(true,q,desktop,b,100,sender)&&moves.Count==4,"re-entry refreshes unchanged position");
  Require(!sync.TrySync(true,new Point(desktop.Right,0),desktop,b,120,sender)&&moves.Count==4,"outside-desktop point is never forwarded");
  int attempts=0;bool accept=false;Point latest=Point.Empty;var retry=new GamePointerSynchronizer();
  Func<int,int,bool> failing=delegate(int x,int y){attempts++;latest=new Point(x,y);return accept;};
  Require(!retry.TrySync(true,p,desktop,a,1000,failing)&&attempts==1,"initial failure");
  Require(!retry.TrySync(true,q,desktop,a,1100,failing)&&attempts==1,"failure cooldown despite motion");
  retry.TrySync(false,q,desktop,a,1200,failing);
  Require(!retry.TrySync(true,q,desktop,a,1249,failing)&&attempts==1,"failure cooldown survives brief re-entry");
  accept=true;Require(retry.TrySync(true,q,desktop,a,1250,failing)&&attempts==2,"retry after250 milliseconds");
  Require(latest==new Point(NormalizePixel(q.X,desktop.Left,desktop.Width),NormalizePixel(q.Y,desktop.Top,desktop.Height)),"retry uses current position, never stale failed coordinates");
  Require(!retry.TrySync(true,q,desktop,a,1270,failing)&&attempts==2,"successful retry restores duplicate suppression");
 }
}

// Pure relative-motion accumulator. Feed signed RELATIVE deltas, not absolute
// device coordinates. The caller filters its tagged synthetic packets first,
// consumes only in its supported game scope, and calls Reset outside that scope.
sealed class RelativeGameMotion {
 const long Limit=int.MaxValue;long netX,netY;
 static long Clamp(long value){return Math.Max(-Limit,Math.Min(Limit,value));}
 public void Add(int dx,int dy){netX=Clamp(netX+dx);netY=Clamp(netY+dy);}
 public void Reset(){netX=0;netY=0;}
 public bool Consume(int radius){
  long tolerance=Math.Max(0,radius);
  // Both components are bounded by int.MaxValue, so even the sum of their
  // squares fits in Int64. Distance is net displacement, never path length.
  if(netX*netX+netY*netY<=tolerance*tolerance)return false;
  Reset();return true;
 }
 static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("Relative game motion self-test: "+message);}
 public static void SelfTest(){
  var motion=new RelativeGameMotion();
  for(int index=0;index<200;index++){
   motion.Add(3,-2);Require(!motion.Consume(15),"small displacement must not rearm");
   motion.Add(-3,2);Require(!motion.Consume(15),"back-and-forth jitter must cancel rather than accumulate path length");
  }
  motion.Add(15,0);Require(!motion.Consume(15),"exact tolerance boundary");
  motion.Add(1,0);Require(motion.Consume(15)&&!motion.Consume(15),"threshold crossing consumes once and clears net displacement");
  motion.Add(9,-12);Require(!motion.Consume(15),"diagonal tolerance boundary");
  motion.Add(1,0);Require(motion.Consume(15),"diagonal distance beyond tolerance");
  motion.Add(-16,0);Require(motion.Consume(15),"negative direction movement");
  motion.Add(14,0);uint ownTag=0x4F444D53;
  Action<int,int,uint> fakeCaller=delegate(int dx,int dy,uint tag){if(tag!=ownTag)motion.Add(dx,dy);};
  fakeCaller(int.MaxValue,int.MinValue,ownTag);Require(!motion.Consume(15),"caller filters its tagged synthetic moves without clearing real motion");
  fakeCaller(2,0,0);Require(motion.Consume(15),"real motion continues across ignored synthetic packets");
  motion.Add(100,100);motion.Reset();Require(!motion.Consume(15),"explicit reset discards outside-game or stale movement");
  motion.Add(16,0);Require(motion.Consume(15),"eligible game consumes genuine movement");
  for(int index=0;index<1000;index++)motion.Add(int.MaxValue,0);
  Require(!motion.Consume(int.MaxValue),"positive saturation does not overflow");
  motion.Add(0,1);Require(motion.Consume(int.MaxValue),"squared distance remains safe at accumulator limit");
  motion.Add(int.MinValue,int.MinValue);Require(motion.Consume(int.MaxValue),"negative saturation and two-axis distance remain safe");
 }
}

// Append this class to DwellClicker.cs; it needs the existing System.Drawing reference.
// Main must FIRST do: if (SystemCursorRing.TryRunWatchdog(args)) return;
// Call Show only while ON over Windows OSK or a foreground supported game. The standard visible cursor guard remains mandatory.
// Call Restore on OSK leave/OFF; Dispose in the application's finally/FormClosed cleanup.
// This changes only the in-memory OCR_NORMAL cursor, not the saved cursor scheme.
internal sealed class SystemCursorRing : System.IDisposable
{
    public static void SelfTest(){
        OskCursorPresentation.SelfTest();
        OskCursorAnimation.PrivateLoadSelfTest();
        using(var value=new SystemCursorRing()){
            if(OpenDwellRuntime.IsStoreBuild && (value.guard!=null || value.watchdog!=null || value.owns || value.modified ||
                value.original!=System.IntPtr.Zero || value.watchdogStarted!=0))
                throw new System.InvalidOperationException("Store cursor preparation must not acquire a global cursor lease or recovery process.");
            foreach(int radius in new[]{15,40}){
                System.IntPtr animation=value.CreateAnimation(1,System.Drawing.Color.FromArgb(74,232,125),radius,2300);
                if(animation==System.IntPtr.Zero)throw new System.InvalidOperationException("OSK countdown animation failed to load.");
                try{Native.ICONINFO info;if(!Native.GetIconInfo(animation,out info))throw new System.InvalidOperationException("OSK countdown animation metadata failed.");try{int center=radius<=24?32:64;if(info.fIcon||info.xHotspot!=center||info.yHotspot!=center)throw new System.InvalidOperationException("Animated OSK hotspot moved.");}finally{if(info.hbmColor!=System.IntPtr.Zero)Native.DeleteObject(info.hbmColor);if(info.hbmMask!=System.IntPtr.Zero)Native.DeleteObject(info.hbmMask);}}finally{Native.DestroyCursor(animation);}
            }
            foreach(int radius in new[]{15,40})foreach(int percent in new[]{0,50,100}){
                System.IntPtr cursor=value.CreateFrame(percent,System.Drawing.Color.FromArgb(74,232,125),radius);
                if(cursor==System.IntPtr.Zero)throw new System.InvalidOperationException("Private OSK cursor rendering failed.");
                try{Native.ICONINFO info;if(!Native.GetIconInfo(cursor,out info))throw new System.InvalidOperationException("Private OSK cursor metadata failed.");try{int center=radius<=24?32:64;if(info.fIcon||info.xHotspot!=center||info.yHotspot!=center)throw new System.InvalidOperationException("OSK ring hotspot must stay at the pointer position.");}finally{if(info.hbmColor!=System.IntPtr.Zero)Native.DeleteObject(info.hbmColor);if(info.hbmMask!=System.IntPtr.Zero)Native.DeleteObject(info.hbmMask);}}
                finally{Native.DestroyCursor(cursor);}
            }
            var other=Owner.Current(System.Guid.NewGuid().ToString("N"));if(value.identity.EqualsOwner(other)||!value.identity.EqualsOwner(value.identity))throw new System.InvalidOperationException("Cursor recovery ownership guard failed.");
        }
    }
    const uint NormalCursor = 32512, ImageCursor = 2, ReloadCursors = 0x0057;
    readonly object sync = new object();
    readonly Owner identity;
    readonly Paths paths;
    readonly System.Threading.Mutex guard;
    readonly System.EventHandler exitHandler;
    readonly System.UnhandledExceptionEventHandler errorHandler;
    System.Diagnostics.Process watchdog;
    System.IntPtr original;
    System.Drawing.Bitmap arrow;
    int arrowHotX, arrowHotY;
    int lastPercent = -1, lastColor, lastRadius;
    bool modified, owns, disposed, failed;
    long watchdogStarted;
    readonly OskCursorPresentation oskPresentation=new OskCursorPresentation();
    readonly System.Diagnostics.Stopwatch presentationClock=System.Diagnostics.Stopwatch.StartNew();
    bool oskScope;
    int oskDwellMs;
    public string DiagnosticState {get{lock(sync){return "failed:"+failed+",owned:"+owns+",installed:"+modified+",watchdog:"+(watchdog!=null);}}}

    public SystemCursorRing()
    {
        identity = Owner.Current(System.Guid.NewGuid().ToString("N"));
        paths = new Paths();
        guard = OpenDwellRuntime.NativeCursorEnabled ? new System.Threading.Mutex(false, paths.MutexName) : null;
        exitHandler = delegate { try { Dispose(); } catch { } };
        errorHandler = delegate { try { Restore(); } catch { } };
        System.AppDomain.CurrentDomain.ProcessExit += exitHandler;
        System.AppDomain.CurrentDomain.UnhandledException += errorHandler;
    }

    public bool Show(int percent, System.Drawing.Color color, int radius, bool overOsk=false, int dwellMs=0)
    {
        // Store recovery/lease sharing needs packaged validation before any global cursor change.
        // The normal caller falls back to the existing click-through progress overlay.
        if (!OpenDwellRuntime.NativeCursorEnabled) return false;
        lock (sync)
        {
            if (disposed || failed) return false;
            percent = System.Math.Max(0, System.Math.Min(100, percent));
            radius = System.Math.Max(8, System.Math.Min(52, radius));
            color = System.Drawing.Color.FromArgb(255, color.R, color.G, color.B);
            try
            {
                if(oskScope!=overOsk){RestoreCore();oskPresentation.Reset();oskScope=overOsk;}
                if(overOsk)oskDwellMs=System.Math.Max(250,System.Math.Min(5000,dwellMs));
                var currentCursor=new Native.CURSORINFO();currentCursor.cbSize=System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.CURSORINFO));
                bool ordinary=Native.GetCursorInfo(ref currentCursor)&&(currentCursor.flags&1)!=0&&currentCursor.hCursor!=System.IntPtr.Zero&&currentCursor.hCursor==Native.LoadCursor(System.IntPtr.Zero,new System.IntPtr(NormalCursor));
                if(overOsk){
                    // A brief OSK cursor handoff must not alternate between native and overlay.
                    // Pending keeps the existing image, but NEVER writes a hidden/private cursor.
                    int decision=oskPresentation.Observe(ordinary,presentationClock.ElapsedMilliseconds,false);
                    if(decision<0){RestoreCore();return false;}
                    if(decision==0){if(owns&&(!WatchdogReady()||!identity.EqualsOwner(ReadOwner(paths.OwnerFile)))){oskPresentation.Disable();RestoreCore();return false;}return oskPresentation.CanRetain(owns,modified);}
                }else if(!ordinary){RestoreCore();return false;}
                if (!EnsureWatchdog()){if(overOsk&&failed)oskPresentation.Disable();return false;}
                if (!Claim()){if(overOsk)oskPresentation.Disable();return false;}
                if (overOsk?!oskPresentation.NeedsInstall(percent,color.ToArgb(),radius,oskDwellMs):lastPercent == percent && lastColor == color.ToArgb() && lastRadius == radius){if(overOsk)oskPresentation.Observe(true,presentationClock.ElapsedMilliseconds);return true;}

                System.IntPtr cursor = overOsk&&percent>0?CreateAnimation(percent,color,radius,oskDwellMs):CreateFrame(percent, color, radius);
                if (cursor == System.IntPtr.Zero) { RestoreCore(); failed = true; return false; }
                bool entered = false;
                try
                {
                    entered = Enter(guard, 0);
                    // Keep the valid frame during a brief recovery-lock contention.
                    // Switching to the side overlay here would flash the circle.
                    if (!entered)
                        return owns && modified && WatchdogReady() && identity.EqualsOwner(ReadOwner(paths.OwnerFile));
                    if (!identity.EqualsOwner(ReadOwner(paths.OwnerFile)) || !WatchdogReady())
                        return false;
                    // Building an ANI can take longer than a timer tick. Re-check the cursor
                    // immediately before transfer; never write over a private/hidden handoff.
                    if(overOsk){currentCursor.cbSize=System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.CURSORINFO));if(!Native.GetCursorInfo(ref currentCursor)||(currentCursor.flags&1)==0||currentCursor.hCursor==System.IntPtr.Zero||currentCursor.hCursor!=Native.LoadCursor(System.IntPtr.Zero,new System.IntPtr(NormalCursor))){if(oskPresentation.Observe(false,presentationClock.ElapsedMilliseconds)<0){RestoreCore();return false;}return true;}oskPresentation.Observe(true,presentationClock.ElapsedMilliseconds);}
                    // SetSystemCursor destroys/consumes this PRIVATE handle. Never pass original,
                    // LoadCursor's shared handle, or a handle that will be reused on the next frame.
                    System.IntPtr transferred = cursor;
                    cursor = System.IntPtr.Zero;
                    if (!Native.SetSystemCursor(transferred, NormalCursor))
                    {
                        failed = true;
                        return false;
                    }
                    modified = true;
                    lastPercent = percent; lastColor = color.ToArgb(); lastRadius = radius;
                    if(overOsk)oskPresentation.Installed(percent,color.ToArgb(),radius,oskDwellMs);
                    return true;
                }
                finally
                {
                    if (cursor != System.IntPtr.Zero) Native.DestroyCursor(cursor);
                    if (entered) guard.ReleaseMutex();
                    if (failed) RestoreCore();
                }
            }
            catch
            {
                failed = true;
                RestoreCore();
                return false;
            }
        }
    }

    public void ClearProgress(){lock(sync){oskPresentation.NewCountdown();if(!disposed&&owns&&modified&&lastPercent>0)Show(0,System.Drawing.Color.FromArgb(lastColor),lastRadius,oskScope,oskDwellMs);}}
    public void YieldToOverlay(){lock(sync){if(!disposed)RestoreCore();}}
    public void Restore()
    {
        lock (sync) { if (!disposed){RestoreCore();oskPresentation.Reset();oskScope=false;} }
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (disposed) return;
            RestoreCore();
            disposed = true;
            // A failed immediate restore leaves its owner record intact. The child processes
            // the restore request under the guard BEFORE honoring this stop request.
            if(watchdog!=null)try { WriteSmall(paths.Stop(identity.Token), identity.Token); } catch { }
            FreeOriginal();
            if (watchdog != null) { watchdog.Dispose(); watchdog = null; }
            if (guard != null) guard.Close();
            System.AppDomain.CurrentDomain.ProcessExit -= exitHandler;
            System.AppDomain.CurrentDomain.UnhandledException -= errorHandler;
        }
    }

    bool Claim()
    {
        if (owns) return true;
        bool entered = false;
        try
        {
            entered = Enter(guard, 0);
            if (!entered) return false;
            System.IO.Directory.CreateDirectory(paths.Directory);
            Owner previous = ReadOwner(paths.OwnerFile);
            if (System.IO.File.Exists(paths.OwnerFile) && previous == null) return false;
            if (previous != null)
            {
                // Never steal from an alive or inaccessible process. PID reuse is checked
                // against start ticks, session and executable, not PID alone.
                if (ParentState(previous) != 0) return false;
                if (!Native.SystemParametersInfo(ReloadCursors, 0, System.IntPtr.Zero, 0)) return false;
                DeleteOwnedFiles(paths, previous, true);
            }
            original = Native.CopyImage(Native.LoadCursor(System.IntPtr.Zero, new System.IntPtr(NormalCursor)),
                                        ImageCursor, 0, 0, 0); // flags0 ALWAYS creates a private copy
            if (original == System.IntPtr.Zero) return false;
            CaptureArrow();
            WriteOwner(paths.OwnerFile, identity);
            owns = true; modified = false; lastPercent = -1;
            return true;
        }
        catch { FreeOriginal(); return false; }
        finally { if (entered) guard.ReleaseMutex(); }
    }

    bool EnsureWatchdog()
    {
        if (watchdog == null)
        {
            System.IO.Directory.CreateDirectory(paths.Directory);
            DeleteQuiet(paths.Ready(identity.Token));
            DeleteQuiet(paths.Stop(identity.Token));
            DeleteQuiet(paths.Restore(identity.Token));
            var start = WatchdogStartInfo(identity.Executable,identity.Pid,identity.StartTicks,identity.Token);
            watchdog = System.Diagnostics.Process.Start(start);
            watchdogStarted = System.DateTime.UtcNow.Ticks;
        }
        if (watchdog == null || watchdog.HasExited ||
            (!WatchdogReady() && System.DateTime.UtcNow.Ticks - watchdogStarted > System.TimeSpan.TicksPerSecond * 10))
        {
            failed = true; RestoreCore(); return false;
        }
        // Asynchronous handshake: no sleeps/WaitForExit on the GUI thread. No system cursor
        // mutation is allowed until this child has validated the parent and published ready.
        return WatchdogReady();
    }

    // Shell activation preserves the signed accessibility executable's UIAccess
    // launch policy, including asInvoker. No runas verb or extra elevation.
    internal static System.Diagnostics.ProcessStartInfo WatchdogStartInfo(string executable,int pid,long ticks,string token)
    {
        return new System.Diagnostics.ProcessStartInfo(executable,
            "--cursor-watchdog " + pid.ToString(System.Globalization.CultureInfo.InvariantCulture) +
            " " + ticks.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + token)
        {UseShellExecute=true,Verb="open",WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden,WorkingDirectory=System.IO.Path.GetDirectoryName(executable)};
    }

    bool WatchdogReady()
    {
        if (watchdog == null || watchdog.HasExited) return false;
        try
        {
            string expected = identity.Token + "|" + watchdog.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                "|" + watchdog.StartTime.ToUniversalTime().Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return ReadSmall(paths.Ready(identity.Token)) == expected;
        }
        catch { return false; }
    }

    void RestoreCore()
    {
        if (!owns) return;
        bool entered = false, restored = false;
        try
        {
            entered = Enter(guard, 250);
            if (!entered) return;
            if (!identity.EqualsOwner(ReadOwner(paths.OwnerFile)))
            {
                // A newer owner has the cursor now: this instance MUST NOT restore over it.
                restored = true;
                return;
            }
            restored = !modified;
            if (modified && original != System.IntPtr.Zero)
            {
                System.IntPtr clone = Native.CopyImage(original, ImageCursor, 0, 0, 0);
                if (clone != System.IntPtr.Zero) restored = Native.SetSystemCursor(clone, NormalCursor);
            }
            if (!restored) restored = Native.SystemParametersInfo(ReloadCursors, 0, System.IntPtr.Zero, 0);
            if (restored) DeleteOwnedFiles(paths, identity, false);
        }
        catch { }
        finally
        {
            if (entered) guard.ReleaseMutex();
            if (!restored)
            {
                // Bounded GUI cleanup. A ready child retries scheme restoration under the
                // same ownership guard, even when the parent is alive but disposing.
                try { WriteSmall(paths.Restore(identity.Token), identity.Token); } catch { }
            }
            owns = false; modified = false; lastPercent = -1;
            oskPresentation.ForgetFrame();
            FreeOriginal();
        }
    }

    void CaptureArrow()
    {
        Native.ICONINFO info;
        if (!Native.GetIconInfo(original, out info)) return;
        try
        {
            Native.BITMAP dimensions;
            System.IntPtr source = info.hbmColor != System.IntPtr.Zero ? info.hbmColor : info.hbmMask;
            if (Native.GetObject(source, System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.BITMAP)), out dimensions) == 0)
                return;
            int width = dimensions.bmWidth;
            int height = info.hbmColor != System.IntPtr.Zero ? dimensions.bmHeight : dimensions.bmHeight / 2;
            if (width <= 0 || height <= 0 || width > 512 || height > 512) return;
            arrowHotX = (int)info.xHotspot; arrowHotY = (int)info.yHotspot;
            // Two mattes recover alpha even for old monochrome cursors whose GDI drawing
            // does not write an alpha channel. The native handle remains privately owned.
            using (var black = DrawOnMatte(original, width, height, System.Drawing.Color.Black))
            using (var white = DrawOnMatte(original, width, height, System.Drawing.Color.White))
            {
                if (black == null || white == null) return;
                arrow = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
                {
                    var b = black.GetPixel(x, y); var w = white.GetPixel(x, y);
                    int alpha = 255 - Clamp((w.R - b.R + w.G - b.G + w.B - b.B) / 3);
                    if (alpha != 0) arrow.SetPixel(x, y, System.Drawing.Color.FromArgb(alpha,
                        Clamp(b.R * 255 / alpha), Clamp(b.G * 255 / alpha), Clamp(b.B * 255 / alpha)));
                }
            }
        }
        finally
        {
            if (info.hbmColor != System.IntPtr.Zero) Native.DeleteObject(info.hbmColor);
            if (info.hbmMask != System.IntPtr.Zero) Native.DeleteObject(info.hbmMask);
        }
    }

    static int Clamp(int value) { return System.Math.Max(0, System.Math.Min(255, value)); }

    static System.Drawing.Bitmap DrawOnMatte(System.IntPtr cursor, int width, int height, System.Drawing.Color matte)
    {
        var image = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        bool drawn;
        try
        {
            using (var g = System.Drawing.Graphics.FromImage(image))
            {
                g.Clear(matte);
                System.IntPtr dc = g.GetHdc();
                try { drawn = Native.DrawIconEx(dc, 0, 0, cursor, width, height, 0, System.IntPtr.Zero, 3); }
                finally { g.ReleaseHdc(dc); }
            }
            if (!drawn) { image.Dispose(); return null; }
            return image;
        }
        catch { image.Dispose(); throw; }
    }

    System.Drawing.Bitmap RenderFrame(int percent, System.Drawing.Color color, int radius)
    {
        int side = radius <= 24 ? 64 : 128;
        int center = side / 2;
        var image = new System.Drawing.Bitmap(side, side, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try {
            using (var g = System.Drawing.Graphics.FromImage(image))
            {
                g.Clear(System.Drawing.Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                if (arrow != null)
                {
                    // Keep the user's arrow, scaled down only if it cannot fit around the
                    // central hotspot in the64/128 canvas. Never change pointer coordinates.
                    float extent = System.Math.Max(System.Math.Max(arrowHotX, arrow.Width - arrowHotX),
                                                   System.Math.Max(arrowHotY, arrow.Height - arrowHotY));
                    float scale = System.Math.Min(1f, (center - 1f) / System.Math.Max(1f, extent));
                    g.DrawImage(arrow, new System.Drawing.RectangleF(center - arrowHotX * scale,
                        center - arrowHotY * scale, arrow.Width * scale, arrow.Height * scale));
                }
                else
                {
                    // No usable original pixels: a small contrasting arrow preserves the
                    // hotspot location and still leaves the ring center clear enough to aim.
                    var points = new[] { new System.Drawing.Point(center, center), new System.Drawing.Point(center, center + 15),
                        new System.Drawing.Point(center + 4, center + 11), new System.Drawing.Point(center + 8, center + 18),
                        new System.Drawing.Point(center + 12, center + 16), new System.Drawing.Point(center + 8, center + 9),
                        new System.Drawing.Point(center + 15, center + 9) };
                    using (var fill = new System.Drawing.SolidBrush(System.Drawing.Color.White)) g.FillPolygon(fill, points);
                    using (var edge = new System.Drawing.Pen(System.Drawing.Color.Black, 1.5f)) g.DrawPolygon(edge, points);
                }
                // Ring last: the arrow tail must not hide a section of the progress arc.
                // The center/hotspot (and therefore the arrow tip) stays unobstructed.
                var circle = new System.Drawing.RectangleF(center - radius, center - radius, radius * 2, radius * 2);
                if (percent > 0) using (var progress = new System.Drawing.Pen(color, 5)) g.DrawArc(progress, circle, -90, percent * 3.6f);
            }
        return image;
        }catch{image.Dispose();throw;}
    }

    System.IntPtr CreateAnimation(int percent,System.Drawing.Color color,int radius,int dwellMs)
    {
        // Windows advances native ANI frames itself. Do not replace OCR_NORMAL on every tick.
        int remaining=System.Math.Max(17,(int)System.Math.Round(dwellMs*(100-percent)/100.0));
        int count=System.Math.Max(1,System.Math.Min(60,(remaining*60+500)/1000));
        int center=radius<=24?32:64;
        var frames=new System.Collections.Generic.List<byte[]>();
        for(int frame=0;frame<count;frame++){
            int progress=count==1?percent:percent+(100-percent)*frame/(count-1);
            using(var image=RenderFrame(progress,color,radius))frames.Add(OskCursorAnimation.Cursor(image,center,center));
        }
        using(var idle=RenderFrame(0,color,radius))frames.Add(OskCursorAnimation.Cursor(idle,center,center));
        return OskCursorAnimation.Load(OskCursorAnimation.Create(frames,remaining));
    }

    System.IntPtr CreateFrame(int percent, System.Drawing.Color color, int radius)
    {
        int side=radius<=24?64:128,center=side/2;
        using(var image=RenderFrame(percent,color,radius))
        {
            System.IntPtr pixels, dib = System.IntPtr.Zero, mask = System.IntPtr.Zero;
            try
            {
                var bitmapInfo = new Native.BITMAPINFO();
                bitmapInfo.bmiHeader.biSize = 40; bitmapInfo.bmiHeader.biWidth = side;
                bitmapInfo.bmiHeader.biHeight = -side; bitmapInfo.bmiHeader.biPlanes = 1;
                bitmapInfo.bmiHeader.biBitCount = 32;
                dib = Native.CreateDIBSection(System.IntPtr.Zero, ref bitmapInfo, 0, out pixels, System.IntPtr.Zero, 0);
                if (dib == System.IntPtr.Zero || pixels == System.IntPtr.Zero) return System.IntPtr.Zero;
                var data = image.LockBits(new System.Drawing.Rectangle(0, 0, side, side),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                byte[] row = new byte[side * 4];
                try
                {
                    for (int y = 0; y < side; y++)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(System.IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                        System.Runtime.InteropServices.Marshal.Copy(row, 0, System.IntPtr.Add(pixels, y * row.Length), row.Length);
                    }
                }
                finally { image.UnlockBits(data); }
                //32-bit alpha cursors use the ARGB surface; the required monochrome mask is
                // zero-filled and is not borrowed from GetIconInfo or a selected DC.
                mask = Native.CreateBitmap(side, side, 1, 1, new byte[((side + 15) / 16) * 2 * side]);
                if (mask == System.IntPtr.Zero) return System.IntPtr.Zero;
                var iconInfo = new Native.ICONINFO();
                iconInfo.fIcon = false; iconInfo.xHotspot = (uint)center; iconInfo.yHotspot = (uint)center;
                iconInfo.hbmMask = mask; iconInfo.hbmColor = dib;
                return Native.CreateIconIndirect(ref iconInfo); // copies both bitmaps
            }
            finally
            {
                if (mask != System.IntPtr.Zero) Native.DeleteObject(mask);
                if (dib != System.IntPtr.Zero) Native.DeleteObject(dib);
            }
        }
    }

    void FreeOriginal()
    {
        if (arrow != null) { arrow.Dispose(); arrow = null; }
        if (original != System.IntPtr.Zero) { Native.DestroyCursor(original); original = System.IntPtr.Zero; }
    }

    // Must run before GUI setup and the normal application single-instance mutex.
    // Invalid watchdog arguments are swallowed as watchdog-mode failures; never launch GUI.
    public static bool TryRunWatchdog(string[] args)
    {
        if (args == null || args.Length == 0 || args[0] != "--cursor-watchdog") return false;
        if (!OpenDwellRuntime.NativeCursorEnabled) return true;
        try
        {
            int pid; long ticks; System.Guid token;
            if (args.Length != 4 || !int.TryParse(args[1], out pid) || pid <= 0 ||
                !long.TryParse(args[2], out ticks) || ticks <= 0 || !System.Guid.TryParseExact(args[3], "N", out token)) return true;
            var current = Owner.Current(args[3]);
            var expected = new Owner { Token = args[3], Pid = pid, StartTicks = ticks,
                Session = current.Session, Executable = current.Executable };
            var watchPaths = new Paths();
            using (var watchGuard = new System.Threading.Mutex(false, watchPaths.MutexName))
            {
                bool entered = false;
                System.Diagnostics.Process parent = null;
                try
                {
                    parent = System.Diagnostics.Process.GetProcessById(pid);
                    if (!MatchesProcess(expected, parent)) return true;
                    entered = Enter(watchGuard, 2000);
                    if (!entered) return true;
                    // Readiness validates the exact parent independently of a cursor lease.
                    // This permits preparation before ANY global cursor mutation, including
                    // stale-owner scheme recovery. Native resets below always compare owner.
                    WriteSmall(watchPaths.Ready(expected.Token), expected.Token + "|" + current.Pid.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                        "|" + current.StartTicks.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    watchGuard.ReleaseMutex(); entered = false;

                    while (!parent.WaitForExit(250))
                    {
                        bool requested = ReadSmall(watchPaths.Restore(expected.Token)) == expected.Token;
                        bool stop = ReadSmall(watchPaths.Stop(expected.Token)) == expected.Token;
                        if (!requested && !stop) continue;
                        entered = Enter(watchGuard, 1000);
                        if (!entered) continue;
                        try
                        {
                            Owner owner = ReadOwner(watchPaths.OwnerFile);
                            if (expected.EqualsOwner(owner))
                            {
                                if (!Native.SystemParametersInfo(ReloadCursors, 0, System.IntPtr.Zero, 0)) continue;
                                DeleteOwnedFiles(watchPaths, expected, false);
                            }
                            DeleteQuiet(watchPaths.Restore(expected.Token));
                            if (stop) return true;
                        }
                        finally { watchGuard.ReleaseMutex(); entered = false; }
                    }
                    // Crash recovery reloads the EXISTING user scheme, with flags0 (no
                    // SPIF_UPDATEINIFILE/registry writes). Guard+token prevents an old child
                    // from resetting a newer application's cursor.
                    entered = Enter(watchGuard, 2000);
                    if (entered && expected.EqualsOwner(ReadOwner(watchPaths.OwnerFile)))
                    {
                        if (Native.SystemParametersInfo(ReloadCursors, 0, System.IntPtr.Zero, 0))
                            DeleteOwnedFiles(watchPaths, expected, false);
                    }
                }
                finally
                {
                    if (entered) watchGuard.ReleaseMutex();
                    if (parent != null) parent.Dispose();
                    DeleteQuiet(watchPaths.Ready(expected.Token));
                    DeleteQuiet(watchPaths.Stop(expected.Token));
                    // Do not remove an unfulfilled restore request or owner record.
                }
            }
        }
        catch { }
        return true;
    }

    static bool Enter(System.Threading.Mutex mutex, int milliseconds)
    {
        try { return mutex.WaitOne(milliseconds); }
        catch (System.Threading.AbandonedMutexException) { return true; }
    }

    //0 = proven exited/PID reused,1 = exact alive parent,-1 = unknown: fail closed.
    static int ParentState(Owner owner)
    {
        try
        {
            using (var process = System.Diagnostics.Process.GetProcessById(owner.Pid))
            {
                if (process.HasExited || process.StartTime.ToUniversalTime().Ticks != owner.StartTicks) return 0;
                return MatchesProcess(owner, process) ? 1 : -1;
            }
        }
        catch (System.ArgumentException) { return 0; }
        catch { return -1; }
    }

    static bool MatchesProcess(Owner owner, System.Diagnostics.Process process)
    {
        return !process.HasExited && process.StartTime.ToUniversalTime().Ticks == owner.StartTicks &&
            process.SessionId == owner.Session && System.String.Equals(
                System.IO.Path.GetFullPath(process.MainModule.FileName), owner.Executable, System.StringComparison.OrdinalIgnoreCase);
    }

    sealed class Paths
    {
        public readonly string Directory, OwnerFile, MutexName;
        public Paths()
        {
            // System cursor state and Local named mutexes are session scoped. Keep the
            // state files in the same scope so a second logon cannot race this session.
            int session;
            using (var process = System.Diagnostics.Process.GetCurrentProcess()) session = process.SessionId;
            Directory = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                "OpenDwell", "CursorRing", "Session-" + session.ToString(System.Globalization.CultureInfo.InvariantCulture));
            OwnerFile = System.IO.Path.Combine(Directory, "owner.txt");
            MutexName = "Local\\OpenDwell.CursorRing." + System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
        }
        public string Ready(string token) { return System.IO.Path.Combine(Directory, "ready-" + token + ".txt"); }
        public string Restore(string token) { return System.IO.Path.Combine(Directory, "restore-" + token + ".txt"); }
        public string Stop(string token) { return System.IO.Path.Combine(Directory, "stop-" + token + ".txt"); }
    }

    sealed class Owner
    {
        public string Token, Executable;
        public int Pid, Session;
        public long StartTicks;
        public static Owner Current(string token)
        {
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
                return new Owner { Token = token, Pid = process.Id, StartTicks = process.StartTime.ToUniversalTime().Ticks,
                    Session = process.SessionId, Executable = System.IO.Path.GetFullPath(process.MainModule.FileName) };
        }
        public bool EqualsOwner(Owner other)
        {
            return other != null && Token == other.Token && Pid == other.Pid && StartTicks == other.StartTicks &&
                Session == other.Session && System.String.Equals(Executable, other.Executable, System.StringComparison.OrdinalIgnoreCase);
        }
    }

    static Owner ReadOwner(string file)
    {
        try
        {
            string text = ReadSmall(file);
            if (text == null) return null;
            string[] parts = text.Split('|'); int pid, session; long ticks; System.Guid token;
            if (parts.Length != 5 || !System.Guid.TryParseExact(parts[0], "N", out token) ||
                !int.TryParse(parts[1], out pid) || pid <= 0 || !long.TryParse(parts[2], out ticks) || ticks <= 0 ||
                !int.TryParse(parts[3], out session) || session < 0) return null;
            string exe = System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(parts[4]));
            if (!System.IO.Path.IsPathRooted(exe)) return null;
            return new Owner { Token = parts[0], Pid = pid, StartTicks = ticks, Session = session,
                Executable = System.IO.Path.GetFullPath(exe) };
        }
        catch { return null; }
    }

    static void WriteOwner(string file, Owner owner)
    {
        string value = owner.Token + "|" + owner.Pid.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
            owner.StartTicks.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
            owner.Session.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
            System.Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(owner.Executable));
        WriteSmall(file, value);
    }

    static string ReadSmall(string file)
    {
        try
        {
            if (!System.IO.File.Exists(file) || new System.IO.FileInfo(file).Length > 4096) return null;
            return System.IO.File.ReadAllText(file);
        }
        catch { return null; }
    }

    static void WriteSmall(string file, string value)
    {
        string temporary = file + "." + System.Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            System.IO.File.WriteAllText(temporary, value, System.Text.Encoding.UTF8);
            if (System.IO.File.Exists(file)) System.IO.File.Replace(temporary, file, null);
            else System.IO.File.Move(temporary, file);
        }
        finally { DeleteQuiet(temporary); }
    }

    static void DeleteOwnedFiles(Paths paths, Owner owner, bool includeReady)
    {
        // Caller holds guard and already compared the full owner identity.
        System.IO.File.Delete(paths.OwnerFile);
        DeleteQuiet(paths.Restore(owner.Token));
        if (includeReady) { DeleteQuiet(paths.Ready(owner.Token)); DeleteQuiet(paths.Stop(owner.Token)); }
    }
    static void DeleteQuiet(string file) { try { System.IO.File.Delete(file); } catch { } }

    static class Native
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]internal struct CURSORINFO {public int cbSize,flags;public System.IntPtr hCursor;public System.Drawing.Point ptScreenPos;}
        [System.Runtime.InteropServices.DllImport("user32.dll")] [return:System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]internal static extern bool GetCursorInfo(ref CURSORINFO info);
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        internal struct ICONINFO
        {
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] public bool fIcon;
            public uint xHotspot, yHotspot;
            public System.IntPtr hbmMask, hbmColor;
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        internal struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public System.IntPtr bmBits; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        internal struct BITMAPINFOHEADER
        {
            public uint biSize; public int biWidth, biHeight; public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage; public int biXPelsPerMeter, biYPelsPerMeter; public uint biClrUsed, biClrImportant;
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        internal struct BITMAPINFO { public BITMAPINFOHEADER bmiHeader; public uint color0; }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] internal static extern System.IntPtr LoadCursor(System.IntPtr instance, System.IntPtr name);
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)] internal static extern System.IntPtr CopyImage(System.IntPtr image, uint type, int width, int height, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)] [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal static extern bool SetSystemCursor(System.IntPtr cursor, uint id);
        [System.Runtime.InteropServices.DllImport("user32.dll")] [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal static extern bool DestroyCursor(System.IntPtr cursor);
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)] [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal static extern bool GetIconInfo(System.IntPtr cursor, out ICONINFO info);
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)] internal static extern System.IntPtr CreateIconIndirect(ref ICONINFO info);
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)] [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal static extern bool DrawIconEx(System.IntPtr dc, int x, int y, System.IntPtr icon, int width, int height, uint step, System.IntPtr brush, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)] [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal static extern bool SystemParametersInfo(uint action, uint parameter, System.IntPtr value, uint flags);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] internal static extern int GetObject(System.IntPtr bitmap, int size, out BITMAP value);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal static extern bool DeleteObject(System.IntPtr value);
        [System.Runtime.InteropServices.DllImport("gdi32.dll", SetLastError = true)] internal static extern System.IntPtr CreateDIBSection(System.IntPtr dc, ref BITMAPINFO info, uint usage, out System.IntPtr bits, System.IntPtr section, uint offset);
        [System.Runtime.InteropServices.DllImport("gdi32.dll", SetLastError = true)] internal static extern System.IntPtr CreateBitmap(int width, int height, uint planes, uint bitsPerPixel, byte[] bits);
    }
}

// OSK has brief native cursor handoffs. Keep one presentation for the visit,
// and let the Windows ANI scheduler draw each countdown without repeated swaps.
internal static class OpenDwellCommandLine
{
    public static bool IsUtility(string[] args)
    {
        if(args==null||args.Length==0)return false;
        if(args.Length==1&&args[0]=="--self-test")return true;
        if(args.Length<2||string.IsNullOrWhiteSpace(args[1]))return false;
        if(args.Length==3)return args[0]=="--preview-circle"&&args[2]=="--game-pointer";
        if(args.Length!=2)return false;
        foreach(string command in new[]{"--preview","--preview-light","--preview-settings-light","--preview-settings","--preview-games","--preview-active","--preview-horizontal","--preview-circle","--preview-locked"})
            if(args[0]==command)return true;
        return false;
    }
}

internal sealed class OskCursorPresentation
{
    bool fallback,hasFrame,animated;
    long unavailableSince=-1,cycle,installedCycle;
    int color,radius,duration;
    public int Observe(bool ordinary,long now,bool confirmed=true)
    {
        if(fallback)return -1;
        if(ordinary){if(confirmed)unavailableSince=-1;return 1;}
        if(unavailableSince<0)unavailableSince=now;
        if(now-unavailableSince<250)return 0;
        fallback=true;return -1;
    }
    public bool NeedsInstall(int percent,int argb,int size,int dwell)
    {
        return !hasFrame||color!=argb||radius!=size||duration!=dwell||
            (percent>0?(!animated||installedCycle!=cycle):animated);
    }
    public void Installed(int percent,int argb,int size,int dwell)
    {hasFrame=true;animated=percent>0;installedCycle=cycle;color=argb;radius=size;duration=dwell;}
    public bool CanRetain(bool owned,bool modified){return hasFrame&&owned&&modified;}
    public void NewCountdown(){cycle++;}
    public void ForgetFrame(){hasFrame=false;}
    public void Disable(){fallback=true;}
    public void Reset(){fallback=hasFrame=animated=false;unavailableSince=-1;cycle=installedCycle=0;}
    static void Check(bool result,string message){if(!result)throw new System.InvalidOperationException(message);}
    public static void SelfTest()
    {
        var state=new OskCursorPresentation();int writes=0;
        Check(!state.CanRetain(false,false)&&!state.CanRetain(true,true),"A pending cursor with no installed frame must keep the fallback visible.");
        for(int percent=1;percent<=100;percent++){
            Check(state.Observe(true,percent*23)==1,"Visible OSK cursor must permit native presentation.");
            if(state.NeedsInstall(percent,123,15,2300)){state.Installed(percent,123,15,2300);writes++;}
        }
        Check(writes==1,"One OSK countdown must install one animation, not one cursor per percent.");
        Check(state.CanRetain(true,true)&&!state.CanRetain(true,false)&&!state.CanRetain(false,true),"Only an installed, owned native frame may hide the fallback.");
        Check(state.Observe(false,2400)==0&&state.Observe(false,2500)==0,"Brief OSK cursor changes must retain presentation.");
        Check(state.Observe(true,2550)==1&&!state.NeedsInstall(90,123,15,2300),"Returning standard cursor must not restart animation.");
        state.NewCountdown();
        Check(state.NeedsInstall(0,123,15,2300),"Reset must clear an animated progress arc.");
        state.Installed(0,123,15,2300);
        Check(!state.NeedsInstall(0,123,15,2300)&&state.NeedsInstall(1,123,15,2300),"Idle must stay idle until the next countdown.");
        state.Installed(1,123,15,2300);
        state.NewCountdown();
        Check(state.Observe(false,3000)==0&&state.NeedsInstall(1,123,15,2300),"A reset during hidden-cursor handoff must remain pending.");
        Check(state.Observe(true,3100)==1&&state.NeedsInstall(0,123,15,2300),"Pending zero must clear when the standard cursor returns.");
        state.Installed(0,123,15,2300);
        Check(state.NeedsInstall(0,456,15,2300)&&state.NeedsInstall(0,123,20,2300)&&state.NeedsInstall(0,123,15,800),"Changed style and timing must refresh the animation.");
        Check(state.Observe(false,4000)==0&&state.Observe(false,4250)==-1&&state.Observe(true,4300)==-1,"Persistent incompatibility must use stable fallback for the visit.");
        state.Reset();Check(state.Observe(true,4400)==1&&state.NeedsInstall(1,123,15,2300),"Scope exit/OFF must reset presentation ownership.");
        state.Disable();Check(state.Observe(true,4500)==-1,"A failed native owner must not be retried during the visit.");
    }
}

// Native cursor data writer only. This class never sets a cursor or changes a
// Windows setting. All handles used by SelfTest are private and destroyed.
internal static class OskCursorAnimation
{
    const uint IdleJiffies = 36000; // Ten minutes; normal reset replaces it first.

    // Supply progressive frames followed by a final, plain-arrow/zero frame.
    // durationMs is the combined duration of all frames except the final one.
    public static byte[] Create(System.Collections.Generic.IList<byte[]> cursors, int durationMs)
    {
        if (cursors == null || cursors.Count < 2 || cursors.Count > 301)
            throw new System.ArgumentException("An animation needs 1..300 progress frames and a final idle frame.", "cursors");
        if (durationMs <= 0 || durationMs > 600000)
            throw new System.ArgumentOutOfRangeException("durationMs");
        int width = 0, height = 0, hotX = 0, hotY = 0;
        for (int i = 0; i < cursors.Count; i++)
        {
            byte[] frame = cursors[i];
            if (frame == null || frame.Length < 62 || Read16(frame, 0) != 0 ||
                Read16(frame, 2) != 2 || Read16(frame, 4) != 1)
                throw new System.ArgumentException("Every ANI frame must be one complete CUR image.", "cursors");
            int fw = frame[6] == 0 ? 256 : frame[6], fh = frame[7] == 0 ? 256 : frame[7];
            int fx = Read16(frame, 10), fy = Read16(frame, 12);
            uint size = Read32(frame, 14), offset = Read32(frame, 18);
            if (fx >= fw || fy >= fh || offset < 22 || offset > (uint)frame.Length ||
                size > (uint)frame.Length - offset || size == 0)
                throw new System.ArgumentException("Invalid CUR frame data or hotspot.", "cursors");
            if (i == 0) { width = fw; height = fh; hotX = fx; hotY = fy; }
            else if (fw != width || fh != height || fx != hotX || fy != hotY)
                throw new System.ArgumentException("All ANI frames must preserve size and hotspot.", "cursors");
        }

        int activeFrames = cursors.Count - 1;
        long roundedJiffies = ((long)durationMs * 60 + 500) / 1000;
        if (roundedJiffies < activeFrames)
            throw new System.ArgumentException("There are more progress frames than 60 Hz time slots.", "cursors");
        using (var body = new System.IO.MemoryStream())
        using (var writer = new System.IO.BinaryWriter(body))
        {
            FourCC(writer, "ACON");
            using (var header = new System.IO.MemoryStream())
            using (var hw = new System.IO.BinaryWriter(header))
            {
                hw.Write((uint)36);                    // ANIHEADER.cbSizeOf
                hw.Write((uint)cursors.Count);         // cFrames
                hw.Write((uint)cursors.Count);         // cSteps; implicit 0..N-1 sequence
                hw.Write((uint)width); hw.Write((uint)height);
                hw.Write((uint)32); hw.Write((uint)1);  // cBitCount, cPlanes
                hw.Write((uint)1);                     // default JifRate, overridden below
                hw.Write((uint)1);                     // AF_ICON, complete CUR icon chunks
                Chunk(writer, "anih", header.ToArray());
            }
            using (var rates = new System.IO.MemoryStream())
            using (var rw = new System.IO.BinaryWriter(rates))
            {
                // Distribute rounding across the countdown instead of accumulating
                // a full-frame error once for every animation step.
                for (int i = 0; i < activeFrames; i++)
                    rw.Write((uint)(roundedJiffies * (i + 1) / activeFrames - roundedJiffies * i / activeFrames));
                rw.Write(IdleJiffies);
                Chunk(writer, "rate", rates.ToArray());
            }
            using (var frames = new System.IO.MemoryStream())
            using (var fw = new System.IO.BinaryWriter(frames))
            {
                FourCC(fw, "fram");
                for (int i = 0; i < cursors.Count; i++) Chunk(fw, "icon", cursors[i]);
                Chunk(writer, "LIST", frames.ToArray());
            }
            using (var file = new System.IO.MemoryStream())
            using (var output = new System.IO.BinaryWriter(file))
            {
                FourCC(output, "RIFF"); output.Write((uint)body.Length); output.Write(body.ToArray());
                return file.ToArray();
            }
        }
    }

    // Complete single-image CUR file. Unlike CreateIconIndirect's DIB surface,
    // the file contains straight BGRA; the Windows image loader premultiplies it.
    public static byte[] Cursor(System.Drawing.Bitmap image, int xHot, int yHot)
    {
        if (image == null) throw new System.ArgumentNullException("image");
        int width = image.Width, height = image.Height;
        if (width < 1 || height < 1 || width > 256 || height > 256)
            throw new System.ArgumentOutOfRangeException("image");
        if (xHot < 0 || yHot < 0 || xHot >= width || yHot >= height)
            throw new System.ArgumentOutOfRangeException("xHot");
        int colorStride = width * 4, maskStride = ((width + 31) / 32) * 4;
        int colorSize = colorStride * height, maskSize = maskStride * height;
        using (var raster = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            using (var g = System.Drawing.Graphics.FromImage(raster))
            {
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                g.DrawImageUnscaled(image, 0, 0);
            }
            var data = raster.LockBits(new System.Drawing.Rectangle(0, 0, width, height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                using (var file = new System.IO.MemoryStream())
                using (var writer = new System.IO.BinaryWriter(file))
                {
                    writer.Write((ushort)0); writer.Write((ushort)2); writer.Write((ushort)1);
                    writer.Write((byte)(width == 256 ? 0 : width)); writer.Write((byte)(height == 256 ? 0 : height));
                    writer.Write((byte)0); writer.Write((byte)0);
                    writer.Write((ushort)xHot); writer.Write((ushort)yHot);
                    writer.Write((uint)(40 + colorSize + maskSize)); writer.Write((uint)22);
                    writer.Write((uint)40); writer.Write(width); writer.Write(height * 2);
                    writer.Write((ushort)1); writer.Write((ushort)32); writer.Write((uint)0);
                    writer.Write((uint)colorSize); writer.Write(0); writer.Write(0); writer.Write((uint)0); writer.Write((uint)0);
                    byte[] row = new byte[colorStride], mask = new byte[maskSize];
                    for (int y = height - 1; y >= 0; y--)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(System.IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                        int maskRow = (height - 1 - y) * maskStride;
                        for (int x = 0; x < width; x++)
                            if (row[x * 4 + 3] == 0)
                            {
                                // Zero RGB for transparent pixels as well, so legacy
                                // mask rendering cannot show a colored outline.
                                row[x * 4] = row[x * 4 + 1] = row[x * 4 + 2] = 0;
                                mask[maskRow + x / 8] |= (byte)(0x80 >> (x & 7));
                            }
                        writer.Write(row);
                    }
                    writer.Write(mask);
                    return file.ToArray();
                }
            }
            finally { raster.UnlockBits(data); }
        }
    }

    static void FourCC(System.IO.BinaryWriter writer, string value)
    {
        if (value.Length != 4) throw new System.ArgumentException("Invalid RIFF tag.");
        for (int i = 0; i < 4; i++) writer.Write((byte)value[i]);
    }
    static void Chunk(System.IO.BinaryWriter writer, string tag, byte[] value)
    {
        FourCC(writer, tag); writer.Write((uint)value.Length); writer.Write(value);
        if ((value.Length & 1) != 0) writer.Write((byte)0);
    }
    static int Read16(byte[] value, int offset) { return value[offset] | value[offset + 1] << 8; }
    static uint Read32(byte[] value, int offset)
    {
        return (uint)(value[offset] | value[offset + 1] << 8 | value[offset + 2] << 16 | value[offset + 3] << 24);
    }
    static void Require(bool condition, string message)
    {
        if (!condition) throw new System.InvalidOperationException("OSK ANI self-test: " + message);
    }

    // No SetSystemCursor, SetCursor, hooks, input injection, settings, or windows.
    // The test loads/draws/destroys only a private cursor, using a unique temp file.
    public static void PrivateLoadSelfTest()
    {
        var frames = new System.Collections.Generic.List<byte[]>();
        for (int i = 0; i < 3; i++)
            using (var image = new System.Drawing.Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using(var graphics=System.Drawing.Graphics.FromImage(image)){
                    graphics.FillRectangle(System.Drawing.Brushes.White,16,16,6,6);
                    if(i<2){graphics.FillRectangle(i==0?System.Drawing.Brushes.Lime:System.Drawing.Brushes.Red,2,2,6,6);
                        using(var half=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(128,200,80,0)))graphics.FillRectangle(half,10,2,4,4);
                        using(var opaque=new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(200,80,0)))graphics.FillRectangle(opaque,10,8,4,4);}
                }
                frames.Add(Cursor(image, 16, 16));
            }
        byte[] file = Create(frames, 1000);
        Require(file.Length > 80 && Read32(file, 4) == file.Length - 8 &&
            System.Text.Encoding.ASCII.GetString(file, 0, 4) == "RIFF" &&
            System.Text.Encoding.ASCII.GetString(file, 8, 4) == "ACON", "RIFF size/form");
        Require(Read32(file, 20) == 36 && Read32(file, 24) == 3 && Read32(file, 28) == 3, "header frames/steps");
        Require(System.Text.Encoding.ASCII.GetString(file, 56, 4) == "rate" &&
            Read32(file, 64) == 30 && Read32(file, 68) == 30 && Read32(file, 72) == IdleJiffies, "countdown duration and idle hold");
        bool rejected = false;
        try { Create(frames, 1); } catch (System.ArgumentException) { rejected = true; }
        Require(rejected, "reject impossible sub-jiffy frame timing");

        System.IntPtr cursor = System.IntPtr.Zero;
        try
        {
            cursor = Load(file);
            Require(cursor != System.IntPtr.Zero, "Windows must load the private ANI");
            Native.ICONINFO info;
            Require(Native.GetIconInfo(cursor, out info), "Windows cursor metadata");
            try { Require(!info.fIcon && info.xHotspot == 16 && info.yHotspot == 16, "fixed cursor hotspot"); }
            finally
            {
                if (info.hbmColor != System.IntPtr.Zero) Native.DeleteObject(info.hbmColor);
                if (info.hbmMask != System.IntPtr.Zero) Native.DeleteObject(info.hbmMask);
            }
            for (int i = 0; i < 3; i++)
                using (var image = new System.Drawing.Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (var g = System.Drawing.Graphics.FromImage(image))
                    {
                        g.Clear(System.Drawing.Color.Black);
                        System.IntPtr dc = g.GetHdc();
                        try { Require(Native.DrawIconEx(dc, 0, 0, cursor, 32, 32, (uint)i, System.IntPtr.Zero, 3), "private animation frame draw"); }
                        finally { g.ReleaseHdc(dc); }
                    }
                    var marker = image.GetPixel(4, 4);
                    Require(i == 0 ? marker.G > 200 && marker.R < 20 :
                        i == 1 ? marker.R > 200 && marker.G < 20 : marker.R < 20 && marker.G < 20,
                        "distinct progressive frames and transparent final idle frame: index="+i+" RGB="+marker.R+","+marker.G+","+marker.B);
                    var alpha = image.GetPixel(11, 3);var opaque=image.GetPixel(11,9);
                    if (i < 2) Require(opaque.R>100&&alpha.R>=opaque.R*0.4&&alpha.R<=opaque.R*0.6&&alpha.G>=opaque.G*0.4&&alpha.G<=opaque.G*0.6,
                        "straight CUR alpha must be premultiplied exactly once by the loader: half="+alpha+" opaque="+opaque);
                    var tip = image.GetPixel(18, 18);
                    Require(tip.R > 200 && tip.G > 200 && tip.B > 200, "arrow remains in the final idle frame: index="+i+" RGB="+tip.R+","+tip.G+","+tip.B);
                }
        }
        finally
        {
            if (cursor != System.IntPtr.Zero) Native.DestroyCursor(cursor);
        }
    }

    // IMAGE_CURSOR + LR_LOADFROMFILE without LR_SHARED returns an owned cursor.
    // The caller must destroy this handle or transfer it to SetSystemCursor.
    public static System.IntPtr Load(byte[] ani)
    {
        if (ani == null || ani.Length < 12 ||
            System.Text.Encoding.ASCII.GetString(ani, 0, 4) != "RIFF" ||
            System.Text.Encoding.ASCII.GetString(ani, 8, 4) != "ACON")
            throw new System.ArgumentException("Invalid ANI data.", "ani");
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "OpenDwell-cursor-" + System.Guid.NewGuid().ToString("N") + ".ani");
        try
        {
            System.IO.File.WriteAllBytes(path, ani);
            // A zero requested size keeps the dimensions in the CUR file.
            return Native.LoadImage(System.IntPtr.Zero, path, 2, 0, 0, 0x0010);
        }
        finally { try { System.IO.File.Delete(path); } catch { } }
    }

    static class Native
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        internal struct ICONINFO
        {
            [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)] internal bool fIcon;
            internal uint xHotspot, yHotspot;
            internal System.IntPtr hbmMask, hbmColor;
        }
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        internal static extern System.IntPtr LoadImage(System.IntPtr instance, string name, uint type, int width, int height, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        internal static extern bool GetIconInfo(System.IntPtr cursor, out ICONINFO info);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        internal static extern bool DrawIconEx(System.IntPtr dc, int x, int y, System.IntPtr cursor, int width, int height, uint step, System.IntPtr brush, uint flags);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        internal static extern bool DestroyCursor(System.IntPtr cursor);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        internal static extern bool DeleteObject(System.IntPtr value);
    }
}
