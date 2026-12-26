using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace RecoilProbe {
 internal sealed class MemoryFieldException : InvalidOperationException {
  internal readonly string Field;
  internal readonly long Address;
  internal readonly long? Value;
  internal MemoryFieldException(string field,long address,long? value,Exception inner)
   :base(field+": "+(value.HasValue?(value.Value==0?"pointer unavailable.":"invalid pointer."):
    "read failed."),inner) {
   Field=field;Address=address;Value=value;
  }
 }
 internal static class Diagnostics {
  private static readonly object gate=new object();
  private static Exception previous;
  private static string previousKey;
  private static DateTime previousTime;
  internal static string ReportDirectory=AppDomain.CurrentDomain.BaseDirectory;
  internal static string LastPath;
  internal static void Record(Exception error,string context,string pointerTrace) {
   if(error==null)return;
   lock(gate) {
    if(Object.ReferenceEquals(previous,error))return;
    string key=error.GetType().FullName+"|"+error.Message+"|"+context;
    if(key==previousKey && (DateTime.UtcNow-previousTime).TotalSeconds<10 && File.Exists(LastPath)){previous=error;return;}
    previous=error;previousKey=key;previousTime=DateTime.UtcNow;
    StringBuilder report=new StringBuilder();
    report.AppendLine("RecoilLabs V0.3.10 - CS2 DIAGNOSTICS");
    report.AppendLine("UTC: "+DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture));
    report.AppendLine("Saved locally. This report is never sent automatically.");
    report.AppendLine("Layout: "+Layout.TargetBuild+" / source "+Layout.SourceCommit);
    if(!String.IsNullOrEmpty(context))report.AppendLine(context);
    report.AppendLine();report.AppendLine("ERROR: "+error.Message);
    MemoryFieldException memory=error as MemoryFieldException;
    if(memory!=null) {
     report.AppendLine("Field: "+memory.Field);
     report.AppendLine("Address: 0x"+memory.Address.ToString("X",CultureInfo.InvariantCulture));
     report.AppendLine("Value: "+(memory.Value.HasValue?
      "0x"+memory.Value.Value.ToString("X",CultureInfo.InvariantCulture):"incomplete read"));
    }
    if(error.Data.Contains("WeaponParameters")) {
     report.AppendLine();report.AppendLine("WEAPON PARAMETERS");
     report.AppendLine(Convert.ToString(error.Data["WeaponParameters"],CultureInfo.InvariantCulture));
    }
    if(!String.IsNullOrEmpty(pointerTrace)){report.AppendLine();report.AppendLine("POINTER TRACE");report.AppendLine(pointerTrace);}
    report.AppendLine();report.AppendLine("DETAILS");report.AppendLine(error.ToString());
    if(!Save(ReportDirectory,report.ToString())) {
     Save(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CS2RecoilProbe"),
      report.ToString());
    }
   }
  }
  // Keep polling side-effect free. Report can materialize the last failure even before F8.
  internal static void Startup(Exception error,string context,string trace,bool save) {
   error.Data["StartupContext"]=context;error.Data["PointerTrace"]=trace;
   if(save)Record(error,context,trace);
  }
  internal static void Record(Exception error) {
   if(error!=null)Record(error,error.Data["StartupContext"] as string,error.Data["PointerTrace"] as string);
  }
  private static bool Save(string folder,string text) {
   try {
    Directory.CreateDirectory(folder);
    string path=Path.Combine(folder,"CS2_Diagnostics.txt");
    File.WriteAllText(path,text,new UTF8Encoding(true));LastPath=path;return true;
   }catch(Exception){return false;}
  }
  internal static void Open() {
   string path;lock(gate){path=LastPath;}
   if(path==null)path=Path.Combine(ReportDirectory,"CS2_Diagnostics.txt");
   if(path==null||!File.Exists(path))
    throw new InvalidOperationException("No diagnostic report yet. Press F8 to reproduce the issue.");
   Process.Start(path);
  }
 }
}
