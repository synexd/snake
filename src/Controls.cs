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
class Frame:Pane {
    public Color Edge;
    public int Gap;
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        using(var pen=new Pen(Edge))e.Graphics.DrawRectangle(pen,0,Gap,Width-1,Height-Gap-1);
        if(Text.Length!=0){
            int w=TextRenderer.MeasureText(Text,Font).Width;
            TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(Gap+2,0,w,Gap*2+2),ForeColor,BackColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);
        }
    }
}
class Tick:CheckBox {
    public bool Round;
    protected override void OnPaint(PaintEventArgs e){
        bool dark=BackColor.R<90;
        var g=e.Graphics;g.Clear(BackColor);
        int d=(int)Math.Round(Font.Height*.86);
        var box=new Rectangle(1,(Height-d)/2,d,d);
        using(var f=new SolidBrush(dark?Color.FromArgb(46,46,46):Checked?Color.FromArgb(0,105,185):Color.White))
        using(var p=new Pen(dark?Color.FromArgb(72,72,72):Color.Gray)){
            if(Round){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.FillEllipse(f,box);g.DrawEllipse(p,box);
                if(Checked){box.Inflate(-2,-2);g.FillEllipse(Brushes.White,box);}
            }else{
                g.FillRectangle(f,box);g.DrawRectangle(p,box);
                if(Checked){
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    using(var m=new Pen(dark?Color.FromArgb(108,243,72):Color.White,Math.Max(1.5f,d/7f)))
                    g.DrawLines(m,new[]{new Point(3,box.Top+d/2),new Point(1+d*2/5,box.Bottom-2),new Point(box.Right-1,box.Top+2)});
                }
            }
        }
        TextRenderer.DrawText(g,Text,Font,new Rectangle(d+5,0,Width-d-5,Height),Enabled?ForeColor:Color.Gray,TextFormatFlags.Left|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,ForeColor,BackColor);
    }
}
class Pick:ComboBox {
    public Pick(){
        DropDownStyle=ComboBoxStyle.DropDownList;DrawMode=DrawMode.OwnerDrawFixed;
        FlatStyle=FlatStyle.Flat;IntegralHeight=false;
    }
    protected override void OnDrawItem(DrawItemEventArgs e){
        bool sel=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
        Color fg=Enabled?(sel?Color.White:ForeColor):Color.Gray;
        var bg=sel?Color.FromArgb(0,120,215):BackColor;
        using(var b=new SolidBrush(bg))e.Graphics.FillRectangle(b,e.Bounds);
        if(e.Index>=0)TextRenderer.DrawText(e.Graphics,Items[e.Index].ToString(),Font,e.Bounds,fg,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(m.Msg==15 && IsHandleCreated && BackColor.R<100){
            using(var g=Graphics.FromHwnd(Handle)){
                int cx=Width-Height/2-1,cy=Height/2,d=Height/4;
                using(var b=new SolidBrush(Color.FromArgb(48,48,48)))g.FillRectangle(b,Width-Height,0,Height,Height);
                g.DrawRectangle(Pens.DimGray,0,0,Width-1,Height-1);
                g.FillPolygon(Enabled?Brushes.White:Brushes.Gray,new[]{new Point(cx-d,cy-d/2),new Point(cx+d,cy-d/2),new Point(cx,cy+d/2+1)});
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
    Color Bg=>Dark?Color.FromArgb(16,16,16):Color.FromArgb(239,239,239);
    Color Fg=>Dark?Color.White:Color.Black;
    Color Edge=>Dark?Color.FromArgb(72,72,72):Color.FromArgb(216,216,216);
    Color Field=>Dark?Bg:Color.White;
    Color Btn=>Dark?Color.FromArgb(48,48,48):Color.White;
    readonly string[] sections={"General","FPS Overlay","Screenshot","Record Movie","Broadcast","Media Overlay","Benchmark"};
    float factor;
    int S(int i)=>(int)Math.Round(i*factor);
    T Add<T>(Control parent,T control,int x,int y,int w,int h,string info=null) where T:Control{
        control.Font=Font;control.Bounds=new Rectangle(S(x),S(y),S(w),S(h));
        control.BackColor=Bg;control.ForeColor=Fg;parent.Controls.Add(control);
        if(info!=null)tip.SetToolTip(control,info);
        return control;
    }
    Label L(Control p,string text,int x,int y,int w,int h=17){
        return Add(p,new Label{Text=text,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true},x,y,w,h);
    }
    Button B(Control p,string text,int x,int y,int w,Action action,string info=null){
        var b=Add(p,new Button{Text=text,FlatStyle=FlatStyle.Flat,UseMnemonic=false,TabStop=true,Cursor=Cursors.Hand},x,y,w,22,info);
        b.BackColor=Btn;b.FlatAppearance.BorderColor=Dark?Edge:Color.Silver;
        b.FlatAppearance.MouseOverBackColor=Dark?Color.FromArgb(65,65,65):Color.AliceBlue;
        b.Click+=(s,e)=>Safe(action);return b;
    }
    Frame Group(Control parent,string label,int x,int y,int w,int h,string key=null,int labelW=0){
        var fr=Add(parent,new Frame{Gap=S(9),Edge=Edge,Text=key==null?label:""},x,y,w,h);
        if(key!=null)Check(fr,key,label,10,0,labelW==0?TextRenderer.MeasureText(label,Font).Width*100/S(100)+22:labelW);
        return fr;
    }
    Tick Check(Control parent,string key,string text,int x,int y,int w,string info=null,Action changed=null){
        var chk=Add(parent,new Tick{Text=text,Checked=c.On(key),AutoSize=false,UseVisualStyleBackColor=false,Cursor=Cursors.Hand},x,y,w,18,info);
        chk.CheckedChanged+=(s,e)=>{c.Set(key,chk.Checked);Changed(key);changed?.Invoke();};
        return chk;
    }
    Pick Combo(Control parent,string k,IEnumerable<string> options,int x,int y,int w,int dropdown=0,Action change=null,string info=null,string[] values=null){
        var cb=Add(parent,new Pick(),x,y,w,20,info);
        cb.BackColor=Field; cb.ItemHeight=S(14);
        var opts=options.ToArray();cb.Items.AddRange(opts);
        cb.DropDownHeight=S(Math.Min(280,14*opts.Length+3));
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
        Check(p,k,mic?"Microphone:":live?"Game sound:":"Main sound:",8,y,85);
        Combo(p,k+"Id",devices.Values,93,y-1,live?181:199,310,null,"Selected Windows audio endpoint",devices.Keys.ToArray());
        L(p,"Volume:",live?279:296,y,47);
        Combo(p,k+"Vol",Config.Volumes,live?328:345,y-1,live?70:46);
    }
    public void Build(int n){
        SuspendLayout();tab=n;tip.RemoveAll();
        while(Controls.Count>0)Controls[0].Dispose();
        BackColor=Bg;ForeColor=Fg;
        nav=Add(this,new Pane(),12,16,129,328);
        if(!Dark){nav.BackColor=Color.White;nav.BorderStyle=BorderStyle.FixedSingle;}
        for(int i=0;i<sections.Length;i++){
            int j=i;var item=L(nav,sections[i],2,3+i*17,TextRenderer.MeasureText(sections[i],Font).Width*100/S(100)+1,16);
            item.BackColor=i==n?(Dark?Btn:Color.FromArgb(0,120,215)):nav.BackColor;
            item.ForeColor=i==n?Color.White:Fg;
            item.Cursor=Cursors.Hand;item.Click+=(s,e)=>Safe(()=>Build(j));
        }
        page=Add(this,new Pane(),160,19,420,495);
        switch(n){
            case 0:GeneralPage();break;case 1:OverlayPage();break;case 2:ShotPage();break;
            case 3:RecordPage();break;case 4:BroadcastPage();break;case 5:MediaPage();break;
            case 6:BenchmarkPage();break;
        }
        B(this,Dark?"Switch to Classic UI Skin":"Switch to Dark UI Skin",12,524,145,()=>{c.Set("dark",!Dark);Changed("dark");Build(tab);});
        action=B(this,"",170,524,145,()=>ActionButton(),null);
        B(this,"Hide",337,524,73,()=>Hide(),"Keep Snake running in the notification area");
        B(this,"Default",421,524,73,Reset,"Reset all Snake settings to the defaults for this PC");
        B(this,"Help",504,524,73,HelpPage);
        status=L(this,"",13,366,143,141);status.TextAlign=ContentAlignment.TopLeft;
        UpdateStatus();ResumeLayout(true);
    }
}
}
