using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Collections.Generic;

[assembly: AssemblyVersion("0.2.0.0")]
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
    class Clip {
        public string Name;
        public bool Loop;
        public int[] Frames;
        public Clip(string line){
            var fields=line.Split(' ');
            Name=fields[0]; Loop=fields[1]=="loop";
            var frames=new List<int>();
            for(int i=2;i<fields.Length;i++){
                var pair=fields[i].Split(':');
                int id=int.Parse(pair[0]), count=int.Parse(pair[1]);
                for(int j=0;j<count;j++) frames.Add(id);
            }
            Frames=frames.ToArray();
        }
    }
    readonly List<Clip> clips=new List<Clip>();
    readonly Random random=new Random();
    readonly Queue<int> loaded=new Queue<int>();
    readonly string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Fanxuner","settings.txt");
    int nextChange, cursorIndex, drinks;
    bool automatic=true;
    readonly Stopwatch sinceDrink=new Stopwatch();
    readonly int[] widths={208,260,312,416,520};
    void Restore(){
        try {
            if(!File.Exists(settings))return;
            string[] a=File.ReadAllLines(settings);
            if(a.Length!=4)return;
            int x=int.Parse(a[0]),y=int.Parse(a[1]),w=int.Parse(a[2]);
            if(Array.IndexOf(widths,w)<0)return;
            width=w; automatic=a[3]=="True";
            Bounds=new Rectangle(Clamp(new Point(x,y)),new Size(w,w*10/13));
        } catch(IOException){} catch(UnauthorizedAccessException){} catch(FormatException){} catch(OverflowException){}
    }
    void Save(){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(settings));
            File.WriteAllLines(settings,new[]{Left.ToString(),Top.ToString(),width.ToString(),automatic.ToString()});
        } catch(IOException){} catch(UnauthorizedAccessException){}
    }
    readonly Dictionary<int,IntPtr> pictures=new Dictionary<int,IntPtr>();
    readonly Stopwatch clock=new Stopwatch();
    readonly Timer timer=new Timer();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
    int mode, last=-1, width=312;
    bool moving, pressed;
    Point down, start;
    Pet() {
        Text="梵醺儿 · v0.2";
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false; TopMost=true;
        StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        Bounds=new Rectangle(area.Right-width-36,area.Bottom-width*10/13-12,width,width*10/13);
        menu.Font=new Font("Microsoft YaHei UI",10);
        Restore();
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("clips.txt"))){
            string row;
            while((row=reader.ReadLine())!=null)
                if(row.Trim().Length>0) clips.Add(new Clip(row.Trim()));
        }
        for(int i=0;i<clips.Count;i++){
            int index=i;
            menu.Items.Add(clips[i].Name,null,delegate{SelectClip(index);});
        }
        menu.Items.Add(new ToolStripSeparator());
        var shuffle=new ToolStripMenuItem("随机待机"){Checked=automatic};
        shuffle.Click+=delegate{
            automatic=!automatic; shuffle.Checked=automatic;
            nextChange=(int)clock.ElapsedMilliseconds+random.Next(8000,15001);
            Save();
        };
        menu.Items.Add(shuffle);
        var resize=new ToolStripMenuItem("大小");
        foreach(int w in widths){
            int value=w;
            resize.DropDownItems.Add(w+" px",null,delegate{
                var anchor=new Point(Left+Width/2,Bottom);
                width=value; ClearFrames();
                Bounds=new Rectangle(Clamp(new Point(anchor.X-width/2,anchor.Y-width*10/13)),new Size(width,width*10/13));
                last=-1; Render(); Save();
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
            for(int i=0;i<clips.Count;i++) ((ToolStripMenuItem)menu.Items[i]).Checked=i==mode;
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
    void SelectClip(int index){cursorIndex=index; Play(index);}
    void Play(int index){
        mode=index; nextChange=random.Next(8000,15001);
        clock.Restart();timer.Start();Render();
    }
    void Drink(){
        if(sinceDrink.ElapsedMilliseconds>30000)drinks=0;
        sinceDrink.Restart();
        var order=new[]{5,7,8,9};
        SelectClip(order[drinks]);
        drinks=(drinks+1)%order.Length;
    }
    void ClearFrames(){foreach(var h in pictures.Values) DeleteObject(h);pictures.Clear();loaded.Clear();}
    void Render(){RenderAt(clock.ElapsedMilliseconds);}
    void RenderAt(long elapsed){
        var clip=clips[mode];
        long tick=elapsed*24/1000;
        if(!clip.Loop && tick>=clip.Frames.Length){Play(0);return;}
        if(automatic && elapsed>=nextChange && !pressed && !menu.Visible){
            int index=random.Next(clips.Count-1);
            if(index>=mode) index++;
            cursorIndex=index; Play(index);return;
        }
        int id=clip.Frames[tick%clip.Frames.Length];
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
                // Bound native bitmap memory, even at the largest window size.
                if(loaded.Count>=28){
                    int victim=loaded.Dequeue();
                    DeleteObject(pictures[victim]);pictures.Remove(victim);
                }
                loaded.Enqueue(id);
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
        if(moving){ Save();return; }
        // The cups and counter stay clickable even as foreground props change.
        if(e.Y>=Height*77/100) Drink();
        else SelectClip((cursorIndex+1)%clips.Count);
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

