using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace RecoilProbe {
 internal sealed class RecoilPoint {
  internal double Tick, ObservedMs, Pitch, Yaw, PitchVelocity, YawVelocity;
  internal int Shot;
 }
 internal sealed class AmcResult {
  public string AmcPath, ReportPath, Weapon, SourcePath;
  public int Shots, MoveCommands, OriginalMoveCommands, AntiRepeatMs = 30000, TotalX, TotalY;
  public int SmoothingStepMs = 10, MoveRCommandCostMs;
  public bool CommandTimingMeasured = false;
  public string CommandTimingConvention = "Delay-only legacy timeline; command runtime is not measured.";
  public string SourceKind = "CSV/JSON", ReleaseTimingSource = "Native last-shot time plus median shot cycle";
  public double SourceSensitivity, TargetSensitivity, ActiveDurationMs, MaximumTimingResidualMs;
  public bool WeaponAndSensitivityAutomaticallyRead, InstantaneousRecoilVerified = false;
  public bool DeterministicRecoilStateDirectlyRead, BallisticTrajectoryDirectlyRead, ServerSpreadIncluded;
  public RecoilDynamicsFit Dynamics;
  public WeaponSnapshot NoFireInput;
  public bool RecoilSequenceReconstructed, CurrentEngineAlgorithmVerified;
  public string Method = "Direct game-memory recoil state replay: angle, angular velocity and native tick are fitted to the recording, integrated at 1/128 second, bounded to monotonic moderate progress and emitted around 10ms; every recorded shot anchor remains exact.";
  public string Assumptions = "m_pitch=0.022; m_yaw=0.022; weapon_recoil_scale=2.0; game_tick_hz=64; deterministic recoil only; random spread is not compensated; MoveR uses raw mouse counts.";
 }
 internal static class AmcConverter {
  private sealed class Group {
   internal Dictionary<string,int> Counts = new Dictionary<string,int>();
   internal Dictionary<string,Sample> States = new Dictionary<string,Sample>();
   internal double FirstTime = Double.PositiveInfinity;
   internal int Shot;
   internal void Add(Sample sample) {
    if (Shot != 0 && Shot != sample.shots_fired)
     throw new InvalidOperationException("A recoil tick matches more than one shot number.");
    Shot = sample.shots_fired; FirstTime = Math.Min(FirstTime,sample.observed_ms);
    string state = sample.predictable_angle.pitch.ToString("R",CultureInfo.InvariantCulture) + "/" +
     sample.predictable_angle.yaw.ToString("R",CultureInfo.InvariantCulture) + "/" +
     sample.predictable_velocity.pitch.ToString("R",CultureInfo.InvariantCulture) + "/" +
     sample.predictable_velocity.yaw.ToString("R",CultureInfo.InvariantCulture);
    if (!Counts.ContainsKey(state)) { Counts.Add(state,0); States.Add(state,sample); }
    Counts[state]++;
   }
   internal Sample Stable() {
    string best=null;int count=0;
    foreach(KeyValuePair<string,int> pair in Counts)
     if(pair.Value>count) {best=pair.Key;count=pair.Value;}
    return States[best];
   }
  }
  internal static List<RecoilPoint> Points(RecordingData data) {
   if(data==null || data.Samples.Count<2)throw new InvalidOperationException("Insufficient recording data.");
   object captureMode;
   if(data.Metadata.TryGetValue("capture_mode",out captureMode)&&
    System.Convert.ToString(captureMode,CultureInfo.InvariantCulture)=="AMC_EXECUTION_TEST")
    throw new InvalidOperationException("This recording is an AMC execution test and cannot be converted into a new recoil pattern.");
   Dictionary<string,Group> groups=new Dictionary<string,Group>();
   uint hash=0; bool sawPress=false; int previousPositive=0;
   Vector eye=null;
   foreach(Sample s in data.Samples) {
    if(s.left_down && s.observed_ms>=0)sawPress=true;
    if(!sawPress || s.shots_fired<=0) {
     if(sawPress && previousPositive>1 && s.left_down)
      throw new InvalidOperationException("The shot counter reset during the spray.");
     continue;
    }
    previousPositive=Math.Max(previousPositive,s.shots_fired);
    if(s.weapon_hash!=0) {
     if(hash==0)hash=s.weapon_hash;
     else if(hash!=s.weapon_hash)throw new InvalidOperationException("The weapon hash changed during the recording.");
    }
    if(s.unpredictable_angle!=null && (Math.Abs(s.unpredictable_angle.pitch)>0.001 ||
     Math.Abs(s.unpredictable_angle.yaw)>0.001 || Math.Abs(s.unpredictable_angle.roll)>0.001))
     throw new InvalidOperationException("External aim punch detected. Record again without taking damage.");
    if(s.eye_angle!=null) {
     if(eye==null)eye=s.eye_angle;
     else if(Math.Abs(DeltaAngle(s.eye_angle.pitch,eye.pitch))>0.02 ||
      Math.Abs(DeltaAngle(s.eye_angle.yaw,eye.yaw))>0.02)
      throw new InvalidOperationException("The mouse or view moved during the spray. Keep the mouse still and try again.");
    }
    if(s.predictable_tick<=0 || s.predictable_tick_fraction<0 || s.predictable_tick_fraction>=1)
     throw new InvalidOperationException("Invalid recoil tick.");
    string key=s.predictable_tick.ToString(CultureInfo.InvariantCulture)+"/"+
     s.predictable_tick_fraction.ToString("R",CultureInfo.InvariantCulture);
    Group group;
    if(!groups.TryGetValue(key,out group)){group=new Group();groups.Add(key,group);}
    group.Add(s);
   }
   List<RecoilPoint> points=new List<RecoilPoint>();
   foreach(Group group in groups.Values) {
    Sample s=group.Stable();
    points.Add(new RecoilPoint {Tick=s.predictable_tick+(double)s.predictable_tick_fraction,
     ObservedMs=group.FirstTime,Pitch=s.predictable_angle.pitch,Yaw=s.predictable_angle.yaw,
     PitchVelocity=s.predictable_velocity.pitch,YawVelocity=s.predictable_velocity.yaw,Shot=group.Shot});
   }
   points.Sort(delegate(RecoilPoint a,RecoilPoint b){return a.Tick.CompareTo(b.Tick);});
   if(points.Count<2)throw new InvalidOperationException("At least two shots from the same spray are required.");
   if(points.Count>1000)throw new InvalidOperationException("Too many shots in one recording.");
   if(points[0].Shot!=1 || Math.Abs(points[0].Pitch)>0.02 || Math.Abs(points[0].Yaw)>0.02)
    throw new InvalidOperationException("Missing first shot or recoil reset. Wait for recoil to reset and try again.");
   for(int i=0;i<points.Count;i++) {
    if(points[i].Shot!=i+1)
     throw new InvalidOperationException("A shot update is missing. AMC export stopped to avoid adding unrecorded shots.");
    if(i>0) {
     double delta=(points[i].Tick-points[i-1].Tick)*15.625;
     if(delta<20 || delta>2000)
      throw new InvalidOperationException("Unexpected interval between shots.");
    }
   }
   double duration=(points[points.Count-1].Tick-points[0].Tick)*15.625;
   if(duration>20000)throw new InvalidOperationException("The spray exceeds the 20-second limit.");
   return points;
  }
  private static double DeltaAngle(double a,double b) {
   double delta=(a-b)%360; if(delta>180)delta-=360;if(delta< -180)delta+=360;return delta;
  }
  internal static int Round(double value) {
   if(Double.IsNaN(value)||Double.IsInfinity(value)||Math.Abs(value)>10000000)
    throw new InvalidOperationException("AMC movement is out of range.");
   return checked((int)Math.Round(value,MidpointRounding.AwayFromZero));
  }
  internal static void Delay(List<string> commands,int ms) {
   if(ms<0)throw new InvalidOperationException("Invalid AMC timeline.");
   while(ms>0){int step=Math.Min(999,ms);commands.Add("Delay "+step+" ms");ms-=step;}
  }
  internal static void Move(List<string> commands,int dx,int dy,AmcResult result) {
   // Large deltas use consecutive AMC-range chunks; ScheduledMove budgets each command cost.
   while(dx!=0 || dy!=0) {
    int x=Math.Max(-127,Math.Min(127,dx)),y=Math.Max(-127,Math.Min(127,dy));
    commands.Add("MoveR "+x+" "+y);result.MoveCommands++;dx-=x;dy-=y;
    if(result.MoveCommands>10000)throw new InvalidOperationException("Too many AMC commands.");
   }
  }
  internal const int SmoothStepMs = 10;
  internal const string CompensatedTimingConvention =
   "1 ms per MoveR convention from the user's working AMC Fusion Recorder capture; a playback assumption, not a hardware timing measurement.";
  internal static void ScheduledMove(List<string> commands,int time,int dx,int dy,
   ref int lastTime,AmcResult result) {
   if(dx==0&&dy==0)return;
   if(result.MoveRCommandCostMs<0||result.MoveRCommandCostMs>1)
    throw new InvalidOperationException("Unsupported MoveR cost. Use 0 or 1 ms.");
   long magnitude=Math.Max(Math.Abs((long)dx),Math.Abs((long)dy));
   long chunks=(magnitude+126)/127;
   if(chunks>10000-result.MoveCommands)
    throw new InvalidOperationException("Too many AMC commands.");
   long wait=(long)time-lastTime-chunks*result.MoveRCommandCostMs;
   if(wait<0||wait>Int32.MaxValue)
    throw new InvalidOperationException("The MoveR commands exceed the available time. No extra delay was added.");
   Delay(commands,(int)wait);
   Move(commands,dx,dy,result);
   lastTime=time;
  }
  private static void Segment(List<string> commands,int fromTime,int toTime,
   double fromX,double fromY,double toX,double toY,
   ref int lastTime,ref int lastX,ref int lastY,AmcResult result) {
   if(toTime<fromTime)throw new InvalidOperationException("Invalid AMC timeline.");
   int span=toTime-fromTime;
   int parts=Math.Max(1,(span+SmoothStepMs-1)/SmoothStepMs);
   for(int part=1;part<=parts;part++) {
    double f=part/(double)parts;
    int time=fromTime+Round(span*f);
    int x=Round(part==parts?toX:fromX+(toX-fromX)*f);
    int y=Round(part==parts?toY:fromY+(toY-fromY)*f);
    int dx=x-lastX,dy=y-lastY;
    if(dx==0&&dy==0)continue;
    ScheduledMove(commands,time,dx,dy,ref lastTime,result);
    lastX=x;lastY=y;
   }
  }
  private static void DynamicsSegment(List<string> commands,int fromTime,int toTime,
   RecoilPoint from,RecoilPoint to,RecoilDynamicsFit fit,double scale,
   ref int lastTime,ref int lastX,ref int lastY,AmcResult result) {
   if(toTime<=fromTime)throw new InvalidOperationException("Invalid internal recoil timeline.");
   int span=toTime-fromTime;
   int parts=Math.Max(1,(span+SmoothStepMs-1)/SmoothStepMs);
   double previousPitch=from.Pitch,previousYaw=from.Yaw;
   for(int part=1;part<=parts;part++) {
    double fraction=part/(double)parts,pitch,yaw;
    RecoilDynamics.EvaluateCorrected(from,to,fraction,fit,out pitch,out yaw);
    pitch=BoundProgress(pitch,from.Pitch,to.Pitch,fraction);
    yaw=BoundProgress(yaw,from.Yaw,to.Yaw,fraction);
    pitch=to.Pitch>=from.Pitch?Math.Max(previousPitch,Math.Min(to.Pitch,pitch)):
     Math.Min(previousPitch,Math.Max(to.Pitch,pitch));
    yaw=to.Yaw>=from.Yaw?Math.Max(previousYaw,Math.Min(to.Yaw,yaw)):
     Math.Min(previousYaw,Math.Max(to.Yaw,yaw));
    if(part==parts){pitch=to.Pitch;yaw=to.Yaw;}
    previousPitch=pitch;previousYaw=yaw;
    int time=fromTime+Round(span*fraction),x=Round(yaw*scale),y=Round(-pitch*scale);
    int dx=x-lastX,dy=y-lastY;
    if(dx==0&&dy==0)continue;
    ScheduledMove(commands,time,dx,dy,ref lastTime,result);
    lastX=x;lastY=y;
   }
  }
  private static double BoundProgress(double value,double from,double to,double fraction) {
   double delta=to-from;if(Math.Abs(delta)<0.0000000001)return to;
   double progress=(value-from)/delta;
   double low=Math.Max(0,fraction-0.05),high=Math.Min(1,fraction+0.05);
   progress=Math.Max(low,Math.Min(high,progress));return from+delta*progress;
  }
  internal static AmcResult Convert(RecordingData data,string output,double targetSensitivity) {
   if(!IdentityReader.ValidSensitivity(targetSensitivity))
    throw new InvalidOperationException("Invalid target sensitivity.");
   List<RecoilPoint> points=Points(data);
   AmcResult result=new AmcResult {Weapon=data.WeaponName,Shots=points.Count,
    SourcePath=data.SourcePath,SourceSensitivity=data.Sensitivity,TargetSensitivity=targetSensitivity,
    WeaponAndSensitivityAutomaticallyRead=data.AutomaticIdentity,SourceKind="CS2_INTERNAL_RECOIL_STATE",
    DeterministicRecoilStateDirectlyRead=true,BallisticTrajectoryDirectlyRead=false,ServerSpreadIncluded=false,
    MoveRCommandCostMs=1,CommandTimingConvention=CompensatedTimingConvention};
   result.Dynamics=RecoilDynamics.Fit(points);
   List<string> commands=new List<string>();commands.Add("LeftDown 1");
   double firstTime=points[0].ObservedMs,firstTick=points[0].Tick;
   if(firstTime<0 || firstTime>2000)throw new InvalidOperationException("Invalid first-shot timestamp.");
   double scale=2.0/(targetSensitivity*0.022);
   int lastTime=0,lastX=0,lastY=0;
   List<double> gaps=new List<double>();
   for(int i=0;i<points.Count;i++) {
    double nativeTime=firstTime+(points[i].Tick-firstTick)*15.625;
    result.MaximumTimingResidualMs=Math.Max(result.MaximumTimingResidualMs,
     Math.Abs(nativeTime-points[i].ObservedMs));
    if(i==0)continue;
    gaps.Add((points[i].Tick-points[i-1].Tick)*15.625);
    int from=Round(firstTime+(points[i-1].Tick-firstTick)*15.625);
    int to=Round(firstTime+(points[i].Tick-firstTick)*15.625);
    DynamicsSegment(commands,from,to,points[i-1],points[i],result.Dynamics,scale,
     ref lastTime,ref lastX,ref lastY,result);
   }
   if(result.MaximumTimingResidualMs>30)
    throw new InvalidOperationException("Recorded times differ too much from game ticks. Record again.");
   gaps.Sort();double cycle=gaps[gaps.Count/2];
   int end=Round(firstTime+(points[points.Count-1].Tick-firstTick)*15.625+cycle);
   Sample finalSample=data.Samples[data.Samples.Count-1];
   if(!finalSample.left_down&&finalSample.observed_ms>=0) {
    int release=Round(finalSample.observed_ms);
    if(release<lastTime||release>20000)
     throw new InvalidOperationException("Release time is inconsistent with the recording.");
    end=release;result.ReleaseTimingSource="Observed left-button release";
   }
   Delay(commands,end-lastTime);commands.Add("LeftUp 1");Delay(commands,30000);
   result.TotalX=lastX;result.TotalY=lastY;result.ActiveDurationMs=end;
   return Save(result,commands,output);
  }
  internal static AmcResult Smooth(AmcInput data,string output,double targetSensitivity) {
   if(data==null||data.Anchors.Count==0)throw new InvalidOperationException("Insufficient AMC data.");
   if(!IdentityReader.ValidSensitivity(targetSensitivity))
    throw new InvalidOperationException("Invalid target sensitivity.");
   AmcResult result=new AmcResult {Weapon=data.WeaponName,SourceKind="AMC",
    SourcePath=data.SourcePath,SourceSensitivity=data.Sensitivity,TargetSensitivity=targetSensitivity,
    OriginalMoveCommands=data.MoveCommands,ReleaseTimingSource="Original AMC LeftUp time",
    MoveRCommandCostMs=data.MoveRCommandCostMs,CommandTimingConvention=data.CommandTimingConvention,
    Method="Existing AMC cumulative positions resampled around 10ms; every original timed anchor retained. First movement kept at its original time.",
    Assumptions="Existing AMC raw mouse counts; sensitivity from its header; no new game-memory verification. Cumulative rounding avoids drift."};
   List<string> commands=new List<string>();commands.Add("LeftDown 1");
   double ratio=data.Sensitivity/targetSensitivity;
   int lastTime=0,lastX=0,lastY=0;
   MouseAnchor first=data.Anchors[0];
   // An AMC has no recorded zero-recoil timestamp: do not guess its initial ramp.
   Segment(commands,first.Time,first.Time,first.X*ratio,first.Y*ratio,first.X*ratio,first.Y*ratio,
    ref lastTime,ref lastX,ref lastY,result);
   for(int i=1;i<data.Anchors.Count;i++) {
    MouseAnchor a=data.Anchors[i-1],b=data.Anchors[i];
    Segment(commands,a.Time,b.Time,a.X*ratio,a.Y*ratio,b.X*ratio,b.Y*ratio,
     ref lastTime,ref lastX,ref lastY,result);
   }
   Delay(commands,data.ReleaseTime-lastTime);commands.Add("LeftUp 1");Delay(commands,data.TailMs);
   result.TotalX=lastX;result.TotalY=lastY;result.ActiveDurationMs=data.ReleaseTime;
   return Save(result,commands,output);
  }
  internal static AmcResult Save(AmcResult result,List<string> commands,string output) {
   if(result.MoveRCommandCostMs<0||result.MoveRCommandCostMs>1)
    throw new InvalidOperationException("Unsupported MoveR cost. Use 0 or 1 ms.");
   string path=Path.GetFullPath(output);
   if(!String.Equals(Path.GetExtension(path),".amc",StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("The output file must have an .amc extension.");
   result.AmcPath=path;result.ReportPath=Path.ChangeExtension(path,".report.json");
   if(File.Exists(path)||File.Exists(result.ReportPath))
    throw new InvalidOperationException("The output file already exists. Choose a new name.");
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   // Finish the report in memory before creating output files.
   string report=RecordingIO.Serializer().Serialize(result);
   using(MemoryStream bytes=new MemoryStream()) {
    XmlWriterSettings settings=new XmlWriterSettings {Encoding=Encoding.Unicode,Indent=true,
     NewLineChars="\r\n",NewLineHandling=NewLineHandling.Replace};
    using(XmlWriter writer=XmlWriter.Create(bytes,settings)) {
     writer.WriteStartDocument();writer.WriteStartElement("Root");writer.WriteStartElement("DefaultMacro");
     writer.WriteElementString("Major","");
     writer.WriteElementString("Description",result.Weapon+" · SENS "+
      result.TargetSensitivity.ToString("0.000###",CultureInfo.InvariantCulture)+" · SMOOTH 10 ms · NOT VERIFIED IN GAME");
     writer.WriteElementString("Comment","MoveRCommandCostMs="+result.MoveRCommandCostMs.ToString(CultureInfo.InvariantCulture)+
      "; "+result.CommandTimingConvention+" "+result.Method+" "+result.Assumptions+
      " Source: "+(result.SourcePath==null?"recording":Path.GetFileName(result.SourcePath))+
      ". Source kind: "+result.SourceKind+". Weapon/sensitivity automatically read: "+result.WeaponAndSensitivityAutomaticallyRead+
      ". 30000ms tail delays repetition of the active invocation; a new press can start a new run.");
     writer.WriteStartElement("GUIOption");writer.WriteElementString("RepeatType","1");writer.WriteEndElement();
     writer.WriteStartElement("KeyUp");writer.WriteElementString("Syntax","LeftUp 1\r\n");writer.WriteEndElement();
     writer.WriteStartElement("KeyDown");writer.WriteElementString("Syntax",String.Join("\r\n",commands.ToArray())+"\r\n");
     writer.WriteEndElement();writer.WriteElementString("Software","Counter-Strike 2");
     writer.WriteEndElement();writer.WriteEndElement();writer.WriteEndDocument();
    }
    byte[] content=bytes.ToArray();
    using(FileStream file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
     file.Write(content,0,content.Length);
   }
   try {
    using(FileStream stream=new FileStream(result.ReportPath,FileMode.CreateNew,FileAccess.Write))
    using(StreamWriter writer=new StreamWriter(stream,new UTF8Encoding(false)))writer.Write(report);
   } catch { if(File.Exists(path))File.Delete(path);throw; }
   return result;
  }
  internal static string SuggestedFileName(AmcInput data,double sensitivity) {
   return data.WeaponName+"_SMOOTH_SENS_"+sensitivity.ToString("0.000###",CultureInfo.InvariantCulture)+"_"+
    DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture)+".amc";
  }
  internal static string SuggestedFileName(RecordingData data,double sensitivity) {
   string name=System.Text.RegularExpressions.Regex.Replace(data.WeaponName,@"[^A-Za-z0-9_-]","_");
   if(name.Length>40)name=name.Substring(0,40);
   return name+"_MEMORY_TEST_SENS_"+sensitivity.ToString("0.000###",CultureInfo.InvariantCulture)+"_"+
    DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff",CultureInfo.InvariantCulture)+".amc";
  }
 }
}
