using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace RecoilProbe {
 // steam.inf is an independent diagnostic signal. Never use it to authorize an engine read.
 internal sealed class BuildInfo {
  internal string Patch, Revision, Status="Not checked";
  internal int? PatchBuild;
  internal static BuildInfo Read(string executable) {
   try {
    string path=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(executable),"..","..","csgo","steam.inf"));
    if(!File.Exists(path))return new BuildInfo {Status="File not found"};
    return Parse(File.ReadAllLines(path));
   } catch(IOException) {return new BuildInfo {Status="Read failed"};}
     catch(UnauthorizedAccessException) {return new BuildInfo {Status="Access denied"};}
  }
  internal static BuildInfo Parse(string[] lines) {
   BuildInfo info=new BuildInfo {Status="PatchVersion missing"};
   foreach(string raw in lines) {
    int equals=raw.IndexOf('=');
    if(equals<1)continue;
    string key=raw.Substring(0,equals).Trim(),value=raw.Substring(equals+1).Trim();
    if(key=="SourceRevision" && Regex.IsMatch(value,@"^[0-9]{1,16}$"))info.Revision=value;
    if(key!="PatchVersion")continue;
    if(info.Patch!=null){info.PatchBuild=null;info.Status="Duplicate PatchVersion";break;}
    info.Patch=value;
    if(!Regex.IsMatch(value,@"^[1-9]\.[0-9]{2}\.[0-9]\.[0-9]$")){info.Status="Invalid PatchVersion";continue;}
    info.PatchBuild=Int32.Parse(value.Replace(".",""),CultureInfo.InvariantCulture);
    info.Status="PatchVersion "+value+" (build "+info.PatchBuild+")";
   }
   return info;
  }
  internal void Validate(int engine) {
   if(engine<=0)throw new InvalidOperationException("Engine build unavailable ("+engine+"). Wait for a local map to load and retry. If this persists, open Report.");
   if(engine!=Layout.TargetBuild)throw new InvalidOperationException("CS2 build "+engine+" is unsupported. This version requires build "+Layout.TargetBuild+".");
   if(Patch!=null && PatchBuild!=engine)
    throw new InvalidOperationException("The installed patch and running engine do not agree. Restart CS2 after Steam finishes updating.");
  }
  internal string Describe() {
   return "steam.inf: "+Status+"\r\nSourceRevision: "+(Revision??"unavailable");
  }
 }
}
