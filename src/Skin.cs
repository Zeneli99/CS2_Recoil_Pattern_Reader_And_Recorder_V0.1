using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RecoilProbe {
 internal static class Skin {
  internal static readonly Color Bg = Color.FromArgb(25,27,32);
  internal static readonly Color Top = Color.FromArgb(20,22,26);
  internal static readonly Color Raised = Color.FromArgb(34,37,43);
  internal static readonly Color Deep = Color.FromArgb(20,22,26);
  internal static readonly Color Border = Color.FromArgb(55,58,66);
  internal static readonly Color Red = Color.FromArgb(255,69,86);
  internal static readonly Color White = Color.FromArgb(247,248,251);
  internal static readonly Color Muted = Color.FromArgb(166,171,182);
  internal static readonly Color Green = Color.FromArgb(72,217,150);

  internal static Font Font(float pixels, bool bold) {
   return new Font("Segoe UI",pixels,bold ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel);
  }

  // Callers own returned paths and fonts. Units are physical pixels.
  internal static GraphicsPath Round(RectangleF box,float radius) {
   GraphicsPath p=new GraphicsPath();
   if(box.Width<=0 || box.Height<=0) return p;
   float d=Math.Min(Math.Min(box.Width,box.Height),radius*2f);
   if(d<1f) { p.AddRectangle(box); return p; }
   p.AddArc(box.Left,box.Top,d,d,180,90);
   p.AddArc(box.Right-d,box.Top,d,d,270,90);
   p.AddArc(box.Right-d,box.Bottom-d,d,d,0,90);
   p.AddArc(box.Left,box.Bottom-d,d,d,90,90);
   p.CloseFigure();
   return p;
  }

  private static void Stroke(Graphics g,Pen pen,params float[] xy) {
   PointF[] points=new PointF[xy.Length/2];
   for(int i=0;i<points.Length;i++) points[i]=new PointF(xy[2*i],xy[2*i+1]);
   g.DrawLines(pen,points);
  }

  private static void Logo(Graphics g,RectangleF box) {
   g.TranslateTransform(box.X,box.Y);
   g.ScaleTransform(box.Width/35f,box.Height/24f);
   Color[] shades={Color.FromArgb(193,40,65),Color.FromArgb(236,48,73),Red};
   for(int i=0;i<3;i++) {
    float x=9.2f*i, y=12-6*i, slant=(24-y)*.44f;
    using(SolidBrush b=new SolidBrush(shades[i]))
     g.FillPolygon(b,new PointF[] {new PointF(x,24),new PointF(x+slant,y),
      new PointF(x+slant+6,y),new PointF(x+6,24)});
   }
  }

  // A single vector set keeps strokes aligned at all Windows display scales.
  internal static void Icon(Graphics g,string name,RectangleF box,Color color) {
   if(String.IsNullOrEmpty(name) || box.Width<=0 || box.Height<=0)return;
   GraphicsState state=g.Save();
   try {
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    if(name=="logo") {Logo(g,box);return;}
    float width=Math.Min(box.Width,box.Height);
    g.TranslateTransform(box.X+(box.Width-width)*.5f,box.Y+(box.Height-width)*.5f);
    g.ScaleTransform(width/24f,width/24f);
    using(Pen p=new Pen(color,name=="crosshair"?1.45f:Math.Max(1.9f,24f/width)))
    using(SolidBrush b=new SolidBrush(color)) {
     p.StartCap=p.EndCap=LineCap.Round;
     p.LineJoin=LineJoin.Round;
     switch(name) {
      case "scan":
       Stroke(g,p,3,8,3,5,5,3,8,3); Stroke(g,p,16,3,19,3,21,5,21,8);
       Stroke(g,p,3,16,3,19,5,21,8,21); Stroke(g,p,16,21,19,21,21,19,21,16);
       g.DrawLine(p,5,12,19,12); break;
      case "record":
       g.DrawEllipse(p,2.5f,2.5f,19,19); g.FillEllipse(b,8,8,8,8); break;
      case "swap":
       Stroke(g,p,3,7,21,7,17,3); Stroke(g,p,21,17,3,17,7,21); break;
      case "file": case "report": case "code":
       Stroke(g,p,13.5f,2,5,2,4,3,4,21,5,22,19,22,20,21,20,8.5f,13.5f,2);
       Stroke(g,p,13.5f,2,13.5f,8.5f,20,8.5f);
       if(name=="code") {
        p.Width=1.7f;
        Stroke(g,p,10,12,7.5f,14.5f,10,17); Stroke(g,p,14,12,16.5f,14.5f,14,17);
       } else {
        g.DrawLine(p,8,8,9,8); g.DrawLine(p,8,12.5f,16,12.5f); g.DrawLine(p,8,17,15,17);
       }
       break;
      case "download":
       p.Width=2.2f; Stroke(g,p,3,15,3,19,4.5f,20.5f,19.5f,20.5f,21,19,21,15);
       g.DrawLine(p,12,3,12,15); Stroke(g,p,7,10,12,15,17,10); break;
      case "folder": case "open":
       Stroke(g,p,3,20,2,19,2,5,3,4,9,4,11.5f,6.5f,19.5f,6.5f,21,8);
       if(name=="open") Stroke(g,p,3,20,6,11,22,11,19,20,3,20);
       else Stroke(g,p,21,8,21,18.5f,19.5f,20,3,20);
       break;
      case "more":
       for(int i=0;i<3;i++)g.FillEllipse(b,3.25f+i*7,10.25f,3.5f,3.5f); break;
      case "crosshair":
       g.DrawEllipse(p,3,3,18,18);
       g.DrawLine(p,12,1,12,6); g.DrawLine(p,12,18,12,23);
       g.DrawLine(p,1,12,6,12); g.DrawLine(p,18,12,23,12);
       g.FillEllipse(b,10.4f,10.4f,3.2f,3.2f); break;
      case "activity":
       Stroke(g,p,2,12,7,12,10,3,14,21,17,12,22,12); break;
      case "minus": g.DrawLine(p,4,12,20,12); break;
      case "close": g.DrawLine(p,5,5,19,19); g.DrawLine(p,19,5,5,19); break;
      case "check": p.Width=2.75f; Stroke(g,p,4,12,9,17,20,6);break;
      case "stop":
       using(GraphicsPath square=Round(new RectangleF(4.5f,4.5f,15,15),2))g.FillPath(b,square);
       break;
      case "play":
       g.FillPolygon(b,new PointF[] {new PointF(5,3),new PointF(21,12),new PointF(5,21)});break;
     }
    }
   } finally {g.Restore(state);}
  }
 }

 // This is still a native Button. The form owns selection and click behavior.
 internal sealed class SkinButton : Button {
  private string kind="",glyph="",detail="",shortcut="";
  private bool chosen,hover,mousePressed,keyPressed;
  private float factor=1f;
  private const TextFormatFlags TextFlags=TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
   TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
  private static readonly Color Pale=Color.FromArgb(199,203,213);
  private static readonly Color Warm=Color.FromArgb(48,32,39);
  private static readonly Color RedLine=Color.FromArgb(239,67,88);
  private static readonly Color HoverFace=Color.FromArgb(42,45,52);
  private static readonly Color HoverBorder=Color.FromArgb(85,89,99);

  public string Kind {get{return kind;}set{SetString(ref kind,value);}}
  public string Glyph {get{return glyph;}set{SetString(ref glyph,value);}}
  public string Detail {get{return detail;}set{SetString(ref detail,value);}}
  public string Shortcut {get{return shortcut;}set{SetString(ref shortcut,value);}}
  public bool Chosen {get{return chosen;}set{if(chosen!=value){chosen=value;Invalidate();}}}
  public float ScaleFactor {
   get{return factor;}
   set{if(value>0 && !Single.IsInfinity(value) && factor!=value){factor=value;Invalidate();}}
  }
  private void SetString(ref string field,string value) {
   value=value??"";
   if(value!=field){field=value;Invalidate();}
  }
  internal SkinButton() {
   FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
   SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.ResizeRedraw |
    ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer,true);
   UseVisualStyleBackColor=false;UseMnemonic=false;Cursor=Cursors.Hand;
   ForeColor=Skin.White;TabStop=true;Margin=System.Windows.Forms.Padding.Empty;
  }
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){
   if(e.Button==MouseButtons.Left){mousePressed=true;Invalidate();}base.OnMouseDown(e);
  }
  protected override void OnMouseUp(MouseEventArgs e){mousePressed=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnMouseCaptureChanged(EventArgs e){
   if(!Capture){mousePressed=false;Invalidate();}base.OnMouseCaptureChanged(e);
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.KeyCode==Keys.Space){keyPressed=true;Invalidate();}base.OnKeyDown(e);
  }
  protected override void OnKeyUp(KeyEventArgs e){
   if(e.KeyCode==Keys.Space){keyPressed=false;Invalidate();}base.OnKeyUp(e);
  }
  protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
  protected override void OnLostFocus(EventArgs e){keyPressed=false;Invalidate();base.OnLostFocus(e);}
  protected override void OnEnabledChanged(EventArgs e){
   hover=mousePressed=keyPressed=false;Invalidate();base.OnEnabledChanged(e);
  }
  protected override void OnTextChanged(EventArgs e){Invalidate();base.OnTextChanged(e);}

  private bool Hot { get {return Enabled && hover;} }
  private bool Down {get {return Enabled && (keyPressed || (hover && mousePressed));}}
  private int Px(float units){return (int)Math.Round(units*factor,MidpointRounding.AwayFromZero);}
  private int Mid(int size){return (Height-size)/2;}
  private Font Semi(float units){return new Font("Segoe UI Semibold",units*factor,FontStyle.Regular,GraphicsUnit.Pixel);}
  private Color Tone(Color c) {
   if(Enabled)return c;
   return Color.FromArgb((c.R+Skin.Bg.R)/2,(c.G+Skin.Bg.G)/2,(c.B+Skin.Bg.B)/2);
  }
  private static int Measure(Graphics g,string text,Font font) {
   if(String.IsNullOrEmpty(text))return 0;
   return TextRenderer.MeasureText(g,text,font,new Size(32767,32767),TextFlags).Width;
  }
  private static void Label(Graphics g,string text,Font font,Rectangle bounds,Color color,bool centered) {
   if(bounds.Width<=0 || bounds.Height<=0 || String.IsNullOrEmpty(text))return;
   TextFormatFlags fmt=TextFlags|TextFormatFlags.EndEllipsis;
   if(centered)fmt|=TextFormatFlags.HorizontalCenter;
   TextRenderer.DrawText(g,text,font,bounds,color,fmt);
  }
  private static void Face(Graphics g,RectangleF r,float radius,Color fill,Color stroke,float line) {
   if(r.Width<=line || r.Height<=line)return;
   r.Inflate(-line/2f,-line/2f);
   using(GraphicsPath path=Skin.Round(r,radius)) {
    using(SolidBrush b=new SolidBrush(fill))g.FillPath(b,path);
    if(line>0f)using(Pen pen=new Pen(stroke,line))g.DrawPath(pen,path);
   }
  }

  private Color SurfaceColor() {
   if(kind=="tab" && (Down||Hot))return Down?Skin.Raised:Color.FromArgb(26,28,34);
   if(kind=="tab" || kind=="chrome")return Skin.Top;
   return Parent!=null && Parent.BackColor.A==255 ? Parent.BackColor : Skin.Bg;
  }
  protected override void OnPaint(PaintEventArgs e) {
   if(Width<2 || Height<2)return;
   Graphics g=e.Graphics;
   GraphicsState state=g.Save();
   try {
    // WinForms can reuse a button buffer without calling OnPaintBackground.
    // Cover the dirty area, including corners, before antialiasing any foreground.
    g.SetClip(e.ClipRectangle,CombineMode.Intersect);
    using(SolidBrush surface=new SolidBrush(SurfaceColor()))g.FillRectangle(surface,ClientRectangle);
    g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
    switch(kind) {
     case "tab":
      if(chosen)using(SolidBrush accent=new SolidBrush(Tone(Skin.Red)))
       g.FillRectangle(accent,Px(8),Height-Px(2.5f),Math.Max(1,Width-2*Px(8)),Px(2.5f));
      Center(g,chosen||Hot?Skin.White:Skin.Muted,chosen?Skin.Red:Hot?Skin.White:Skin.Muted);
      break;
     case "format": DrawFormat(g);break;
     case "primary":
      DrawPrimary(g);
      Center(g,Color.White,Color.White);
      break;
     case "chrome":
      if(Hot||Down)Face(g,ClientRectangle,6*factor,glyph=="close"?
       (Down?Color.FromArgb(158,29,48):Color.FromArgb(198,42,62)):
       (Down?Skin.Raised:HoverFace),Color.Empty,0);
      Center(g,Skin.White,Hot||Down?Skin.White:Skin.Muted);
      break;
     case "toggle": DrawToggle(g);break;
     default:
      Face(g,ClientRectangle,8*factor,Down?Skin.Deep:Hot?HoverFace:Skin.Raised,
       Hot?HoverBorder:Skin.Border,factor);
      Center(g,Skin.White,Hot?Skin.White:Pale);break;
    }
    if(Focused && ShowFocusCues && Enabled && Width>Px(9) && Height>Px(9)) {
     RectangleF focus=ClientRectangle;focus.Inflate(-3*factor,-3*factor);
     using(GraphicsPath focusPath=Skin.Round(focus,5*factor))
     using(Pen pen=new Pen(Color.FromArgb(200,255,255,255),factor)) {
      pen.DashStyle=DashStyle.Dot;g.DrawPath(pen,focusPath);
     }
    }
   } finally {g.Restore(state);}
  }

  private void DrawPrimary(Graphics g) {
   Color a=Down?Color.FromArgb(189,23,47):Hot?Color.FromArgb(239,37,64):Color.FromArgb(220,32,57);
   Color b=Down?Color.FromArgb(207,38,59):Hot?Color.FromArgb(248,52,77):Color.FromArgb(231,44,69);
   using(GraphicsPath shape=Skin.Round(ClientRectangle,8*factor))
   using(LinearGradientBrush brush=new LinearGradientBrush(ClientRectangle,Tone(a),Tone(b),15f)) {
    brush.SetBlendTriangularShape(.56f);
    g.FillPath(brush,shape);
    GraphicsState clipped=g.Save();
    try {
     g.SetClip(shape,CombineMode.Intersect);
     using(SolidBrush shine=new SolidBrush(Color.FromArgb(36,255,255,255)))g.FillRectangle(shine,0,0,Width,Px(1));
     if(Width>=Px(345))using(SolidBrush stripe=new SolidBrush(Color.FromArgb(21,255,255,255))) {
      float tilt=Height*.445f;
      for(int i=0;i<3;i++) {
       float x=Width-(24f+11f+i*17f)*factor+tilt*.5f;
       g.FillPolygon(stripe,new PointF[]{new PointF(x,0),new PointF(x+11*factor,0),
        new PointF(x+11*factor-tilt,Height),new PointF(x-tilt,Height)});
      }
     }
    }finally{g.Restore(clipped);}
   }
  }

  private void DrawFormat(Graphics g) {
   Color fill=chosen?(Hot?Color.FromArgb(58,34,42):Warm):(Hot?HoverFace:Skin.Raised);
   Face(g,ClientRectangle,8*factor,Down?Skin.Deep:Tone(fill),Tone(chosen?RedLine:Hot?HoverBorder:Skin.Border),factor);
   int pad=Px(14),gap=Px(10),icon=Px(17),ring=Px(15);
   int radioX=Width-pad-ring, x=pad;
   float line=1.5f*factor;
   RectangleF circle=new RectangleF(radioX,Mid(ring),ring,ring);
   circle.Inflate(-line*.5f,-line*.5f);
   using(Pen p=new Pen(Tone(chosen?Skin.Red:Color.FromArgb(100,105,119)),line))
    g.DrawEllipse(p,circle);
   if(chosen)using(SolidBrush b=new SolidBrush(Tone(Skin.Red)))
    g.FillEllipse(b,radioX+(ring-7*factor)/2,Mid(ring)+(ring-7*factor)/2,7*factor,7*factor);
   using(Font main=Semi(14))
   using(Font secondary=Skin.Font(13*factor,false)) {
    int nameWidth=Measure(g,Text,main);
    int brandWidth=Measure(g,detail,secondary);
    if(glyph!="" && x+icon+gap+nameWidth+gap+brandWidth+gap<=radioX) {
     Skin.Icon(g,glyph,new RectangleF(x,Mid(icon),icon,icon),Tone(chosen?Skin.Red:Skin.Muted));x+=icon+gap;
    }
    Label(g,Text,main,new Rectangle(x,0,radioX-gap-x,Height),Tone(Skin.White),false);
    x+=nameWidth+gap;
    Label(g,detail,secondary,new Rectangle(x,0,radioX-gap-x,Height),Tone(Color.FromArgb(184,187,196)),false);
   }
  }

  private void DrawToggle(Graphics g) {
   int s=Px(16),left=Px(3);
   RectangleF box=new RectangleF(left,Mid(s),s,s);
   Face(g,box,4*factor,Tone(chosen?Color.FromArgb(222,35,61):Skin.Deep),
    Tone(chosen||Hot?Skin.Red:HoverBorder),factor);
   if(chosen){box.Inflate(-factor,-factor);Skin.Icon(g,"check",box,Tone(Color.White));}
   int x=left+s+Px(8);
   using(Font label=Skin.Font(13*factor,false))
    Label(g,Text,label,new Rectangle(x,0,Width-x,Height),Tone(Down?Skin.Muted:Hot?Skin.White:Pale),false);
  }

  // Track uppercase headings. Retain the label first when a control is narrow.
  private void Center(Graphics g,Color textColor,Color iconColor) {
   bool tab=kind=="tab", primary=kind=="primary";
   string caption=tab||primary?Text.ToUpperInvariant():Text;
   int icon=String.IsNullOrEmpty(glyph)?0:Px(primary?18:17);
   int dy=Down?Px(1):0;
   if(caption.Length==0) {
    if(icon>0)Skin.Icon(g,glyph,new RectangleF((Width-icon)/2,Mid(icon)+dy,icon,icon),Tone(iconColor));
    return;
   }
   using(Font f=primary?Skin.Font(13.5f*factor,true):Semi(tab?11.5f:13f))
   using(Font k=new Font("Consolas",11.5f*factor,FontStyle.Bold,GraphicsUnit.Pixel)) {
    int gap=Px(primary?10:8);
    int keyWidth=shortcut.Length==0?0:Math.Max(Px(27),Measure(g,shortcut,k)+Px(12));
    int free=Width-Px(10);
    float tracking=primary ? 1.4f : tab ? 0.62f : 0f;
    int[] advances=null;
    int length=0;
    if(tracking>0 && caption.Length>1) {
     advances=new int[caption.Length];
     for(int i=0;i<caption.Length;i++) {
      advances[i]=length+Px(i*tracking);
      length+=Measure(g,caption[i].ToString(),f);
     }
     length+=Px((caption.Length-1)*tracking);
    } else length=Measure(g,caption,f);
    if(length+(icon>0?icon+gap:0)+(keyWidth>0?keyWidth+gap:0)>free) {
     advances=null;length=Measure(g,caption,f);
     if(length+(icon>0?icon+gap:0)+(keyWidth>0?keyWidth+gap:0)>free)keyWidth=0;
     if(length+icon+gap>free)icon=0;
     length=Math.Min(length,free);
    }
    int x=(Width-length-(icon>0?icon+gap:0)-(keyWidth>0?keyWidth+gap:0))/2;
    if(icon>0) {
     Skin.Icon(g,glyph,new RectangleF(x,Mid(icon)+dy,icon,icon),Tone(iconColor));x+=icon+gap;
    }
    if(advances==null)
     Label(g,caption,f,new Rectangle(x,dy,length,Height),Tone(textColor),true);
    else for(int i=0;i<caption.Length;i++)
     TextRenderer.DrawText(g,caption[i].ToString(),f,new Rectangle(x+advances[i],dy,Width-x-advances[i],Height),
      Tone(textColor),TextFlags);
    if(keyWidth==0)return;
    Rectangle keyBox=new Rectangle(x+length+gap,Mid(Px(20))+dy,keyWidth,Px(20));
    Face(g,keyBox,4*factor,Color.FromArgb(45,124,11,32),Color.FromArgb(113,255,255,255),factor);
    Label(g,shortcut,k,keyBox,Tone(textColor),true);
   }
  }
 }
}
