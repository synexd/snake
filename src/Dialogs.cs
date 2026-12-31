using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Snake {
class SnakeDialog:Form {
    readonly float scale;
    readonly Color text;
    protected static readonly Color Muted=Color.FromArgb(147,164,144);
    public SnakeDialog(Color background,Color foreground,Font font,float scale,string title,int width,int height){
        this.scale=scale;text=foreground;
        BackColor=background;ForeColor=foreground;Font=font;Text=title;
        AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;DoubleBuffered=true;
        ClientSize=new Size(Px(width),Px(height));
        Shown+=(s,e)=>Skin.RoundWindow(this,Px(16));
        var label=Label(title,22,12,width-76,36);
        label.Font=new Font("Segoe UI Semibold",20*scale,GraphicsUnit.Pixel);
        Button("×",width-53,13,34,32,DialogResult.Cancel);
    }
    protected int Px(float n)=>(int)Math.Round(n*scale);
    protected T Put<T>(T control,int x,int y,int width,int height) where T:Control {
        control.Font=Font;control.ForeColor=text;control.BackColor=BackColor;
        control.Bounds=new Rectangle(Px(x),Px(y),Px(width),Px(height));
        Controls.Add(control);
        return control;
    }
    protected Label Label(string value,int x,int y,int width,int height){
        return Put(new Label{Text=value,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft},x,y,width,height);
    }
    protected SmoothButton Button(string text,int x,int y,int width,int height,DialogResult result=DialogResult.None,bool primary=false){
        return Put(new SmoothButton{Text=text,Primary=primary,DialogResult=result},x,y,width,height);
    }
    protected TextBox Entry(string value,int x,int y,int width,int height){
        var shell=Put(new FieldPane(),x,y,width,height);
        var field=new TextBox{
            Text=value,Font=Font,ForeColor=text,BackColor=Skin.Surface(BackColor),BorderStyle=BorderStyle.None,
            Location=new Point(Px(9),Px(6)),Width=Px(width-18)
        };
        shell.Controls.Add(field);return field;
    }
    protected override void OnPaint(PaintEventArgs e){
        Skin.Card(e.Graphics,new RectangleF(.5f,.5f,Width-1,Height-1),Px(16),BackColor,Skin.Border(BackColor));
    }
}
sealed class ColorPicker:SnakeDialog {
    static readonly string[] Presets={"FFFFFF","69FF39","24E69E","2CE3FF","56A7FF","A78AFF","FF5D87","FFDA50"};
    readonly Pane field,hue,preview;
    readonly Label sample;
    readonly TextBox hex;
    double angle=100,sat,value;
    bool updating;
    public Color Choice{get;private set;}
    public ColorPicker(Color bg,Color fg,Font font,float scale,Color initial)
        :base(bg,fg,font,scale,"FPS font color",436,351){
        field=Put(new Pane{Cursor=Cursors.Cross,AccessibleName="Saturation and brightness"},22,61,348,159);
        hue=Put(new Pane{Cursor=Cursors.Hand,AccessibleName="Hue"},382,61,31,159);
        preview=Put(new Pane(),22,238,125,42);
        sample=Label("120 FPS",27,242,110,32);
        sample.BringToFront();
        sample.Font=new Font("Segoe UI Semibold",16*scale,GraphicsUnit.Pixel);
        hex=Entry("",276,243,137,29);
        hex.MaxLength=7;hex.AccessibleName="Hex color";
        Label("Hex color",198,243,75,29);
        var original=Choice=initial;
        field.Paint+=PaintField;
        hue.Paint+=PaintHue;
        preview.Paint+=(s,e)=>Skin.Card(e.Graphics,new RectangleF(.6f,.6f,preview.Width-1,preview.Height-1),Px(7),
            sample.BackColor,Skin.Border(BackColor));
        WatchDrag(field,p=>{
            sat=Clamp(p.X/(double)Math.Max(1,field.Width-1));
            value=1-Clamp(p.Y/(double)Math.Max(1,field.Height-1));SetChoice(FromHsv(angle,sat,value));
        });
        WatchDrag(hue,p=>{
            angle=359.99*Clamp(p.Y/(double)Math.Max(1,hue.Height-1));
            SetChoice(FromHsv(angle,sat,value));
        });
        hex.TextChanged+=(s,e)=>{if(!updating && TryHex(out Color color))ReadColor(color,false);};
        for(int i=0;i<Presets.Length;i++){
            Color color=ColorTranslator.FromHtml("#"+Presets[i]);
            var option=Button("",22+i*26,303,22,24);
            option.AccessibleName="#"+Presets[i];
            option.Sample=color;
            option.Click+=(s,e)=>ReadColor(color,true);
        }
        var cancel=Button("Cancel",248,298,73,34,DialogResult.Cancel);
        var done=Button("Apply",330,298,83,34,DialogResult.None,true);
        done.Click+=(s,e)=>{
            if(TryHex(out Color color)){ReadColor(color,true);DialogResult=DialogResult.OK;}
            else {hex.SelectAll();hex.Focus();System.Media.SystemSounds.Beep.Play();}
        };
        AcceptButton=done;CancelButton=cancel;
        ReadColor(original,true);
    }
    bool TryHex(out Color color){
        var text=hex.Text.TrimStart('#');
        if(text.Length==6 && int.TryParse(text,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out int rgb)){
            color=Color.FromArgb(unchecked((int)0xff000000)|rgb);return true;
        }
        color=Color.Empty;return false;
    }
    void ReadColor(Color color,bool updateHex){
        if(color.R!=color.G || color.G!=color.B)angle=color.GetHue();
        double high=Math.Max(color.R,Math.Max(color.G,color.B)),low=Math.Min(color.R,Math.Min(color.G,color.B));
        value=high/255;sat=high==0?0:(high-low)/high;
        SetChoice(color,updateHex);
    }
    void SetChoice(Color color,bool updateHex=true){
        Choice=color;
        if(updateHex){updating=true;hex.Text="#"+(color.ToArgb()&0xffffff).ToString("X6");updating=false;}
        sample.ForeColor=color;
        sample.BackColor=color.GetBrightness()<.23f?Color.FromArgb(199,209,198):Color.FromArgb(12,16,12);
        preview.Invalidate();field.Invalidate();hue.Invalidate();
    }
    void PaintField(object sender,PaintEventArgs e){
        var bounds=field.ClientRectangle;
        using(var shape=Skin.Outline(bounds,Px(8)))
        using(var tint=new LinearGradientBrush(bounds,Color.White,FromHsv(angle,1,1),0f))
        using(var shade=new LinearGradientBrush(bounds,Color.FromArgb(0,0,0,0),Color.Black,90)){
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            e.Graphics.FillPath(tint,shape);e.Graphics.FillPath(shade,shape);
        }
        float x=Px(6)+(float)sat*(field.Width-Px(12)),y=Px(6)+(float)(1-value)*(field.Height-Px(12));
        using(var outline=new Pen(Color.Black,Px(3)))e.Graphics.DrawEllipse(outline,x-Px(5),y-Px(5),Px(10),Px(10));
        e.Graphics.DrawEllipse(Pens.White,x-Px(5),y-Px(5),Px(10),Px(10));
    }
    void PaintHue(object sender,PaintEventArgs e){
        var bounds=hue.ClientRectangle;
        using(var shape=Skin.Outline(bounds,Px(7)))
        using(var gradient=new LinearGradientBrush(bounds,Color.Red,Color.Red,90)){
            gradient.InterpolationColors=new ColorBlend{
                Colors=new[]{Color.Red,Color.Yellow,Color.Lime,Color.Cyan,Color.Blue,Color.Magenta,Color.Red},
                Positions=new[]{0f,1/6f,2/6f,.5f,4/6f,5/6f,1f}
            };
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            e.Graphics.FillPath(gradient,shape);
        }
        float y=Px(3)+(float)(angle/360)*(hue.Height-Px(7));
        e.Graphics.DrawRectangle(Pens.Black,1,y-2,hue.Width-3,4);
        e.Graphics.DrawLine(Pens.White,2,y,hue.Width-3,y);
    }
    static void WatchDrag(Control control,Action<Point> update){
        control.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){control.Capture=true;update(e.Location);}};
        control.MouseMove+=(s,e)=>{if(control.Capture)update(e.Location);};
        control.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left)control.Capture=false;};
    }
    static double Clamp(double x)=>Math.Max(0,Math.Min(1,x));
    static Color FromHsv(double hue,double saturation,double brightness){
        double c=brightness*saturation,x=c*(1-Math.Abs(hue/60%2-1)),m=brightness-c;
        double r=0,g=0,b=0;
        switch((int)(hue/60)){
            case 0:r=c;g=x;break;case 1:r=x;g=c;break;case 2:g=c;b=x;break;
            case 3:g=x;b=c;break;case 4:r=x;b=c;break;default:r=c;b=x;break;
        }
        return Color.FromArgb((int)Math.Round((r+m)*255),(int)Math.Round((g+m)*255),(int)Math.Round((b+m)*255));
    }
}
sealed class LocationPicker:SnakeDialog {
    [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hwnd,string app,string id);
    readonly TextBox path;
    readonly ListBox entries;
    readonly Label hint;
    readonly bool images;
    string folder;
    public string Choice{get;private set;}
    sealed class EntryItem {
        public string Path,Name;
        public bool Directory;
        public override string ToString()=>Name;
    }
    public LocationPicker(Color bg,Color fg,Font font,float scale,string start,bool images)
        :base(bg,fg,font,scale,images?"Choose an overlay image":"Choose a folder",560,426){
        this.images=images;
        path=Entry(start,22,57,436,32);
        path.AccessibleName="Full path";
        var go=Button("Go",470,57,68,32);
        go.Click+=(s,e)=>Navigate(path.Text);
        path.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Navigate(path.Text);}};
        entries=Put(new ListBox{
            BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=Px(25),
            AccessibleName="Files and folders"
        },22,103,516,236);
        entries.BackColor=Skin.Surface(bg);
        if(Skin.Dark(bg))SetWindowTheme(entries.Handle,"DarkMode_Explorer",null);
        entries.DrawItem+=(s,e)=>{
            if(e.Index<0)return;
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using(var b=new SolidBrush(selected?Skin.Mix(entries.BackColor,Skin.Accent(bg),.17f):entries.BackColor))
                e.Graphics.FillRectangle(b,e.Bounds);
            var item=(EntryItem)entries.Items[e.Index];
            var r=Rectangle.Inflate(e.Bounds,-Px(8),0);
            TextRenderer.DrawText(e.Graphics,(item.Directory?"▸   ":"     ")+item.Name,Font,r,
                selected?Skin.Accent(bg):fg,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        };
        entries.DoubleClick+=(s,e)=>OpenEntry();
        entries.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;OpenEntry();}};
        hint=Label("",22,343,516,31);
        hint.AutoEllipsis=true;
        var add=Button("New folder",22,377,110,32);
        add.Visible=!images;
        add.Click+=(s,e)=>{
            string typed=path.Text.Trim();
            try{
                if(!Path.IsPathRooted(typed) || Directory.Exists(typed))throw new IOException("Enter a new full folder path, then select New folder.");
                Directory.CreateDirectory(typed);
                Navigate(typed);
            }catch(Exception ex){hint.Text=ex.Message;}
        };
        CancelButton=Button("Cancel",354,377,84,32,DialogResult.Cancel);
        var accept=Button(images?"Use image":"Use folder",447,377,91,32,DialogResult.None,true);
        accept.Click+=(s,e)=>{
            if(images){
                if(entries.SelectedItem is EntryItem item && !item.Directory)SelectPath(item.Path);
                else if(IsImage(path.Text))SelectPath(path.Text);
                else hint.Text="Select a PNG, JPG, BMP or WebP image.";
            }else{
                string target=entries.SelectedItem is EntryItem item && path.Text==folder?item.Path:path.Text;
                if(Directory.Exists(target))SelectPath(target);else hint.Text="Choose an existing folder or create one.";
            }
        };
        string first=File.Exists(start)?Path.GetDirectoryName(start):start;
        if(!Directory.Exists(first))first=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Navigate(first);
    }
    static bool IsImage(string file)=>File.Exists(file) &&
        new[]{".png",".jpg",".jpeg",".bmp",".webp"}.Contains(Path.GetExtension(file).ToLowerInvariant());
    void SelectPath(string selected){Choice=Path.GetFullPath(selected);DialogResult=DialogResult.OK;}
    void OpenEntry(){
        if(!(entries.SelectedItem is EntryItem selected))return;
        if(selected.Directory)Navigate(selected.Path);
        else SelectPath(selected.Path);
    }
    void Navigate(string directory){
        try {
            if(images && IsImage(directory)){SelectPath(directory);return;}
            var location=new DirectoryInfo(directory.Trim());
            if(!location.Exists)throw new IOException("This folder could not be found.");
            var items=location.EnumerateDirectories().OrderBy(d=>d.Name,StringComparer.OrdinalIgnoreCase)
                .Select(d=>new EntryItem{Path=d.FullName,Name=d.Name,Directory=true}).ToList();
            if(images)items.AddRange(location.EnumerateFiles().Where(d=>IsImage(d.FullName))
                .OrderBy(d=>d.Name,StringComparer.OrdinalIgnoreCase).Select(d=>new EntryItem{Path=d.FullName,Name=d.Name}));
            if(location.Parent!=null)items.Insert(0,new EntryItem{Path=location.Parent.FullName,Name="Parent folder",Directory=true});
            else items.InsertRange(0,DriveInfo.GetDrives().Where(d=>d.IsReady && d.Name!=location.Root.FullName)
                .Select(d=>new EntryItem{Path=d.Name,Name=d.Name,Directory=true}));
            entries.BeginUpdate();
            try{entries.Items.Clear();entries.Items.AddRange(items.Cast<object>().ToArray());}
            finally{entries.EndUpdate();}
            path.Text=folder=location.FullName;
            hint.Text=images?"Double-click an image to select it.":"Open a folder or enter its full path.";
        }catch(Exception ex){hint.Text=ex.Message;}
    }
}
partial class MainWindow {
    bool Prompt(string title,string message,string verb,bool cancel=false){
        using(var dialog=new PromptDialog(Bg,Fg,Font,factor,title,message,verb,cancel))
            return dialog.ShowDialog(this)==DialogResult.OK;
    }
}
sealed class PromptDialog:SnakeDialog {
    public PromptDialog(Color bg,Color fg,Font font,float scale,string title,string message,string verb,bool cancel)
        :base(bg,fg,font,scale,title,440,238){
        Label(message,22,58,395,114).TextAlign=ContentAlignment.TopLeft;
        var action=Button(verb,312,184,106,32,DialogResult.OK,true);
        if(cancel){var back=Button("Cancel",216,184,88,32,DialogResult.Cancel);CancelButton=back;ActiveControl=back;}
        else{AcceptButton=action;CancelButton=action;}
    }
}
}
