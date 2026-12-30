using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Collections.Generic;

[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyProduct("梵醺儿桌宠")]
class Pet : Form {
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    struct Blend { public byte op, flags, opacity, alpha; }
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", SetLastError=true)]
    static extern bool UpdateLayeredWindow(IntPtr wnd, IntPtr dest, ref Point pos, ref Size size,
        IntPtr src, ref Point origin, int key, ref Blend fx, int flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    protected override CreateParams CreateParams {
        get { var cp=base.CreateParams; cp.ExStyle |= 0x80000 | 0x80; return cp; }
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    // Source time is measured in 1/24 second ticks, including held frames.
    readonly int[][] clips={
        new[]{4,5,6,6,6,6,10,10,12,12,14,14},
        new[]{407,410,413,416,419,422,425,428},
        new[]{670,670,670,670,674,674,674,677,677,677,677,681,681,681,684,684,684}
    };
    readonly Dictionary<int,IntPtr> pictures=new Dictionary<int,IntPtr>();
    readonly Stopwatch clock=new Stopwatch();
    readonly Timer timer=new Timer();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
    int mode, last=-1, width=312;
    bool moving, pressed;
    Point down, start;
    Pet() {
        Text="梵醺儿 · v0.1";
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        Bounds=new Rectangle(area.Right-width-36,area.Bottom-width*10/13-12,width,width*10/13);
        menu.Font=new Font("Microsoft YaHei UI",10);
        string[] names={"闭眼摇晃","螺旋眼","歪头晃动"};
        for(int i=0;i<3;i++){
            int index=i;
            menu.Items.Add(names[i],null,delegate{Play(index);});
        }
        menu.Items.Add(new ToolStripSeparator());
        var resize=new ToolStripMenuItem("大小");
        foreach(int w in new[]{208,260,312,416,520}){
            int value=w;
            resize.DropDownItems.Add(w+" px",null,delegate{
                var anchor=new Point(Left+Width/2,Bottom);
                width=value; ClearFrames();
                Bounds=new Rectangle(Clamp(new Point(anchor.X-width/2,anchor.Y-width*10/13)),new Size(width,width*10/13));
                last=-1; Render();
            });
        }
        menu.Items.Add(resize);
        var pause=new ToolStripMenuItem("暂停动画");
        pause.Click+=delegate{
            if(clock.IsRunning){clock.Stop();timer.Stop();pause.Checked=true;}
            else {clock.Start();timer.Start();pause.Checked=false;}
        };
        menu.Items.Add(pause);
        menu.Opening+=delegate{
            for(int i=0;i<3;i++) ((ToolStripMenuItem)menu.Items[i]).Checked=i==mode;
            pause.Checked=!clock.IsRunning;
            foreach(ToolStripMenuItem item in resize.DropDownItems) item.Checked=item.Text==width+" px";
        };
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出梵醺儿",null,delegate{Close();});
        timer.Interval=15; timer.Tick+=delegate{Render();};
        Shown+=delegate{Play(0);};
        FormClosed+=delegate{timer.Dispose();ClearFrames();DeleteDC(dc);menu.Dispose();};
    }
    Point Clamp(Point p){
        var a=Screen.FromPoint(new Point(p.X+width/2,p.Y+width*5/13)).WorkingArea;
        return new Point(Math.Max(a.Left,Math.Min(p.X,a.Right-width)),
                         Math.Max(a.Top,Math.Min(p.Y,a.Bottom-width*10/13)));
    }
    void Play(int index){mode=index;clock.Restart();timer.Start();Render();}
    void ClearFrames(){foreach(var h in pictures.Values) DeleteObject(h);pictures.Clear();}
    void Render(){
        var seq=clips[mode];
        int id=seq[(clock.ElapsedMilliseconds*24/1000/(mode==1?3:1))%seq.Length];
        if(id==last) return;
        var size=new Size(width,width*10/13);
        if(!pictures.ContainsKey(id)){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(id+".png"))
            using(var img=Image.FromStream(stream))
            using(var bmp=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb)){
                using(var g=Graphics.FromImage(bmp)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.DrawImage(img,new Rectangle(Point.Empty,size));
                }
                pictures[id]=bmp.GetHbitmap(Color.FromArgb(0));
            }
        }
        var old=SelectObject(dc,pictures[id]);
        var p=Location;var zero=Point.Empty;
        var blend=new Blend{opacity=255,alpha=1};
        bool ok=UpdateLayeredWindow(Handle,IntPtr.Zero,ref p,ref size,dc,ref zero,0,ref blend,2);
        SelectObject(dc,old);
        if(!ok) throw new System.ComponentModel.Win32Exception();
        last=id;
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button==MouseButtons.Left){
            down=Cursor.Position;start=Location;moving=false;pressed=true;Capture=true;
        }
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(!pressed || !Capture) return;
        int dx=Cursor.Position.X-down.X,dy=Cursor.Position.Y-down.Y;
        if(Math.Abs(dx)+Math.Abs(dy)>4) moving=true;
        if(moving) Location=Clamp(new Point(start.X+dx,start.Y+dy));
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(e.Button==MouseButtons.Right){menu.Show(Cursor.Position);return;}
        if(e.Button!=MouseButtons.Left || !pressed) return;
        pressed=false;Capture=false;
        if(!moving) Play((mode+1)%3);
    }
    [STAThread] static void Main(){
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        using(var mutex=new System.Threading.Mutex(false,"FanxunerPet_v01")){
            try{if(!mutex.WaitOne(0))return;}catch(System.Threading.AbandonedMutexException){}
            Application.Run(new Pet());
        }
    }
}

