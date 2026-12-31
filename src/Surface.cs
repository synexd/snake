using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace Snake {
static class Skin {
    public static float Scale = 1;
    public static readonly Color Neon = Color.FromArgb(105,255,57);
    public static bool Dark(Color background) => background.R < 100;
    public static Color Accent(Color background) => Dark(background) ? Neon : Color.FromArgb(34,108,19);
    public static Color Surface(Color background) => Dark(background) ? Color.FromArgb(17,21,17) : Color.FromArgb(255,255,255);
    public static Color Border(Color background) => Dark(background) ? Color.FromArgb(46,55,45) : Color.FromArgb(203,220,200);
    public static Color Mix(Color a,Color b,float t) => Color.FromArgb(
        (int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));

    public static GraphicsPath Outline(RectangleF r,float radius) {
        var path = new GraphicsPath();
        float d = Math.Min(radius*2,Math.Min(r.Width,r.Height));
        if(d<1){path.AddRectangle(r);return path;}
        path.AddArc(r.X,r.Y,d,d,180,90);
        path.AddArc(r.Right-d,r.Y,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
        path.AddArc(r.X,r.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
    public static void Card(Graphics g,RectangleF bounds,float radius,Color fill,Color border) {
        if(bounds.Width<=0 || bounds.Height<=0)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=Outline(bounds,radius))
        using(var brush=new SolidBrush(fill))
        using(var pen=new Pen(border)) {
            g.FillPath(brush,p);
            if(fill!=border)g.DrawPath(pen,p);
        }
    }
    public static void Caption(Control c,Graphics g,int left,Color color,bool center=false,int right=0){
        TextRenderer.DrawText(g,c.Text,c.Font,new Rectangle(left,0,Math.Max(0,c.Width-left-right),c.Height),color,
            TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|
            TextFormatFlags.NoPrefix|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
    public static void RoundWindow(Form window,float radius) {
        var old = window.Region;
        using(var outline=Outline(new RectangleF(0,0,window.Width,window.Height),radius))
            window.Region=radius>0 ? new Region(outline) : null;
        old?.Dispose();
    }
    public static ContextMenuStrip Menu(Color back,Color fore,Font font) {
        return new ContextMenuStrip {
            BackColor=Surface(back), ForeColor=fore, Font=font, ShowImageMargin=false,
            Renderer=new ToolStripProfessionalRenderer(new MenuColors(back)){RoundedEdges=false}
        };
    }
    public static void ShowTemporaryMenu(ContextMenuStrip menu,Control owner,Point point) {
        // WinForms still uses the menu after it raises Closed, including
        // when its message filter dismisses the menu on an outside click.
        SynchronizationContext ui=SynchronizationContext.Current;
        menu.Closed+=(sender,args)=>ui.Post(_=>menu.Dispose(),null);
        try{menu.Show(owner,point);}
        catch{menu.Dispose();throw;}
    }
    sealed class MenuColors : ProfessionalColorTable {
        readonly Color background;
        public MenuColors(Color bg){background=bg;UseSystemColors=false;}
        public override Color ToolStripDropDownBackground=>Surface(background);
        public override Color MenuBorder=>Border(background);
        public override Color MenuItemBorder=>Border(background);
        public override Color MenuItemSelected=>Mix(Surface(background),Accent(background),.13f);
        public override Color MenuItemSelectedGradientBegin=>MenuItemSelected;
        public override Color MenuItemSelectedGradientEnd=>MenuItemSelected;
        public override Color SeparatorDark=>Border(background);
        public override Color SeparatorLight=>Border(background);
    }
}
class Pane:Panel {
    public Pane(){DoubleBuffered=true;}
}
class FieldPane:Pane {
    protected override void OnPaint(PaintEventArgs e){
        Skin.Card(e.Graphics,new RectangleF(.5f,.5f,Width-1,Height-1),6*Skin.Scale,
            Skin.Surface(BackColor),ContainsFocus?Skin.Accent(BackColor):Skin.Border(BackColor));
    }
    protected override void OnEnter(EventArgs e){base.OnEnter(e);Invalidate();}
    protected override void OnLeave(EventArgs e){base.OnLeave(e);Invalidate();}
}
class Frame:Pane {
    public int Gap;
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Parent?.BackColor??BackColor);
        Skin.Card(e.Graphics,new RectangleF(.5f,Gap,Width-1,Height-Gap-1),11*Skin.Scale,BackColor,Skin.Border(BackColor));
        if(Text.Length>0)
            TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(Gap+7,0,TextRenderer.MeasureText(Text,Font).Width+5,Gap*2+2),
                Skin.Accent(BackColor),BackColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
    }
}
class SmoothButton:Button {
    public bool Primary, Selected, CaptionButton;
    public string Glyph;
    public Color? Sample;
    bool hot,pressed;
    float shade;
    public SmoothButton(){DoubleBuffered=true;FlatStyle=FlatStyle.Flat;UseMnemonic=false;Cursor=Cursors.Hand;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=e.Button==MouseButtons.Left;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
    protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){pressed=false;Invalidate();}}
    public void Animate(float seconds,bool instant) {
        float target=hot?1:0;
        if(target==shade)return;
        shade=instant?target:Math.Max(0,Math.Min(1,shade+seconds*(hot?15:-12)));
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.Clear(BackColor);
        var accent=Skin.Accent(BackColor);
        var fill=Primary?Skin.Neon:CaptionButton||Glyph!=null&&!Selected?BackColor:Skin.Surface(BackColor);
        fill=Skin.Mix(fill,Primary?Color.White:accent,Selected?.11f:.04f+shade*.09f);
        if(pressed)fill=Skin.Mix(fill,accent,.18f);
        var edge=Primary?fill:Focused||Selected?Skin.Mix(Skin.Border(BackColor),accent,.55f):
            (CaptionButton||Glyph!=null)&&!hot&&!Selected?fill:Skin.Mix(Skin.Border(BackColor),accent,shade*.22f);
        Skin.Card(g,new RectangleF(.5f,.5f,Width-1,Height-1),8*Skin.Scale,fill,edge);
        if(Sample.HasValue){
            var d=(int)(13*Skin.Scale);
            if(Text.Length==0){Skin.Card(g,new RectangleF(3,3,Width-6,Height-6),5*Skin.Scale,Sample.Value,edge);return;}
            Skin.Card(g,new RectangleF(d,(Height-d)/2,d,d),4*Skin.Scale,Sample.Value,Skin.Border(BackColor));
            Skin.Caption(this,g,d*2,ForeColor,false,6);
        } else if(Glyph!=null){
            using(var icon=new Font("Segoe MDL2 Assets",Font.Size*1.18f,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,Glyph,icon,new Rectangle((int)(10*Skin.Scale),0,(int)(24*Skin.Scale),Height),
                    Selected?accent:ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            Skin.Caption(this,g,(int)(41*Skin.Scale),Selected?accent:ForeColor);
        } else Skin.Caption(this,g,0,!Enabled?Color.Gray:Primary?Color.FromArgb(10,26,5):ForeColor,true);
    }
}
class Tick:CheckBox {
    public bool Round;
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.Clear(BackColor);
        float s=Skin.Scale, y=(Height-13*s)/2;
        Color accent=Skin.Accent(BackColor);
        var color=Checked?accent:Skin.Border(BackColor);
        if(Round) {
            Skin.Card(g,new RectangleF(s,y,13*s,13*s),7*s,BackColor,color);
            if(Checked)Skin.Card(g,new RectangleF(4*s,y+3*s,7*s,7*s),4*s,accent,accent);
        } else {
            Skin.Card(g,new RectangleF(s,y,25*s,13*s),7*s,Checked?Skin.Mix(BackColor,accent,.22f):Skin.Surface(BackColor),color);
            var dot=Checked?accent:Skin.Mix(ForeColor,BackColor,.25f);
            Skin.Card(g,new RectangleF((Checked?14:4)*s,y+2*s,9*s,9*s),5*s,dot,dot);
        }
        Skin.Caption(this,g,(int)((Round?20:32)*s),Enabled?ForeColor:Color.Gray);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}
class Pick:SmoothButton {
    public readonly System.Collections.Generic.List<string> Items=new System.Collections.Generic.List<string>();
    public int DropDownWidth;
    int selected=-1;
    public int SelectedIndex {
        get=>selected;
        set{
            if(value<0 || value>=Items.Count || value==selected)return;
            selected=value;
            Text=Items[value];
            SelectedIndexChanged?.Invoke(this,EventArgs.Empty);
        }
    }
    public event EventHandler SelectedIndexChanged;
    public Pick(){AccessibleRole=AccessibleRole.ComboBox;Click+=(s,e)=>Open();}
    void Open(){
        if(Items.Count==0)return;
        var menu=Skin.Menu(BackColor,ForeColor,Font);
        menu.MinimumSize=new Size(Math.Max(Width,DropDownWidth),0);
        for(int i=0;i<Items.Count;i++){
            int choice=i;
            var item=new ToolStripMenuItem(Items[i].Replace("&","&&")){
                ForeColor=i==selected?Skin.Accent(BackColor):ForeColor,
                Padding=new Padding(8,2,8,2),Checked=i==selected
            };
            item.Click+=(s,e)=>SelectedIndex=choice;
            menu.Items.Add(item);
        }
        Skin.ShowTemporaryMenu(menu,this,new Point(0,Height+4));
    }
    protected override bool ProcessCmdKey(ref Message message,Keys key){
        if(key==Keys.F4 || key==(Keys.Alt|Keys.Down)){Open();return true;}
        if(key==Keys.Up || key==Keys.Down){SelectedIndex=Math.Max(0,Math.Min(Items.Count-1,selected+(key==Keys.Up?-1:1)));return true;}
        return base.ProcessCmdKey(ref message,key);
    }
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(BackColor);
        var accent=Skin.Accent(BackColor);
        Skin.Card(e.Graphics,new RectangleF(.5f,.5f,Width-1,Height-1),7*Skin.Scale,Skin.Surface(BackColor),
            Focused?accent:Skin.Border(BackColor));
        Skin.Caption(this,e.Graphics,(int)(9*Skin.Scale),ForeColor,false,(int)(22*Skin.Scale));
        float x=Width-12*Skin.Scale,y=Height/2f,s=Skin.Scale;
        using(var p=new Pen(accent,1.2f*s))
            e.Graphics.DrawLines(p,new[]{new PointF(x-4*s,y-2*s),new PointF(x,y+2*s),new PointF(x+4*s,y-2*s)});
    }
}
class Dial:Control {
    public int Minimum=12,Maximum=48;
    int value=18;
    public event EventHandler ValueChanged;
    public int Value {
        get=>value;
        set{
            int next=Math.Max(Minimum,Math.Min(Maximum,value));
            if(next==this.value)return;
            this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);
        }
    }
    public Dial(){
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);
        TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;AccessibleName="FPS font size";
    }
    int Inset=>(int)(9*Skin.Scale);
    void SetFromPoint(int x){
        if(Width>2*Inset)Value=Minimum+(int)Math.Round((x-Inset)*(Maximum-Minimum)/(double)(Width-2*Inset));
    }
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;SetFromPoint(e.X);}}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture)SetFromPoint(e.X);}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left){SetFromPoint(e.X);Capture=false;}}
    protected override bool IsInputKey(Keys k)=>k==Keys.Left || k==Keys.Right || k==Keys.Home || k==Keys.End || base.IsInputKey(k);
    protected override void OnKeyDown(KeyEventArgs e){
        base.OnKeyDown(e);
        switch(e.KeyCode){case Keys.Left:Value--;break;case Keys.Right:Value++;break;case Keys.Home:Value=Minimum;break;case Keys.End:Value=Maximum;break;}
    }
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        var accent=Skin.Accent(BackColor);
        float y=Height/2f, s=Skin.Scale,width=Math.Max(1,Width-2*Inset);
        float x=Inset+width*(Value-Minimum)/(Maximum-Minimum);
        Skin.Card(e.Graphics,new RectangleF(Inset,y-2*s,width,4*s),3*s,Skin.Border(BackColor),Skin.Border(BackColor));
        Skin.Card(e.Graphics,new RectangleF(Inset,y-2*s,Math.Max(1,x-Inset),4*s),3*s,accent,accent);
        Skin.Card(e.Graphics,new RectangleF(x-6*s,y-6*s,12*s,12*s),6*s,accent,Focused?ForeColor:accent);
    }
}
sealed class RefreshClock:IDisposable {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern SafeWaitHandle CreateWaitableTimerEx(IntPtr attributes,string name,uint flags,uint access);
    [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(SafeWaitHandle timer,ref long start,int period,IntPtr completion,IntPtr arg,bool resume);
    [DllImport("kernel32.dll")] static extern bool CancelWaitableTimer(SafeWaitHandle timer);
    readonly Control owner;
    readonly Action paint;
    readonly EventWaitHandle signal;
    readonly System.Windows.Forms.Timer fallback;
    RegisteredWaitHandle subscription;
    int queued,generation;
    public RefreshClock(Control owner,Action paint){
        this.owner=owner;this.paint=paint;
        var handle=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);
        if(handle.IsInvalid){
            handle.Dispose();
            fallback=new System.Windows.Forms.Timer{Interval=8};
            fallback.Tick+=(s,e)=>paint();
        } else {
            signal=new AutoResetEvent(false);
            signal.SafeWaitHandle=handle;
        }
    }
    public void Start(){
        if(fallback!=null){fallback.Start();return;}
        if(subscription!=null)return;
        int id=Interlocked.Increment(ref generation);
        long start=-80000;
        if(!SetWaitableTimer(signal.SafeWaitHandle,ref start,8,IntPtr.Zero,IntPtr.Zero,false))return;
        subscription=ThreadPool.RegisterWaitForSingleObject(signal,(state,timeout)=>{
            if(Volatile.Read(ref generation)!=id || Interlocked.Exchange(ref queued,1)!=0)return;
            try{
                owner.BeginInvoke((Action)(()=>{
                    Interlocked.Exchange(ref queued,0);
                    if(Volatile.Read(ref generation)==id)paint();
                }));
            } catch(InvalidOperationException){Interlocked.Exchange(ref queued,0);}
        },null,Timeout.Infinite,false);
    }
    public void Stop(){
        if(fallback!=null){fallback.Stop();return;}
        if(subscription==null)return;
        Interlocked.Increment(ref generation);
        CancelWaitableTimer(signal.SafeWaitHandle);
        subscription.Unregister(null);subscription=null;
    }
    public void Dispose(){Stop();signal?.Dispose();fallback?.Dispose();}
}
}
