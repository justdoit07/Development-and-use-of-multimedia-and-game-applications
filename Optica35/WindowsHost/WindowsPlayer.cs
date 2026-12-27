using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Media;
using System.Reflection;
using System.Windows.Forms;
using FocusLab;

namespace FocusWindows
{
    public sealed class WindowsCanvas : ISurface, IDisposable
    {
        public Graphics G;
        readonly Bitmap art;
        readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
        readonly Dictionary<int,SolidBrush> brushes=new Dictionary<int,SolidBrush>();
        readonly Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
        readonly StringFormat format=(StringFormat)StringFormat.GenericTypographic.Clone();
        public WindowsCanvas()
        {
            using(Stream s=typeof(WindowsCanvas).Assembly.GetManifestResourceStream("OpticalBench.jpg"))
            using(var im=Image.FromStream(s)) art=new Bitmap(im);
            format.FormatFlags|=StringFormatFlags.NoWrap;
        }
        SolidBrush Brush(int rgb)
        {
            SolidBrush b;
            if(!brushes.TryGetValue(rgb,out b))brushes[rgb]=b=new SolidBrush(Color.FromArgb(255,rgb>>16,(rgb>>8)&255,rgb&255));
            return b;
        }
        public void Box(float x,float y,float w,float h,int c){G.FillRectangle(Brush(c),x,y,w,h);}
        public void Line(float x,float y,float u,float v,float width,int c)
        {
            string key=c+"/"+width;Pen pen;
            if(!pens.TryGetValue(key,out pen))pens[key]=pen=new Pen(Brush(c),width);
            G.DrawLine(pen,x,y,u,v);
        }
        public void Dot(float x,float y,float r,int c){G.FillEllipse(Brush(c),x-r,y-r,r*2,r*2);}
        public void Text(string s,float x,float y,float w,float h,int size,int c,bool bold,bool serif)
        {
            string k=size+"/"+bold+"/"+serif;Font f;
            if(!fonts.TryGetValue(k,out f))fonts[k]=f=new Font(serif?"Georgia":"Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            G.DrawString(s,f,Brush(c),new RectangleF(x,y,w,h),format);
        }
        public void Art(float x,float y,float w,float h)
        {
            float scale=Math.Max(w/art.Width,h/art.Height);
            var src=new RectangleF((art.Width-w/scale)/2,(art.Height-h/scale)/2,w/scale,h/scale);
            G.DrawImage(art,new RectangleF(x,y,w,h),src,GraphicsUnit.Pixel);
        }
        public void Draw(Graphics graphics,Size bounds,Interface view)
        {
            G=graphics;var previous=G.Save();
            G.Clear(Color.FromArgb(20,44,50));
            float k=Math.Min(bounds.Width/1280f,bounds.Height/760f);
            if(k>0)
            {
                G.TranslateTransform((bounds.Width-1280*k)/2,(bounds.Height-760*k)/2);
                G.ScaleTransform(k,k);G.SmoothingMode=SmoothingMode.AntiAlias;
                G.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;view.Paint(this);
            }
            G.Restore(previous);G=null;
        }
        public void Dispose()
        {
            art.Dispose();format.Dispose();foreach(var f in fonts.Values)f.Dispose();
            foreach(var p in pens.Values)p.Dispose();foreach(var b in brushes.Values)b.Dispose();
        }
    }

    public sealed class LabWindow : Form
    {
        public readonly Session State;
        public readonly Interface View;
        public readonly WindowsCanvas Canvas=new WindowsCanvas();
        readonly Timer timer=new Timer();
        readonly Stopwatch time=Stopwatch.StartNew();
        readonly Dictionary<string,SoundPlayer> sounds=new Dictionary<string,SoundPlayer>();
        double previous;
        public LabWindow(string dataFolder)
        {
            Text="Фокус — лаборатория геометрической оптики"; DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
            Rectangle area=Screen.PrimaryScreen.WorkingArea;
            float k=Math.Min(1,Math.Min((area.Width-32)/1280f,(area.Height-70)/760f));
            ClientSize=new Size((int)(1280*k),(int)(760*k));MinimumSize=new Size(810,498);
            var icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);if(icon!=null)Icon=icon;
            State=new Session(new Journal(dataFolder));
            View=new Interface(State,new IBeam[]{new Beam(0),new Beam(1),new Beam(2)});
            foreach(string cue in new[]{"tap","miss","success"})
            {
                var stream=typeof(LabWindow).Assembly.GetManifestResourceStream(cue+".wav");
                var sound=new SoundPlayer(stream);sounds.Add(cue,sound);
            }
            State.Audio=Play;State.Quit=Close;KeyPreview=true;
            timer.Interval=32;timer.Tick+=delegate {double now=time.Elapsed.TotalSeconds;
                View.Tick(now-previous);previous=now;if(State.Page==Page.Lab && !State.Frozen && !State.Help) Invalidate();};
            timer.Start();ResizeRedraw=true;
        }
        void Play(string cue){try{sounds[cue].Play();}catch(InvalidOperationException){}}
        PointF Logical(Point p)
        {
            float k=Math.Min(ClientSize.Width/1280f,ClientSize.Height/760f);
            return new PointF((p.X-(ClientSize.Width-1280*k)/2)/k,(p.Y-(ClientSize.Height-760*k)/2)/k);
        }
        protected override void OnPaint(PaintEventArgs e){Canvas.Draw(e.Graphics,ClientSize,View);}
        protected override void OnMouseDown(MouseEventArgs e)
        {base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;var p=Logical(e.Location);Capture=true;View.Down(p.X,p.Y);Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);View.Up();Capture=false;Invalidate();}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture && View!=null)View.Up();}
        protected override void OnMouseMove(MouseEventArgs e)
        {base.OnMouseMove(e);var p=Logical(e.Location);View.Move(p.X,p.Y);Cursor=View.At(p.X,p.Y).HasValue?Cursors.Hand:Cursors.Default;Invalidate();}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);View.Key(e.KeyCode.ToString());Invalidate();}
        protected override void Dispose(bool disposing)
        {
            if(disposing){timer.Dispose();Canvas.Dispose();foreach(var s in sounds.Values)s.Dispose();}
            base.Dispose(disposing);
        }
    }
    static class Program
    {
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FocusOptics35");
            using(var app=new LabWindow(folder)) Application.Run(app);
        }
    }
}
