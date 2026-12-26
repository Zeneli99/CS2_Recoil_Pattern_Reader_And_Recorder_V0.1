using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using RecoilProbe;

internal static class LayoutChecks {
 internal static void Run(string fixtures, Action<bool,string> check) {
  BuildInfo correct=BuildInfo.Parse(new[]{"ClientVersion=2000955","PatchVersion=1.42.0.2","SourceRevision=1234"});
  check(correct.PatchBuild==14202 && correct.Revision=="1234","Local patch version is independent of the Steam client ID");
  correct.Validate(14202);
  BuildInfo absent=BuildInfo.Parse(new[]{"ClientVersion=14202"});
  check(!absent.PatchBuild.HasValue,"Missing patch cannot supply a build");
  absent.Validate(14202);
  foreach(int build in new[]{0,-1,14190,14203}) {
   bool refused=false;
   try{correct.Validate(build);}catch(InvalidOperationException){refused=true;}
   check(refused,"Matching steam.inf cannot override invalid or unsupported engine build "+build);
  }
  BuildInfo duplicate=BuildInfo.Parse(new[]{"PatchVersion=1.42.0.2","PatchVersion=1.42.0.2"});
  bool duplicateRefused=false;
  try{duplicate.Validate(14202);}catch(InvalidOperationException){duplicateRefused=true;}
  check(duplicateRefused&&!duplicate.PatchBuild.HasValue&&duplicate.Status=="Duplicate PatchVersion",
   "Duplicate patch entries are rejected even when identical");
  foreach(string value in new[]{"1.41.9.0","1.42.0.3","1.42.02","0.0.0.0","x.42.0.2","1.42.0.2-beta"}) {
   bool refused=false;
   try{BuildInfo.Parse(new[]{"PatchVersion="+value}).Validate(14202);}catch(InvalidOperationException){refused=true;}
   check(refused,"Conflicting or malformed patch refused "+value);
  }
  check(Layout.SupportsSnapshot(14190,"fa24ed457f096f519d2cdbb95db55f4b7bc5c6df") && !Layout.SupportsSnapshot(14190,Layout.SourceCommit),
   "Legacy snapshot requires the exact V0.3.8 schema");
  Dictionary<string,object> manifest = new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(
   File.ReadAllText(Path.Combine(fixtures,"LAYOUT_14202.json")));
  check(Convert.ToInt32(manifest["build_number"],CultureInfo.InvariantCulture)==Layout.TargetBuild,
   "Layout target matches independently pinned dump build 14202");
  check((string)manifest["source_commit"]==Layout.SourceCommit,
   "Layout provenance matches the pinned 14202 dump commit");
  Dictionary<string,object> offsets=(Dictionary<string,object>)manifest["offsets"];
  Dictionary<string,object> candidates=(Dictionary<string,object>)manifest["non_schema_candidates"];
  BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
  foreach(KeyValuePair<string,object> entry in offsets) {
   FieldInfo field=typeof(Layout).GetField(entry.Key,flags);
   check(field!=null&&field.IsLiteral&&Convert.ToInt32(field.GetRawConstantValue(),CultureInfo.InvariantCulture)==
    Convert.ToInt32(entry.Value,CultureInfo.InvariantCulture),"Pinned 14202 schema/global: "+entry.Key);
  }
  foreach(KeyValuePair<string,object> entry in candidates) {
   FieldInfo field=typeof(Layout).GetField(entry.Key,flags);
   check(field!=null&&Convert.ToInt32(field.GetRawConstantValue(),CultureInfo.InvariantCulture)==
    Convert.ToInt32(entry.Value,CultureInfo.InvariantCulture),"Non-schema candidate retained with live validation: "+entry.Key);
  }
  bool covered=true;
  foreach(FieldInfo field in typeof(Layout).GetFields(flags))
   if(field.FieldType==typeof(int)&&field.Name!="TargetBuild")
    covered&=offsets.ContainsKey(field.Name)||candidates.ContainsKey(field.Name);
  check(covered&&offsets.Count==62&&candidates.Count==2,"Every layout offset has explicit provenance or candidate classification");
 }
}
