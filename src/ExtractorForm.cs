using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RecoilProbe {
 internal sealed partial class MainForm : Form {
  private Exception detectionFailure;
  private Recorder capture;
  private AmcInput executionAmc;
  internal AmcInput amc;
  internal WeaponSnapshot snapshot;
  internal RecordingData data;
  private bool Loaded {get{return data!=null||snapshot!=null||amc!=null;}}
  private static string DisplayWeapon(string name) {
   switch(name) {
    case "AK47":return "AK-47";
    case "MAC10":return "MAC-10";
    case "SG553":return "SG 553";
    case "UMP45":return "UMP-45";
    case "MP5_SD":return "MP5-SD";
    case "M4A1_S":return "M4A1-S";
    default:return name.Replace('_',' ');
   }
  }
  private void SetIdentity(GameIdentity info) {
   connected=info!=null;
   weaponText=connected?DisplayWeapon(WeaponVariant.DisplayName(info)):"Waiting";
   sensText=connected?Ui.Sens(info.Sensitivity):"Auto";
   buildText=connected?RecoilProbe.Layout.TargetBuild.ToString(CultureInfo.InvariantCulture):"—";
   Invalidate();
  }
  private void Detect() {
   if(testMode||busy||detecting||closing||page==2||IsDisposed)return;
   detecting=true;
   int request=epoch;
   ThreadPool.QueueUserWorkItem(delegate(object state) {
    GameIdentity info=null;Exception failure=null;
    try {using(Game game=new Game(false,false)){info=game.ReadIdentity();}}
    catch(Exception ex){failure=ex;}
    Ui.Post(this,delegate{
     detecting=false;
     if(request!=epoch||busy||closing||page==2)return;
     SetIdentity(info);
     bool update=String.IsNullOrEmpty(statusText)||statusText==detectError;
     detectionFailure=failure;
     detectError=failure!=null?failure.Message:info!=null&&info.Scoped?"Leave zoom before starting.":"";
     if(update&&statusText!=detectError)UpdateHint();
    });
   });
  }
  private void BeginOperation(string message) {
   epoch++;busy=true;detectionFailure=null;Sync();Status(message);
  }
  private void Finish(string message,bool error=false) {
   busy=false;Sync();Status(message,error);
   if(closing)Close();
  }
  private void RunAction() {
   if(!Enabled||testMode)return;
   if(capture!=null){StopRecording();return;}
   if(busy)return;
   if(page==0)Extract();else if(page==1)Record();else Export();
  }
  private static string Exported(MacroExportResult result) {
   return "Saved "+Path.GetFileName(result.OutputPath)+" · "+result.Moves+" moves · "+Path.GetDirectoryName(result.OutputPath);
  }
  private void Extract() {
   string directory=folders[0];MacroFormat selected=SelectedFormat;
   BeginOperation("Checking the weapon and reading its parameters…");
   ThreadPool.QueueUserWorkItem(delegate(object state){
    WeaponSnapshot input=null;string error=null,parameters=null;MacroExportResult result=null;
    try {
     using(Game game=new Game(false))input=WeaponDataReader.Extract(game);
     string selection=Path.Combine(directory,NoFireGenerator.SuggestedFileName(input,input.Sensitivity));
     result=ExportSnapshot(input,selection,selected,out parameters);
    } catch(Exception ex){Diagnostics.Record(ex);error=ex.Message;}
    Ui.Post(this,delegate{
     if(input!=null) {
      connected=true;weaponText=DisplayWeapon(WeaponVariant.DisplayName(input));
      sensText=Ui.Sens(input.Sensitivity);buildText=input.Build.ToString(CultureInfo.InvariantCulture);
     }
     if(error!=null)Finish((parameters==null?"See Report · ":"Snapshot saved · See Report · ")+error,true);
     else Finish(Exported(result));
    });
   });
  }
  internal static MacroExportResult ExportSnapshot(WeaponSnapshot input,string selection,MacroFormat selected,out string parameters) {
   parameters=WeaponSnapshotIO.Save(input,MacroExport.OutputPath(selected,selection));
   return MacroExport.Save(selected,selection,delegate(string master){return NoFireGenerator.Convert(input,master,input.Sensitivity);});
  }
  private void ChooseTest() {
   if(executionAmc!=null){SetExecutionTest(null);return;}
   using(OpenFileDialog dlg=new OpenFileDialog()) {
    dlg.Filter="AMC file to test (*.amc)|*.amc";
    if(dlg.ShowDialog(this)==DialogResult.OK) {
     try{SetExecutionTest(AmcInput.Load(dlg.FileName));}catch(Exception ex){Status(ex.Message,true);}
    }
   }
  }
  internal void SetExecutionTest(AmcInput input) {
   if(busy)return;
   executionAmc=input;Sync();UpdateHint();
  }
  private void StopRecording() {
   if(capture==null)return;
   capture.StopRequested=true;primary.Enabled=false;Status("Stopping and saving the recording…");
  }
  private void Record() {
   capture=new Recorder(folders[1],generate.Chosen,
    delegate(string text){Ui.Post(this,delegate{Status(text);});},
    delegate(GameIdentity identity){Ui.Post(this,delegate{SetIdentity(identity);});},executionAmc,SelectedFormat);
   BeginOperation("Checking the local session…");
   Thread worker=new Thread(delegate(){
    CaptureResult result=null;string error=null;
    try{result=capture.Run();}catch(Exception ex){Diagnostics.Record(ex);error=ex.Message;}
    Ui.Post(this,delegate{
     capture=null;
     if(error!=null){Finish("See Report · "+error,true);return;}
     if(result==null){Finish("Recording cancelled before the first shot.");return;}
     string failure=result.ExecutionError??result.XmlError??result.AmcError;
     string file=result.ExecutionReportPath??result.XmlPath??result.AmcPath;
     string summary=result.Shots+" shots · "+result.Samples+" samples · Max gap "+
      result.MaxGapMs.ToString("F2",CultureInfo.InvariantCulture)+" ms";
     Finish(failure!=null?failure+" · "+summary:summary+" · "+(file==null?"CSV and JSON saved":"Saved "+Path.GetFileName(file)),failure!=null);
    });
   });
   worker.IsBackground=true;worker.Name="RecoilLabs recorder";worker.Start();
  }

  private void ChooseFile() {
   using(OpenFileDialog dlg=new OpenFileDialog()){
    dlg.Filter="AMC and CS2 recording files (*.amc;*.zip;*.csv;*.json)|*.amc;*.zip;*.csv;*.json";
    if(dlg.ShowDialog(this)==DialogResult.OK)LoadRecording(dlg.FileName);
   }
  }
  private double SourceSensitivity() {
   return snapshot!=null?snapshot.Sensitivity:amc!=null?amc.Sensitivity:data.Sensitivity;
  }
  internal void LoadRecording(string path) {
   if(busy)return;
   data=null;amc=null;snapshot=null;converterInfo="";fileText=Path.GetFileName(path);
   preferOriginal=original.Chosen=true;sourceSens.Text=customTarget="";
   BeginOperation("Checking file…");
   ThreadPool.QueueUserWorkItem(delegate(object state){
    RecordingData recording=null;AmcInput macro=null;WeaponSnapshot input=null;int shots=0;string error=null;
    try {
     if(String.Equals(Path.GetExtension(path),".amc",StringComparison.OrdinalIgnoreCase))macro=AmcInput.Load(path);
     else if(WeaponSnapshotIO.TryLoad(path,out input))shots=input.Native.MaxClip;
     else {recording=RecordingIO.Load(path);shots=AmcConverter.Points(recording).Count;}
    } catch(Exception ex){error=ex.Message;}
    Ui.Post(this,delegate{
     if(error!=null){Finish(error,true);return;}
     snapshot=input;data=recording;amc=macro;
     sourceSens.Text=Ui.Sens(SourceSensitivity());
     customTarget=SourceSensitivity().ToString("0.000",CultureInfo.InvariantCulture);
     if(snapshot!=null)converterInfo=DisplayWeapon(WeaponVariant.DisplayName(snapshot))+" · "+shots+" shots · Experimental model";
     else if(amc!=null)converterInfo=DisplayWeapon(amc.WeaponName)+" · "+amc.MoveCommands+" moves · AMC";
     else converterInfo=DisplayWeapon(data.WeaponName)+" · "+shots+" shots · "+(data.AutomaticIdentity?"Recorded sensitivity":"Legacy recording");
     Finish(converterInfo);UpdateHint();
    });
   });
  }
  private void Export() {
   if(!Loaded||busy)return;
   double sens=SourceSensitivity();MacroFormat selected=SelectedFormat;
   if(!DirectXml&&!original.Chosen&&!ConverterForm.TryTarget(target.Text,out sens)) {
    Status("Enter a target sensitivity with a dot and three decimals, e.g. 1.250.",true);
    target.Focus();target.SelectAll();return;
   }
   string output;
   using(SaveFileDialog dlg=new SaveFileDialog()) {
    dlg.Filter=selected==MacroFormat.XmlRazer?"Razer Synapse 4 (*.xml)|*.xml":"Bloody AMC (*.amc)|*.amc";
    string name=snapshot!=null?NoFireGenerator.SuggestedFileName(snapshot,sens):
     amc!=null?AmcConverter.SuggestedFileName(amc,sens):AmcConverter.SuggestedFileName(data,sens);
    dlg.FileName=selected==MacroFormat.XmlRazer?Path.ChangeExtension(name,".xml"):name;
    dlg.OverwritePrompt=true;
    dlg.Title="Save export in the "+(selected==MacroFormat.XmlRazer?"XML":"AMC")+" subfolder";
    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
    output=dlg.FileName;
   }
   BeginOperation("Saving export and report…");
   ThreadPool.QueueUserWorkItem(delegate(object state){
    MacroExportResult result=null;string error=null;
    try{result=ConverterForm.ExportSelected(snapshot,amc,data,output,sens,selected);}
    catch(Exception ex){Diagnostics.Record(ex);error=ex.Message;}
    Ui.Post(this,delegate{Finish(error??Exported(result),error!=null);});
   });
  }
 }
 internal static class ConverterForm {
  internal static bool TryTarget(string text,out double value) {
   value=0;
   return System.Text.RegularExpressions.Regex.IsMatch(text,@"^\d+\.\d{3}$") &&
    Double.TryParse(text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value) &&
    IdentityReader.ValidSensitivity(value);
  }
  internal static AmcResult ExportMaster(WeaponSnapshot input,AmcInput macro,RecordingData recording,string output,double sens) {
   return input!=null?NoFireGenerator.Convert(input,output,sens):macro!=null?AmcConverter.Smooth(macro,output,sens):AmcConverter.Convert(recording,output,sens);
  }
  internal static MacroExportResult ExportSelected(WeaponSnapshot input,AmcInput macro,RecordingData recording,string selection,double sens,MacroFormat selected) {
   return MacroExport.Save(selected,selection,delegate(string master){return ExportMaster(input,macro,recording,master,sens);},
    selected==MacroFormat.XmlRazer&&macro!=null?macro.SourcePath:null);
  }
 }
}
