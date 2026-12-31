using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Diagnostics;

namespace Snake {
class Pane:Panel {
    public Pane(){DoubleBuffered=true;}
}
static class Skin {
    [System.Runtime.InteropServices.DllImport("SnakeUI.dll")]
    public static extern void snake_scene(IntPtr dc,float scale,int area,IntPtr icon,float t,int selected,int prev,int hover,float age,float over,int light,int running);
    [System.Runtime.InteropServices.DllImport("SnakeUI.dll")]
    public static extern int snake_hit(float y);
    [System.Runtime.InteropServices.DllImport("SnakeUI.dll")]
    static extern void snake_widget(IntPtr dc,float scale,int width,int height,int kind,int flags,float hover,int background);
    public static float Scale;
    public static void Draw(Graphics g,Control c,int kind,bool on=false,float hover=0){
        var dc=g.GetHdc();
        try{snake_widget(dc,Scale,c.Width,c.Height,kind,(c.BackColor.R>130?1:0)|(on?2:0)|(c.Focused?4:0),hover,c.BackColor.ToArgb());}
        finally{g.ReleaseHdc(dc);}
    }
    public static void Caption(Control c,Graphics g,int left,Color color,bool center=false){
        TextRenderer.DrawText(g,c.Text,c.Font,new Rectangle(left,0,c.Width-left,c.Height),color,
          TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
}
class SmoothButton:Button {
    public bool Primary,Swatch;
    public float Fade;
    public bool Hot;
    public SmoothButton(){DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Hot=false;Invalidate();}
    public void Animate(bool instant){
        float next=Hot?1:0;if(next==Fade)return;
        Fade=instant?next:Math.Max(0,Math.Min(1,Fade+(Hot?.28f:-.2f)));Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        if(Swatch){e.Graphics.Clear(BackColor);return;}
        Skin.Draw(e.Graphics,this,Primary?1:0,false,Fade);
        Skin.Caption(this,e.Graphics,0,!Enabled?Color.Gray:Primary?Color.FromArgb(7,33,15):ForeColor,true);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4));
    }
}
class Frame:Pane {
    public Color Edge;
    public int Gap;
    protected override void OnPaint(PaintEventArgs e){
        Skin.Draw(e.Graphics,this,3);
        if(Text.Length!=0){
            int w=TextRenderer.MeasureText(Text,Font).Width;
            TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(Gap+2,0,w,Gap*2+2),BackColor.R<100?Color.FromArgb(105,255,57):Color.SeaGreen,BackColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
        }
    }
}
class Tick:CheckBox {
    public bool Round;
    protected override void OnPaint(PaintEventArgs e){
        Skin.Draw(e.Graphics,this,2,Checked,ClientRectangle.Contains(PointToClient(Cursor.Position))?1:0);
        Skin.Caption(this,e.Graphics,(int)(24*Skin.Scale),Enabled?ForeColor:Color.Gray);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle,ForeColor,BackColor);
    }
}
class Pick:ComboBox {
    public Pick(){
        DropDownStyle=ComboBoxStyle.DropDownList;DrawMode=DrawMode.OwnerDrawFixed;FlatStyle=FlatStyle.Flat;IntegralHeight=false;
    }
    protected override void OnDrawItem(DrawItemEventArgs e){
        bool sel=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
        using(var b=new SolidBrush(sel?Color.SeaGreen:BackColor))e.Graphics.FillRectangle(b,e.Bounds);
        if(e.Index>=0)TextRenderer.DrawText(e.Graphics,Items[e.Index].ToString(),Font,e.Bounds,sel?Color.White:ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg==15 && IsHandleCreated){
            using(var g=Graphics.FromHwnd(Handle)){
                Skin.Draw(g,this,4, false,DroppedDown?1:0);
                int margin=(int)(5*Skin.Scale);
                TextRenderer.DrawText(g,Text,Font,new Rectangle(margin,0,Width-4*margin,Height),Enabled?ForeColor:Color.Gray,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            }
        }
    }
}
class Shortcut:TextBox {
    public Action<Keys> Set;
    protected override bool ProcessCmdKey(ref Message msg, Keys k){
        Keys v=k & Keys.KeyCode;
        if(v==Keys.Tab)return base.ProcessCmdKey(ref msg,k);
        if(v!=Keys.ControlKey && v!=Keys.Menu && v!=Keys.ShiftKey && v!=Keys.LWin && v!=Keys.RWin){
            Set(v==Keys.Escape || v==Keys.Delete || v==Keys.Back?Keys.None:k);
            Parent.Focus();
        }
        return true;
    }
}
partial class MainWindow {
    Pane page; Panel nav;
    readonly ToolTip tip=new ToolTip{AutoPopDelay=15000};
    bool Dark=>c.On("dark");
    Color Bg=>Dark?Color.FromArgb(4,5,4):Color.FromArgb(244,250,248);
    Color Fg=>Dark?Color.FromArgb(222,226,220):Color.FromArgb(16,45,35);
    Color Edge=>Dark?Color.FromArgb(48,52,47):Color.FromArgb(216,216,216);
    Color Field=>Dark?Color.FromArgb(25,27,25):Color.White;
    Color Btn=>Dark?Color.FromArgb(48,48,48):Color.White;
    readonly string[] sections={"General","FPS Overlay","Screenshot","Record Movie","Broadcast","Media Overlay","Benchmark"};
    float factor;
    int S(int i)=>(int)Math.Round(i*factor);
    T Add<T>(Control parent,T control,int x,int y,int w,int h,string info=null) where T:Control{
        control.Font=Font;control.Bounds=new Rectangle(S(x),S(y),S(w),S(h));
        control.BackColor=parent.BackColor;control.ForeColor=Fg;parent.Controls.Add(control);
        if(info!=null)tip.SetToolTip(control,info);
        return control;
    }
    Label L(Control p,string text,int x,int y,int w,int h=17){
        return Add(p,new Label{Text=text,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,h);
    }
    Button B(Control p,string text,int x,int y,int w,Action action,string info=null){
        var b=Add(p,new SmoothButton{Text=text,FlatStyle=FlatStyle.Flat,UseMnemonic=false,TabStop=true,Cursor=Cursors.Hand},x,y,w,22,info);
        buttons.Add(b);b.BackColor=p.BackColor;b.FlatAppearance.BorderColor=Dark?Edge:Color.Silver;
        b.FlatAppearance.MouseOverBackColor=Dark?Color.FromArgb(65,65,65):Color.AliceBlue;
        b.Click+=(s,e)=>Safe(action);return b;
    }
    Frame Group(Control parent,string label,int x,int y,int w,int h,string key=null,int labelW=0){
        var fr=Add(parent,new Frame{Gap=S(9),Edge=Edge,Text=key==null?label:""},x,y,w,h);
        if(Dark && parent is Frame)fr.BackColor=Color.FromArgb(13,15,13);
        if(key!=null)Check(fr,key,label,10,0,labelW==0?TextRenderer.MeasureText(label,Font).Width*100/S(100)+30:labelW);
        return fr;
    }
    Tick Check(Control parent,string key,string text,int x,int y,int w,string info=null,Action changed=null){
        var chk=Add(parent,new Tick{Text=text,Checked=c.On(key),AutoSize=false,UseVisualStyleBackColor=false,Cursor=Cursors.Hand},x,y,w,18,info);
        chk.CheckedChanged+=(s,e)=>{c.Set(key,chk.Checked);Changed(key);changed?.Invoke();};
        return chk;
    }
    Pick Combo(Control parent,string k,IEnumerable<string> options,int x,int y,int w,int dropdown=0,Action change=null,string info=null,string[] values=null){
        var cb=Add(parent,new Pick(),x,y,w,20,info);
        cb.BackColor=Field; cb.ItemHeight=S(16);
        var opts=options.ToArray();cb.Items.AddRange(opts);
        cb.DropDownHeight=S(Math.Min(280,16*opts.Length+3));
        cb.DropDownWidth=S(Math.Max(w,dropdown));
        var map=values??opts;int selected=Array.IndexOf(map,c[k]);
        cb.SelectedIndex=Math.Max(0,selected);
        if(selected<0)c[k]=map[0];
        cb.SelectedIndexChanged+=(s,e)=>{if(cb.SelectedIndex<0)return;c[k]=map[cb.SelectedIndex];Changed(k);change?.Invoke();};
        return cb;
    }
    TextBox Input(Control p,string key,int x,int y,int w,bool ro=false,bool secret=false){
        var fr=Add(p,new Pane(),x,y,w,22);fr.BackColor=Dark?Edge:Color.Silver;
        var bg=Add(fr,new Pane(),1,1,w-2,20);bg.BackColor=Field;
        var tx=Add(bg,new TextBox{Text=c[key],BorderStyle=BorderStyle.None,ReadOnly=ro,UseSystemPasswordChar=secret},3,3,w-8,16);
        tx.BackColor=Field;
        tx.TextChanged+=(s,e)=>{c[key]=tx.Text;Changed(key);};
        return tx;
    }
    void Folder(Control p,string key,string caption,int y){
        L(p,caption,10,y,375);
        var box=Input(p,key,10,y+21,250,true);
        B(p,"Change",268,y+21,66,()=>ChooseFolder(box));B(p,"Open",341,y+21,65,()=>OpenFolder(c[key]));
    }
    void ChooseFolder(TextBox box){
        using(var f=new FolderBrowserDialog{SelectedPath=box.Text,Description="Select an output folder",ShowNewFolderButton=true})
            if(f.ShowDialog(this)==DialogResult.OK)box.Text=f.SelectedPath;
    }
    void OpenFolder(string path){Directory.CreateDirectory(path);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
    void Hotkey(Control p,string k,int x,int y,int w){
        var box=Add(p,new Shortcut{Text=Native.KeyText(c.Key(k)),ReadOnly=true,ShortcutsEnabled=false,BorderStyle=BorderStyle.FixedSingle},x,y,w-74,22,"Press a key or combination. Delete clears it.");
        box.BackColor=Field;
        box.Set=v=>{
            if(v!=Keys.None && Config.Features.Concat(new[]{"ptt"}).Any(a=>a!=k && c.Key(a)==v)){Warn("That shortcut is already assigned in Snake.");return;}
            c[k+"Key"]=v.ToString();box.Text=Native.KeyText(v);Changed(k+"Key");
        };
        box.Enter+=(s,e)=>{Unregister();box.SelectAll();};
        box.Leave+=(s,e)=>Register();
        B(p,"Clear",x+w-66,y,66,()=>{box.Set(Keys.None);Register();});
    }
    void AudioRow(Control p,bool live,bool mic,int y) {
        string k=live?(mic?"liveMic":"liveMain"):mic?"mic":"main";
        var devices=SoundPipe.Endpoints(mic);
        Check(p,k,mic?"Mic":live?"Game":"Playback",8,y,85);
        Combo(p,k+"Id",devices.Values,93,y-1,live?181:199,310,null,"Selected Windows audio endpoint",devices.Keys.ToArray());
        L(p,"Volume:",live?279:296,y,47);
        Combo(p,k+"Vol",Config.Volumes,live?328:345,y-1,live?70:46);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr w,IntPtr l);
    void DragWindow(object sender,MouseEventArgs e){
        if(e.Button!=MouseButtons.Left)return;
        ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);
    }
    Pane mast;
    readonly List<SmoothButton> buttons=new List<SmoothButton>();
    readonly Timer motion=new Timer{Interval=40};
    int prev=3,hover=-1;
    float moved=-1,switched=-1;
    float Now=>(float)clock.Elapsed.TotalSeconds;
    bool Motion=>!c.On("still");
    void Animate(){
        motion.Interval=active!=null||!ContainsFocus?160:40;
        if(!Visible || WindowState==FormWindowState.Minimized)return;
        if(Motion && active==null && ContainsFocus){nav.Invalidate();mast.Invalidate();}
        foreach(var b in buttons)b.Animate(!Motion || active!=null);
    }
    void PaintScene(Graphics g,int area){
        var dc=g.GetHdc();float now=Now;
        try{Skin.snake_scene(dc,factor,area,brand.Handle,Motion&&active==null?(preview?2.7f:now):-1,tab,prev,hover,Motion&&active==null&&!preview?now-switched:1,now-moved,Dark?0:1,active==null?0:active.Live?2:1);}
        finally{g.ReleaseHdc(dc);}
    }
    void Hover(int i){if(i==hover)return;hover=i;moved=Now;nav.Cursor=i<0?Cursors.Default:Cursors.Hand;nav.Invalidate();}
    protected override bool ProcessCmdKey(ref Message msg,Keys k){
        int i=(int)(k&Keys.KeyCode)-(int)Keys.D1;
        if((k&Keys.Modifiers)==Keys.Control && i>=0 && i<7 && !(ActiveControl is Shortcut)){Build(i);return true;}
        return base.ProcessCmdKey(ref msg,k);
    }
    public void Build(int n){
        SuspendLayout();if(tab!=n){prev=tab;switched=Now;}tab=n;tip.RemoveAll();buttons.Clear();hover=-1;
        while(Controls.Count>0)Controls[0].Dispose();
        BackColor=Bg;ForeColor=Fg;Skin.Scale=factor;
        nav=Add(this,new Pane(),0,0,194,607);nav.BackColor=Dark?Color.FromArgb(9,10,9):Color.FromArgb(232,243,239);
        nav.AccessibleName="Navigation. Ctrl + 1 through 7. Current page "+sections[n];
        nav.Paint+=(s,e)=>PaintScene(e.Graphics,0);
        nav.MouseMove+=(s,e)=>Hover(e.X>S(12)&&e.X<S(182)?Skin.snake_hit(e.Y/factor):-1);
        nav.MouseLeave+=(s,e)=>Hover(-1);
        nav.MouseClick+=(s,e)=>{int j=Skin.snake_hit(e.Y/factor);if(e.Button==MouseButtons.Left && e.X>S(12)&&e.X<S(182)&&j>=0&&j!=tab)Safe(()=>Build(j));};
        mast=Add(this,new Pane(),194,0,502,56);
        mast.Paint+=(s,e)=>PaintScene(e.Graphics,1);
        mast.MouseDown+=DragWindow;
        nav.MouseDown+=(s,e)=>{if(e.Y<S(74))DragWindow(s,e);};
        var min=B(mast,"—",410,16,30,()=>WindowState=FormWindowState.Minimized,"Minimize");
        var quit=B(mast,"×",446,16,30,Close,"Close Snake V2");
        min.AccessibleName="Minimize";quit.AccessibleName="Close Snake V2";
        quit.Font=new Font(Font.FontFamily,15*factor,GraphicsUnit.Pixel);
        page=Add(this,new Pane(),234,56,420,495);
        switch(n){
            case 0:GeneralPage();break;case 1:OverlayPage();break;case 2:ShotPage();break;
            case 3:RecordPage();break;case 4:BroadcastPage();break;case 5:MediaPage();break;
            case 6:BenchmarkPage();break;
        }
        B(nav,Dark?"Light mode":"Dark mode",22,565,150,()=>{c.Set("dark",!Dark);Changed("dark");Build(tab);});
        action=B(this,"Record",235,561,151,ActionButton);
        ((SmoothButton)action).Primary=true;action.Height=S(31);action.Font=new Font("Segoe UI Semibold",12*factor,GraphicsUnit.Pixel);
        B(this,"Hide",410,563,75,()=>Hide(),"Keep Snake running in the notification area").Height=S(27);
        B(this,"Reset",494,563,75,Reset,"Restore the defaults for this PC").Height=S(27);
        B(this,"Help",578,563,75,HelpPage).Height=S(27);
        status=L(nav,"",22,461,152,92);status.BackColor=nav.BackColor;status.TextAlign=ContentAlignment.TopLeft;
        UpdateStatus();ResumeLayout(true);
    }
}
}
