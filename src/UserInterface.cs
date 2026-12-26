using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace RecoilProbe {
 internal static class Ui {
  internal static void Post(Control control,Action action) {
   try {if(!control.IsDisposed && control.IsHandleCreated)control.BeginInvoke(action);}
   catch(InvalidOperationException) { }
  }
  internal static string Sens(double value){return value.ToString("0.000###",CultureInfo.InvariantCulture);}
 }

 internal sealed partial class MainForm : Form {
  private const int HotkeyId=8118;
  private readonly bool testMode=Environment.GetEnvironmentVariable("CS2_PROBE_TEST_MODE")=="1";
  private readonly ToolTip hints=new ToolTip {AutoPopDelay=16000,InitialDelay=350,ReshowDelay=100};
  private readonly System.Windows.Forms.Timer monitor=new System.Windows.Forms.Timer {Interval=1500};
  private readonly string[] folders={Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Extractions"),
   Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Recordings")};
  private readonly SkinButton[] tabs=new SkinButton[3];
  private SkinButton browse,open,load;
  internal SkinButton amcChoice,xmlChoice,primary,report,generate,testButton,original;
  internal TextBox sourceSens,target;
  private float scale=1f;
  private int page;
  private string weaponText="Waiting",sensText="Auto",buildText="—",folderText="",fileText="",statusText="";
  private string detectError="",converterInfo="",customTarget="";
  private bool connected,statusError,hotkey,detecting,closing,dragging;
  private bool preferOriginal=true;
  private Point grab;
  private int epoch;
  internal bool busy;
  private int Px(int x){return (int)Math.Round(x*scale);}
  private Rectangle Box(int x,int y,int w,int h){return new Rectangle(Px(x),Px(y),Px(x+w)-Px(x),Px(y+h)-Px(y));}
  private SkinButton ButtonAt(string name,string label,string kind,string glyph,int x,int y,int w,int h,Action action) {
   SkinButton control=new SkinButton {Name=name,Text=label,Kind=kind,Glyph=glyph,Bounds=Box(x,y,w,h),
    ScaleFactor=scale,UseMnemonic=false,AccessibleName=String.IsNullOrEmpty(label)?name:label};
   control.Click+=delegate{action();};Controls.Add(control);return control;
  }
  private TextBox Field(string name,int x) {
   TextBox field=new TextBox {Name=name,AccessibleName=name,ReadOnly=true,BorderStyle=BorderStyle.None,
    BackColor=Skin.Deep,ForeColor=Skin.White,Font=Skin.Font(15*scale,true),MaxLength=14,Visible=false};
   field.Bounds=Box(x+13,197,237,36);
   field.Top=Px(197)+(Px(36)-field.Height)/2;
   field.GotFocus+=delegate{Invalidate();};field.LostFocus+=delegate{Invalidate();};
   Controls.Add(field);return field;
  }
  internal MainForm() {
   SuspendLayout();
   AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
   MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   BackColor=Skin.Bg;ForeColor=Skin.White;Text="RecoilLabs 0.3.10";
   DoubleBuffered=true;
   if(!testMode)using(Graphics display=Graphics.FromHwnd(IntPtr.Zero))scale=Math.Max(1f,display.DpiX/96f);
   ClientSize=new Size(Px(580),Px(436));
   using(GraphicsPath path=Skin.Round(ClientRectangle,15*scale))Region=new Region(path);
   ButtonAt("Minimize","","chrome","minus",487,10,37,33,delegate{WindowState=FormWindowState.Minimized;}).TabStop=false;
   ButtonAt("Close","","chrome","close",529,10,37,33,Close).TabStop=false;
   tabs[0]=ButtonAt("Extractor","Extractor","tab","scan",12,55,139,44,delegate{Navigate(0);});
   tabs[1]=ButtonAt("Recorder","Recorder","tab","record",151,55,139,44,delegate{Navigate(1);});
   tabs[2]=ButtonAt("Converter","Converter","tab","swap",290,55,139,44,delegate{Navigate(2);});
   report=ButtonAt("Report","Report","tab","report",429,55,139,44,OpenReport);
   hints.SetToolTip(report,"Open the most recent local diagnostic report");
   generate=ButtonAt("Generate","Generate macro","toggle","",20,186,192,28,delegate{generate.Chosen=!generate.Chosen;Sync();});
   generate.Chosen=true;
   testButton=ButtonAt("TestAMC","Test AMC","secondary","play",433,186,125,28,ChooseTest);
   load=ButtonAt("Load","Browse","secondary","folder",439,131,119,36,ChooseFile);
   sourceSens=Field("Original sensitivity",22);target=Field("Target sensitivity",295);
   sourceSens.TabStop=false;
   hints.SetToolTip(target,"Use a dot and three decimal places, e.g. 1.250");
   target.TextChanged+=delegate{if(!target.ReadOnly)customTarget=target.Text;};
   original=ButtonAt("UseOriginal","Use original sensitivity","toggle","",20,238,266,25,delegate{
    preferOriginal=!preferOriginal;Sync();
    if(!target.ReadOnly){target.Focus();target.SelectAll();}
   });original.Chosen=true;
   amcChoice=ButtonAt("AMC","AMC","format","file",22,227,263,44,delegate{SelectedFormat=MacroFormat.Amc;});
   amcChoice.Detail="Bloody";
   xmlChoice=ButtonAt("XML","XML","format","code",295,227,263,44,delegate{SelectedFormat=MacroFormat.XmlRazer;});
   xmlChoice.Detail="Razer";
   browse=ButtonAt("Choose folder","","icon","more",471,304,39,38,ChooseFolder);
   open=ButtonAt("Open folder","","icon","open",518,304,40,38,OpenFolder);
   hints.SetToolTip(browse,"Choose output folder");hints.SetToolTip(open,"Open output folder");
   primary=ButtonAt("Action","Extract","primary","download",22,356,536,45,RunAction);
   AllowDrop=true;
   DragEnter+=delegate(object sender,DragEventArgs e){
    if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;
   };
   DragDrop+=delegate(object sender,DragEventArgs e){
    if(busy)return;
    string[] paths=e.Data.GetData(DataFormats.FileDrop) as string[];
    if(paths==null||paths.Length!=1){Status("Drop one file at a time.",true);return;}
    Navigate(2);LoadRecording(paths[0]);
   };
   monitor.Tick+=delegate{Detect();};
   FormClosing+=delegate(object sender,FormClosingEventArgs e){
    if(!busy)return;
    e.Cancel=true;closing=true;
    if(capture!=null)StopRecording();else Status("Finishing the current operation…");
   };
   if(testMode){
    folders[0]=@"C:\RecoilLabs\Extractions";folders[1]=@"C:\RecoilLabs\Recordings";
    connected=true;weaponText="AK-47";sensText="1.250";buildText=RecoilProbe.Layout.TargetBuild.ToString();}
   Navigate(0);ResumeLayout(false);
  }
  protected override void OnMouseDown(MouseEventArgs e) {
   base.OnMouseDown(e);
   if(e.Button==MouseButtons.Left&&e.Y<Px(55)){dragging=true;grab=e.Location;Capture=true;}
  }
  protected override void OnMouseMove(MouseEventArgs e) {
   base.OnMouseMove(e);
   if(dragging&&Capture)Location=new Point(Cursor.Position.X-grab.X,Cursor.Position.Y-grab.Y);
   string tip="";
   if(!dragging) {
    if(Box(0,405,580,31).Contains(e.Location))tip=statusText;
    else if(page!=2 && Box(22,304,440,38).Contains(e.Location))tip=folderText;
   }
   if(hints.GetToolTip(this)!=tip)hints.SetToolTip(this,tip);
  }
  protected override void OnMouseLeave(EventArgs e) {
   if(!IsDisposed&&!Disposing)hints.SetToolTip(this,"");
   base.OnMouseLeave(e);
  }
  protected override void OnMouseUp(MouseEventArgs e){dragging=false;Capture=false;base.OnMouseUp(e);}
  private void Status(string text,bool error=false) {
   statusText=(text??"").Replace("\r"," ").Replace("\n"," ");statusError=error;
   hints.SetToolTip(this,"");
   Invalidate();
  }
  private void OpenReport() {
   try {
    if(detectionFailure!=null && !statusError &&
     (detectionFailure.Data.Contains("StartupContext")||Diagnostics.LastPath==null))
     Diagnostics.Record(detectionFailure);
    Diagnostics.Open();
   } catch(Exception ex){Status(ex.Message,true);}
  }
  private void ChooseFolder() {
   using(FolderBrowserDialog dlg=new FolderBrowserDialog()) {
    dlg.Description="Choose the output folder";dlg.SelectedPath=folders[page];
    if(dlg.ShowDialog(this)==DialogResult.OK){folders[page]=dlg.SelectedPath;Sync();Status("");}
   }
  }
  private void OpenFolder() {
   try {Directory.CreateDirectory(folderText);Process.Start(new ProcessStartInfo(folderText){UseShellExecute=true,Verb="open"});}
   catch(Exception ex){Status(ex.Message,true);}
  }
  internal MacroFormat SelectedFormat {
   get {return FormatPreference.Selected;}
   set {if(busy)return;FormatPreference.Selected=value;Sync();UpdateHint();}
  }
  private bool DirectXml {get{return amc!=null&&SelectedFormat==MacroFormat.XmlRazer;}}
  private void UpdateHint() {
   if(page==2)Status(DirectXml?"Direct AMC to XML keeps the original sensitivity and movements.":converterInfo);
   else if(page==1&&executionAmc!=null)Status("Test · "+Path.GetFileName(executionAmc.SourcePath));
   else Status(detectError);
  }
  internal void Navigate(int next) {
   if(busy||next<0||next>2)return;
   epoch++;page=next;
   Sync();UpdateHint();
   if(IsHandleCreated){BindHotkey();if(page!=2)Detect();}
  }
  private void Sync() {
   bool convert=page==2,rec=page==1,xml=SelectedFormat==MacroFormat.XmlRazer;
   for(int i=0;i<3;i++){tabs[i].Chosen=i==page;tabs[i].Enabled=!busy;}
   report.Enabled=!busy;
   generate.Visible=testButton.Visible=rec;generate.Enabled=!busy&&executionAmc==null;
   testButton.Enabled=!busy;testButton.Text=executionAmc==null?"Test AMC":"Exit test";
   testButton.Glyph=executionAmc==null?"play":"close";
   amcChoice.Top=xmlChoice.Top=Px(convert?292:rec?222:227);
   amcChoice.Chosen=!xml;xmlChoice.Chosen=xml;
   amcChoice.Enabled=xmlChoice.Enabled=!busy&&(!rec||(executionAmc==null&&generate.Chosen));
   browse.Visible=open.Visible=!convert;browse.Enabled=open.Enabled=!busy;
   folderText=convert?"":rec?folders[1]:Path.GetDirectoryName(MacroExport.OutputPath(SelectedFormat,Path.Combine(folders[0],"selection.amc")));
   load.Visible=sourceSens.Visible=target.Visible=original.Visible=convert;
   load.Enabled=!busy;
   original.Chosen=DirectXml||preferOriginal;
   original.Enabled=!busy&&!DirectXml;
   target.ReadOnly=busy||!convert||DirectXml||original.Chosen||!Loaded;
   target.ForeColor=target.ReadOnly?Skin.Muted:Skin.White;
   string value=original.Chosen||DirectXml?sourceSens.Text:customTarget;
   if(target.Text!=value)target.Text=value;
   primary.Enabled=!busy?(!convert||Loaded):capture!=null&&!capture.StopRequested;
   primary.Text=convert?(xml?"Export XML":"Convert to AMC"):rec?(busy?"Stop":executionAmc==null?"Record":"Test AMC"):"Extract";
   primary.AccessibleName=primary.Text;
   primary.Glyph=rec?(busy?"stop":executionAmc==null?"record":"play"):convert?"swap":"download";
   primary.Shortcut=convert||(!testMode&&IsHandleCreated&&!hotkey)?"":"F8";
   hints.SetToolTip(primary,convert?"Save the converted file":rec?"Arm or stop recording":"Reload, wait for recoil to reset and extract without firing");
   Invalidate();
  }
  private void BindHotkey() {
   if(testMode)return;
   if(page==2&&hotkey){Native.UnregisterHotKey(Handle,HotkeyId);hotkey=false;}
   if(page!=2&&!hotkey) {
    hotkey=Native.RegisterHotKey(Handle,HotkeyId,0x4000,0x77);
    if(!hotkey)Status("F8 is in use. Use the on-screen button.",true);
   }
   primary.Shortcut=hotkey?"F8":"";
  }
  protected override void OnShown(EventArgs e) {
   base.OnShown(e);if(!testMode){BindHotkey();monitor.Start();Detect();}
  }
  protected override void OnHandleDestroyed(EventArgs e) {
   if(hotkey){Native.UnregisterHotKey(Handle,HotkeyId);hotkey=false;}
   base.OnHandleDestroyed(e);
  }
  protected override void WndProc(ref Message message) {
   if(message.Msg==0x0312&&message.WParam.ToInt32()==HotkeyId&&page!=2&&Enabled&&primary.Enabled)RunAction();
   base.WndProc(ref message);
  }
  protected override void Dispose(bool disposing) {
   if(disposing){monitor.Dispose();hints.Dispose();}base.Dispose(disposing);
  }
 }
 internal static class Program {
  [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
  [STAThread] private static void Main() {
   CultureInfo.DefaultThreadCurrentUICulture=CultureInfo.GetCultureInfo("en-US");
   Thread.CurrentThread.CurrentUICulture=CultureInfo.DefaultThreadCurrentUICulture;
   if(IntPtr.Size!=8){MessageBox.Show("RecoilLabs requires 64-bit Windows.");return;}
   SetProcessDPIAware();
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.Run(new MainForm());
  }
 }
}
