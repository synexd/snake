using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Diagnostics;

namespace Snake {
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
    
    readonly string[] sections={"General","FPS Overlay","Screenshot","Record Movie","Broadcast","Media Overlay","Benchmark"};
    float factor;
    int S(int i)=>(int)Math.Round(i*factor);
    T Add<T>(Control parent,T control,int x,int y,int w,int h,string info=null) where T:Control{
        control.Font=Font;control.Bounds=new Rectangle(S(x),S(y),S(w),S(h));
        control.BackColor=parent.BackColor;control.ForeColor=Fg;parent.Controls.Add(control);
        placements[control]=new Rectangle(x,y,w,h);
        if(parent==page || page!=null && page.Contains(parent))control.Enter+=(s,e)=>RevealControl(control);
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
        var fr=Add(parent,new Frame{Gap=S(9),Text=key==null?label:""},x,y,w,h);
        fr.BackColor=Dark?Color.FromArgb(12,15,12):Skin.Surface(parent.BackColor);
        if(key!=null)Check(fr,key,label,10,0,labelW==0?TextRenderer.MeasureText(label,Font).Width*100/S(100)+40:labelW);
        return fr;
    }
    Tick Check(Control parent,string key,string text,int x,int y,int w,string info=null,Action changed=null){
        var chk=Add(parent,new Tick{Text=text,Checked=c.On(key),AutoSize=false,UseVisualStyleBackColor=false,Cursor=Cursors.Hand},x,y,w,18,info);
        chk.CheckedChanged+=(s,e)=>{c.Set(key,chk.Checked);Changed(key);changed?.Invoke();};
        return chk;
    }
    Pick Combo(Control parent,string k,IEnumerable<string> options,int x,int y,int w,int dropdown=0,Action change=null,string info=null,string[] values=null){
        var cb=Add(parent,new Pick(),x,y,w,20,info);
        cb.AccessibleName=k;
        var opts=options.ToArray();cb.Items.AddRange(opts);
        cb.DropDownWidth=S(Math.Max(w,dropdown));
        var map=values??opts;int selected=Array.IndexOf(map,c[k]);
        cb.SelectedIndex=Math.Max(0,selected);
        if(selected<0)c[k]=map[0];
        cb.SelectedIndexChanged+=(s,e)=>{if(cb.SelectedIndex<0)return;c[k]=map[cb.SelectedIndex];Changed(k);change?.Invoke();};
        return cb;
    }
    TextBox Input(Control p,string key,int x,int y,int w,bool ro=false,bool secret=false){
        var fr=Add(p,new FieldPane(),x,y,w,22);
        var tx=Add(fr,new TextBox{Text=c[key],BorderStyle=BorderStyle.None,ReadOnly=ro,UseSystemPasswordChar=secret},7,4,w-14,16);
        tx.BackColor=Skin.Surface(fr.BackColor);tx.AccessibleName=key;
        tx.TextChanged+=(s,e)=>{c[key]=tx.Text;Changed(key);};
        return tx;
    }
    void Folder(Control p,string key,string caption,int y){
        L(p,caption,10,y,375);
        var box=Input(p,key,10,y+21,250,true);
        B(p,"Change",268,y+21,66,()=>ChooseFolder(box));B(p,"Open",341,y+21,65,()=>OpenFolder(c[key]));
    }
    void ChooseFolder(TextBox box){
        using(var f=new LocationPicker(Bg,Fg,Font,factor,box.Text,false))
            if(f.ShowDialog(this)==DialogResult.OK)box.Text=f.Choice;
    }
    void OpenFolder(string path){Directory.CreateDirectory(path);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
    void Hotkey(Control p,string k,int x,int y,int w){
        var shell=Add(p,new FieldPane(),x,y,w-74,22);
        var box=Add(shell,new Shortcut{Text=Native.KeyText(c.Key(k)),ReadOnly=true,ShortcutsEnabled=false,BorderStyle=BorderStyle.None},7,4,w-88,16,"Press a key or combination. Delete clears it.");
        box.BackColor=Skin.Surface(shell.BackColor);box.AccessibleName="Hotkey";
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
    [System.Runtime.InteropServices.DllImport("SnakeUI.dll")]
    static extern void snake_particles(IntPtr dc,float scale,float width,float height,float time,int light);

    readonly Dictionary<Control,Rectangle> placements=new Dictionary<Control,Rectangle>();
    readonly List<SmoothButton> buttons=new List<SmoothButton>();
    RefreshClock refresh;
    Pane mast,viewport,footer,railScroll;
    SmoothButton maximize;
    Label heading,session;
    float lastFrame,scroll,scrollTarget;
    int maxScroll;
    bool layingOut,dragScroll;
    float Now=>(float)clock.Elapsed.TotalSeconds;
    bool Motion=>!c.On("still");
    void UpdateClock(){
        if(refresh==null)return;
        if(Visible && WindowState!=FormWindowState.Minimized && ContainsFocus && Enabled && Motion && active==null)
            refresh.Start();
        else {
            refresh.Stop();
            foreach(var button in buttons)button.Animate(1,true);
            ScrollTo(scrollTarget,true);
        }
    }
    void Animate(){
        float now=Now,dt=Math.Min(.04f,Math.Max(.001f,now-lastFrame));lastFrame=now;
        nav.Invalidate(new Rectangle(0,0,nav.Width,S(94)));
        nav.Invalidate(new Rectangle(0,S(380),nav.Width,Math.Max(0,nav.Height-S(380))));
        foreach(var b in buttons)b.Animate(dt,false);
        if(Math.Abs(scrollTarget-scroll)>.01f){
            float distance=scrollTarget-scroll;
            ScrollTo(Math.Abs(distance)<1?scrollTarget:scroll+distance*(1-(float)Math.Exp(-24*dt)),false);
        }
    }
    void Snow(object sender,PaintEventArgs e){
        if(!Motion || active!=null)return;
        var r=nav.ClientSize;
        var dc=e.Graphics.GetHdc();
        try{snake_particles(dc,factor,r.Width/factor,r.Height/factor,preview?2.7f:Now,Dark?0:1);}
        finally{e.Graphics.ReleaseHdc(dc);}
    }
    void ToggleMaximize(){
        if(WindowState==FormWindowState.Maximized)WindowState=FormWindowState.Normal;
        else{MaximizedBounds=Screen.FromHandle(Handle).WorkingArea;WindowState=FormWindowState.Maximized;}
    }
    void Relayout() {
        if(layingOut || page==null || WindowState==FormWindowState.Minimized)return;
        layingOut=true;
        SuspendLayout();
        try{
            int w=ClientSize.Width,h=ClientSize.Height,left=S(214),gutter=S(32),right=w-left;
            nav.Bounds=new Rectangle(0,0,left,h);
            mast.Bounds=new Rectangle(left,0,right,S(71));
            maximize.Left=right-S(78);
            captionControls[0].Left=right-S(116);
            captionControls[1].Left=right-S(40);
            session.Left=right-S(238);
            heading.Width=Math.Max(S(130),right-S(270));
            viewport.Bounds=new Rectangle(left+gutter,S(75),Math.Max(1,right-gutter*2),Math.Max(1,h-S(132)));
            railScroll.Bounds=new Rectangle(w-S(17),viewport.Top,S(10),viewport.Height);
            footer.Bounds=new Rectangle(left+gutter,h-S(51),viewport.Width,S(49));
            for(int i=0;i<3;i++)footerButtons[i].Left=footer.Width-S(244-82*i);
            themeButton.Top=h-S(46);
            status.Height=Math.Max(S(29),Math.Min(S(92),h-S(455)));
            int height=page.Controls.Cast<Control>().Select(k=>placements[k].Bottom).DefaultIfEmpty(0).Max()+3;
            page.Size=new Size(viewport.Width,S(height));
            maxScroll=Math.Max(0,page.Height-viewport.Height);
            StretchPage(page, page.Width/(420f*factor));
            ScrollTo(scrollTarget,true);
            railScroll.Visible=maxScroll>0;
            maximize.Text=WindowState==FormWindowState.Maximized?"❐":"□";
            maximize.AccessibleName=WindowState==FormWindowState.Maximized?"Restore window":"Maximize window";
            Skin.RoundWindow(this,WindowState==FormWindowState.Maximized?0:S(16));
        } finally{ResumeLayout(true);layingOut=false;}
    }
    void StretchPage(Control parent,float ratio){
        parent.SuspendLayout();
        foreach(Control child in parent.Controls){
            if(!placements.TryGetValue(child,out var design))continue;
            child.SetBounds((int)Math.Round(design.X*factor*ratio),S(design.Y),
                (int)Math.Round(design.Width*factor*ratio),child is TextBox?child.Height:S(design.Height));
            if(child.HasChildren)StretchPage(child,ratio);
        }
        parent.ResumeLayout(false);
    }
    void ScrollTo(float position,bool immediate){
        if(page==null)return;
        position=Math.Max(0,Math.Min(maxScroll,position));
        if(immediate)scrollTarget=position;
        scroll=position;
        int top=-(int)Math.Round(scroll);
        if(page.Top!=top){page.Top=top;railScroll.Invalidate();}
    }
    void RevealControl(Control control){
        if(viewport==null || page==null || !viewport.Contains(control) || maxScroll==0)return;
        int top=viewport.PointToClient(control.PointToScreen(Point.Empty)).Y;
        if(top<0)ScrollTo(scroll+top,true);
        else if(top+control.Height>viewport.Height)ScrollTo(scroll+top+control.Height-viewport.Height,true);
    }
    void QueueScroll(float delta){
        scrollTarget=Math.Max(0,Math.Min(maxScroll,scrollTarget+delta));
        if(!Motion||active!=null||refresh==null)ScrollTo(scrollTarget,true);
    }
    void DragScrollbar(int y){
        if(railScroll.Height>0)ScrollTo(maxScroll*((float)y/railScroll.Height),true);
    }
    sealed class WheelRouter:IMessageFilter {
        readonly MainWindow window;
        public WheelRouter(MainWindow w){window=w;}
        public bool PreFilterMessage(ref Message m){
            if(m.Msg!=0x20A || !window.ContainsFocus || !window.Enabled || window.maxScroll==0 || window.viewport==null)return false;
            var point=Cursor.Position;
            if(!window.viewport.RectangleToScreen(window.viewport.ClientRectangle).Contains(point) &&
               !window.railScroll.RectangleToScreen(window.railScroll.ClientRectangle).Contains(point))return false;
            short delta=unchecked((short)(m.WParam.ToInt64()>>16));
            window.QueueScroll(-delta/120f*window.S(65));
            return true;
        }
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys k){
        int index=(int)(k&Keys.KeyCode)-(int)Keys.D1;
        if((k&Keys.Modifiers)==Keys.Control && index>=0 && index<7){Build(index);return true;}
        if(k==Keys.PageDown || k==Keys.PageUp){QueueScroll((k==Keys.PageUp?-1:1)*viewport.Height*.8f);return true;}
        return base.ProcessCmdKey(ref msg,k);
    }
    readonly Button[] footerButtons=new Button[3],captionControls=new Button[2];
    Button themeButton;
    public void Build(int n){
        SuspendLayout();
        tab=n;tip.RemoveAll();buttons.Clear();placements.Clear();
        scroll=scrollTarget=0;
        while(Controls.Count>0)Controls[0].Dispose();
        BackColor=Bg;ForeColor=Fg;Skin.Scale=factor;
        nav=Add(this,new Pane(),0,0,214,620);
        nav.BackColor=Dark?Color.FromArgb(10,13,10):Color.FromArgb(232,243,239);
        nav.Paint+=Snow;
        nav.MouseDown+=(s,e)=>{if(e.Y<S(84))DragWindow(s,e);};
        var logo=Add(nav,new PictureBox{Image=brandArt,SizeMode=PictureBoxSizeMode.Zoom},17,15,56,56);
        logo.MouseDown+=DragWindow;
        var name=L(nav,"Snake V2",81,16,127,32);
        name.Font=new Font("Segoe UI Semibold",21*factor,GraphicsUnit.Pixel);
        name.MouseDown+=DragWindow;
        L(nav,"Windows recorder",81,49,126,16).ForeColor=Dark?Color.FromArgb(151,173,147):Fg;
        string[] glyphs={"","","","","","",""};
        for(int i=0;i<sections.Length;i++){
            int index=i;
            var link=(SmoothButton)B(nav,sections[i],14,91+i*39,186,()=>Build(index));
            link.Glyph=glyphs[i];link.Selected=i==n;link.Height=S(34);
        }
        status=L(nav,"",19,394,174,92);
        status.TextAlign=ContentAlignment.TopLeft;
        themeButton=B(nav,Dark?"Light mode":"Dark mode",14,520,186,()=>{c.Set("dark",!Dark);Changed("dark");Build(tab);});
        themeButton.Height=S(30);
        mast=Add(this,new Pane(),214,0,780,71);
        mast.MouseDown+=DragWindow;
        mast.MouseDoubleClick+=(s,e)=>{if(e.Button==MouseButtons.Left)ToggleMaximize();};
        heading=L(mast,sections[n],32,15,432,46);
        heading.Font=new Font("Segoe UI Semibold",26*factor,GraphicsUnit.Pixel);
        heading.MouseDown+=DragWindow;
        session=L(mast,"",510,23,113,31);
        session.Font=new Font("Segoe UI Semibold",10.8f*factor,GraphicsUnit.Pixel);
        captionControls[0]=B(mast,"—",1,18,34,()=>WindowState=FormWindowState.Minimized,"Minimize");
        maximize=(SmoothButton)B(mast,"□",40,18,34,ToggleMaximize,"Maximize or restore");
        captionControls[1]=B(mast,"×",80,18,34,Close,"Close Snake V2");
        foreach(SmoothButton b in new[]{(SmoothButton)captionControls[0],maximize,(SmoothButton)captionControls[1]}){
            b.CaptionButton=true;b.Height=S(33);b.Font=new Font("Segoe UI",18*factor,GraphicsUnit.Pixel);
        }
        captionControls[0].AccessibleName="Minimize";
        captionControls[1].AccessibleName="Close Snake V2";
        viewport=Add(this,new Pane(),246,75,698,470);
        page=Add(viewport,new Pane(),0,0,420,495);
        railScroll=Add(this,new Pane{Cursor=Cursors.Hand,AccessibleName="Settings scroll bar"},960,75,10,480);
        railScroll.Paint+=(s,e)=>{
            if(maxScroll==0)return;
            float height=Math.Max(S(20),railScroll.Height*(float)viewport.Height/page.Height);
            float y=(railScroll.Height-height)*scroll/maxScroll;
            Skin.Card(e.Graphics,new RectangleF(S(3),0,S(4),railScroll.Height),S(3),Skin.Border(Bg),Skin.Border(Bg));
            Skin.Card(e.Graphics,new RectangleF(S(1),y,S(8),height),S(4),Skin.Accent(Bg),Skin.Accent(Bg));
        };
        railScroll.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){dragScroll=true;railScroll.Capture=true;DragScrollbar(e.Y);}};
        railScroll.MouseMove+=(s,e)=>{if(dragScroll)DragScrollbar(e.Y);};
        railScroll.MouseCaptureChanged+=(s,e)=>{if(!railScroll.Capture)dragScroll=false;};
        railScroll.MouseUp+=(s,e)=>{dragScroll=false;railScroll.Capture=false;};
        switch(n){
            case 0:GeneralPage();break;case 1:OverlayPage();break;case 2:ShotPage();break;
            case 3:RecordPage();break;case 4:BroadcastPage();break;case 5:MediaPage();break;
            case 6:BenchmarkPage();break;
        }
        footer=Add(this,new Pane(),246,565,698,49);
        action=B(footer,"Record",0,8,156,ActionButton);
        ((SmoothButton)action).Primary=true;action.Height=S(32);
        footerButtons[0]=B(footer,"Hide",410,8,78,()=>Hide(),"Keep Snake running in the notification area");
        footerButtons[1]=B(footer,"Reset",494,8,78,Reset,"Restore the defaults for this PC");
        footerButtons[2]=B(footer,"Help",578,8,78,HelpPage);
        foreach(var b in footerButtons)b.Height=S(32);
        UpdateStatus();Relayout();ResumeLayout(true);
    }
}
}
