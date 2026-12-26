using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace RecoilProbe {
 internal sealed partial class MainForm : Form {
  private const TextFormatFlags PaintTextFlags=TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
   TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;

  private float PaintScale { get {return scale>0f?scale:1f;} }
  private int PaintPx(float value) {
   return (int)Math.Round(value*PaintScale);
  }
  private Rectangle PaintRect(float x,float y,float width,float height) {
   return Rectangle.FromLTRB(PaintPx(x),PaintPx(y),PaintPx(x+width),PaintPx(y+height));
  }
  private static int PaintMeasure(Graphics g,string text,Font font) {
   return TextRenderer.MeasureText(g,text,font,new Size(32767,32767),PaintTextFlags).Width;
  }
  private static void PaintLine(Graphics g,string text,Font font,Color color,Rectangle bounds,
   TextFormatFlags options=TextFormatFlags.EndEllipsis) {
   if(!String.IsNullOrEmpty(text) && bounds.Width>0 && bounds.Height>0)
    TextRenderer.DrawText(g,text,font,bounds,color,PaintTextFlags|options);
  }
  private void PaintHeading(Graphics g,string caption,Font font,float x,float y,float width) {
   Rectangle area=PaintRect(x,y,width,15);
   int offset=0;
   for(int i=0;i<caption.Length;i++) {
    string ch=caption[i].ToString();
    Rectangle slot=area;
    slot.X+=offset+PaintPx(.82f*i);
    slot.Width=area.Right-slot.X;
    if(ch!=" ") PaintLine(g,ch,font,Skin.Muted,slot,TextFormatFlags.Left);
    offset+=ch==" "?PaintPx(3.25f):PaintMeasure(g,ch,font);
   }
  }
  private void PaintFrame(Graphics g,RectangleF area,float radius,Color fill,Color outline) {
   float half=PaintScale*.5f;
   area.Inflate(-half,-half);
   using(GraphicsPath shape=Skin.Round(area,radius*PaintScale))
   using(SolidBrush brush=new SolidBrush(fill))
   using(Pen pen=new Pen(outline,PaintScale)) {
    g.FillPath(brush,shape);g.DrawPath(pen,shape);
   }
  }
  private void PaintBrand(Graphics g) {
   using(SolidBrush bg=new SolidBrush(Skin.Top))
    g.FillRectangle(bg,PaintRect(0,0,580,99));
   using(SolidBrush line=new SolidBrush(Color.FromArgb(49,52,59)))
    g.FillRectangle(line,PaintRect(0,99,580,1));
   Skin.Icon(g,"logo",PaintRect(22,16,34,24),Skin.Red);
   using(Font mark=Skin.Font(21*PaintScale,true))
   using(Font version=new Font("Consolas",12*PaintScale,FontStyle.Regular,GraphicsUnit.Pixel)) {
    Rectangle caption=PaintRect(66,0,280,55);
    PaintLine(g,"Recoil",mark,Skin.White,caption);
    caption.X+=PaintMeasure(g,"Recoil",mark);
    PaintLine(g,"Labs",mark,Skin.Red,caption);
    caption.X+=PaintMeasure(g,"Labs",mark)+PaintPx(12);
    caption.Y+=PaintPx(2);
    PaintLine(g,"v0.3.10",version,Skin.Muted,caption);
   }
  }
  private void PaintInstrument(Graphics g,float y,float h) {
   Rectangle box=PaintRect(22,y,536,h);
   PaintFrame(g,box,10,Skin.Raised,Skin.Border);
   GraphicsState before=g.Save();
   try {
    RectangleF inset=box;inset.Inflate(-PaintScale,-PaintScale);
    using(GraphicsPath mask=Skin.Round(inset,9*PaintScale))
     g.SetClip(mask,CombineMode.Intersect);
    using(GraphicsPath flare=new GraphicsPath()) {
     flare.AddEllipse(PaintRect(-37,y+h/2f-97,194,194));
     using(PathGradientBrush wash=new PathGradientBrush(flare)) {
      wash.CenterColor=Color.FromArgb(37,255,48,71);
      wash.SurroundColors=new Color[]{Color.FromArgb(0,255,48,71)};
      g.FillPath(wash,flare);
     }
    }
    using(LinearGradientBrush fade=new LinearGradientBrush(PaintRect(21,y,194,h),
      Color.FromArgb(22,255,120,140),Color.FromArgb(0,255,120,140),LinearGradientMode.Horizontal))
    using(Pen grid=new Pen(fade,PaintScale*.8f)) {
     for(int x=24;x<=204;x+=12)g.DrawLine(grid,PaintPx(x),box.Top,PaintPx(x),box.Bottom);
     for(float k=y+h/2f;k<y+h;k+=12) {
      g.DrawLine(grid,box.Left,PaintPx(k),PaintPx(210),PaintPx(k));
      if(k!=y+h/2f)g.DrawLine(grid,box.Left,PaintPx(2*y+h-k),PaintPx(210),PaintPx(2*y+h-k));
     }
    }
   } finally {g.Restore(before);}
   Skin.Icon(g,"crosshair",PaintRect(42,y+h/2f-18,36,36),Skin.Red);
   using(SolidBrush separator=new SolidBrush(Color.FromArgb(59,62,69))) {
    g.FillRectangle(separator,PaintRect(229,y+h/2f-21,1,42));
    g.FillRectangle(separator,PaintRect(398,y+h/2f-21,1,42));
   }
  }
  private void PaintStats(Graphics g,Font heading) {
   float y=page==0?117:111,h=page==0?75:67,cy=y+h/2f;
   PaintInstrument(g,y,h);
   string name=String.IsNullOrWhiteSpace(weaponText)?"Waiting":weaponText;
   string variant="";
   int split=name.IndexOf('\u00b7');
   if(split>0) {variant=name.Substring(split+1).Trim();name=name.Substring(0,split).TrimEnd();}
   bool twoLines=variant.Length>0;
   PaintHeading(g,"WEAPON",heading,95,cy-(twoLines?27:22),126);
   PaintHeading(g,"SENSITIVITY",heading,257,cy-22,133);
   PaintHeading(g,"GAME BUILD",heading,426,cy-22,126);
   using(Font value=Skin.Font(21*PaintScale,true)) {
    Rectangle weapon=PaintRect(95,cy-(twoLines?12:4),125,twoLines?24:28);
    if(twoLines || PaintMeasure(g,name,value)>weapon.Width) {
     using(Font shortValue=Skin.Font(17.5f*PaintScale,true))
      PaintLine(g,name,shortValue,Skin.White,weapon);
    } else PaintLine(g,name,value,Skin.White,weapon);
    if(twoLines)using(Font sub=Skin.Font(11.5f*PaintScale,false))
     PaintLine(g,variant,sub,Color.FromArgb(196,200,210),PaintRect(95,cy+11,125,16));
    PaintLine(g,String.IsNullOrWhiteSpace(sensText)?"\u2014":sensText,value,Skin.White,PaintRect(257,cy-4,132,28));
    PaintLine(g,String.IsNullOrWhiteSpace(buildText)?"\u2014":buildText,value,Skin.White,PaintRect(426,cy-4,123,28));
   }
  }
  private void PaintOutputFolder(Graphics g,Font heading,Font mono) {
   PaintHeading(g,"OUTPUT FOLDER",heading,22,283,270);
   PaintFrame(g,PaintRect(22,304,440,38),8,Skin.Deep,Skin.Border);
   Skin.Icon(g,"folder",PaintRect(35,314.5f,17,17),Color.FromArgb(147,153,166));
   PaintLine(g,folderText,mono,Color.FromArgb(197,201,210),PaintRect(63,304,388,38),
    TextFormatFlags.PathEllipsis | TextFormatFlags.EndEllipsis);
  }
  private void PaintConversion(Graphics g,Font heading,Font mono,Font small) {
   PaintHeading(g,"INPUT FILE",heading,22,110,240);
   PaintFrame(g,PaintRect(22,131,408,36),8,Skin.Deep,Skin.Border);
   Skin.Icon(g,"file",PaintRect(35,140.5f,17,17),Skin.Muted);
   Rectangle bounds=PaintRect(63,131,355,36);
   if(String.IsNullOrWhiteSpace(fileText))
    PaintLine(g,"Drop an AMC, ZIP, CSV or JSON file here",small,Skin.Muted,bounds);
   else PaintLine(g,fileText,mono,Skin.White,bounds,TextFormatFlags.PathEllipsis | TextFormatFlags.EndEllipsis);
   PaintHeading(g,"ORIGINAL SENSITIVITY",heading,22,177,263);
   PaintHeading(g,"TARGET SENSITIVITY",heading,295,177,263);
   PaintFrame(g,PaintRect(22,197,263,36),8,Skin.Deep,Skin.Border);
   bool editing=target!=null && !target.IsDisposed && !target.ReadOnly && target.Focused;
   PaintFrame(g,PaintRect(295,197,263,36),8,Skin.Deep,editing?Skin.Red:Skin.Border);
   PaintHeading(g,"EXPORT FORMAT",heading,22,271,250);
  }
  private void PaintFooter(Graphics g,Font small) {
   using(SolidBrush b=new SolidBrush(Color.FromArgb(21,23,27)))
    g.FillRectangle(b,PaintRect(0,406,580,30));
   using(SolidBrush b=new SolidBrush(Color.FromArgb(46,48,55)))
    g.FillRectangle(b,PaintRect(0,406,580,1));
   if(!String.IsNullOrWhiteSpace(statusText)) {
    Color color=statusError?Color.FromArgb(255,117,131):Color.FromArgb(206,210,218);
    Skin.Icon(g,statusError?"report":"activity",PaintRect(22,413,16,16),statusError?Skin.Red:Skin.Muted);
    string message=statusText.Replace("\r\n"," \u00b7 ").Replace('\r',' ').Replace('\n',' ').Trim();
    PaintLine(g,message,small,color,PaintRect(46,406,512,29));return;
   }
   if(page==2) {
    Skin.Icon(g,"swap",PaintRect(22,413,16,16),Skin.Muted);
    PaintLine(g,"File conversion",small,Skin.Muted,PaintRect(46,406,260,29));
   } else {
    Color led=connected?Skin.Green:Skin.Muted;
    using(SolidBrush halo=new SolidBrush(Color.FromArgb(22,led)))
     g.FillEllipse(halo,PaintRect(19,414,13,13));
    using(SolidBrush dot=new SolidBrush(led))
     g.FillEllipse(dot,PaintRect(22,417,7,7));
    PaintLine(g,connected?"CS2 connected":"Waiting for CS2",small,Color.FromArgb(206,210,218),PaintRect(37,406,111,29));
    if(connected) {
     using(SolidBrush separator=new SolidBrush(Skin.Border))
      g.FillRectangle(separator,PaintRect(137,415,1,12));
     PaintLine(g,"Offline practice",small,Skin.Muted,PaintRect(151,406,220,29));
    }
   }
   if(connected || page==2 || busy) {
    string label=busy?"Working\u2026":"Ready";
    int width=PaintMeasure(g,label,small);
    int x=PaintPx(558)-width;
    Skin.Icon(g,"activity",new Rectangle(x-PaintPx(22),PaintPx(413),PaintPx(15),PaintPx(15)),Skin.Muted);
    PaintLine(g,label,small,Skin.Muted,new Rectangle(x,PaintPx(406),width+PaintPx(2),PaintPx(29)));
   }
  }
  protected override void OnPaint(PaintEventArgs e) {
   Graphics g=e.Graphics;
   GraphicsState state=g.Save();
   try {
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
    using(Font heading=new Font("Segoe UI Semibold",11*PaintScale,FontStyle.Regular,GraphicsUnit.Pixel))
    using(Font small=Skin.Font(12*PaintScale,false))
    using(Font mono=new Font("Consolas",12.5f*PaintScale,FontStyle.Regular,GraphicsUnit.Pixel)) {
     if(e.ClipRectangle.Top<PaintPx(101)) PaintBrand(g);
     if(e.ClipRectangle.Top<PaintPx(345) && e.ClipRectangle.Bottom>PaintPx(100)) {
      if(page==2)PaintConversion(g,heading,mono,small);
      else {
       PaintStats(g,heading);
       if(page==0)PaintHeading(g,"EXPORT FORMAT",heading,22,205,240);
       PaintOutputFolder(g,heading,mono);
      }
     }
     if(e.ClipRectangle.Bottom>=PaintPx(406))PaintFooter(g,small);
    }
    RectangleF outline=ClientRectangle;
    outline.Inflate(-PaintScale*.5f,-PaintScale*.5f);
    if(outline.Width>1 && outline.Height>1)
     using(GraphicsPath window=Skin.Round(outline,15*PaintScale))
     using(Pen border=new Pen(Color.FromArgb(59,62,70),PaintScale))
      g.DrawPath(border,window);
   } finally { g.Restore(state); }
   base.OnPaint(e);
  }
 }
}
