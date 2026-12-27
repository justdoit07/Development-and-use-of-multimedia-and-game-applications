using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FocusWindows;
using FocusLab;

class WindowProbe : NativeWindow
{
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int message,IntPtr w,IntPtr l);
    int paints;bool measure;
    protected override void WndProc(ref Message m)
    {if(measure && m.Msg==15)paints++;base.WndProc(ref m);}
    void Click(LabWindow w,int x,int y)
    {
        using(var surface=new Bitmap(w.ClientSize.Width,w.ClientSize.Height))w.DrawToBitmap(surface,w.ClientRectangle);
        float scale=Math.Min(w.ClientSize.Width/1280f,w.ClientSize.Height/760f);
        x=(int)Math.Round((w.ClientSize.Width-1280*scale)/2+x*scale);
        y=(int)Math.Round((w.ClientSize.Height-760*scale)/2+y*scale);
        IntPtr p=(IntPtr)((y<<16)|x);
        SendMessage(w.Handle,0x201,(IntPtr)1,p);SendMessage(w.Handle,0x202,IntPtr.Zero,p);w.Update();
    }
    [STAThread] static int Main(string[] args)
    {
        string work=args[0];Directory.CreateDirectory(work);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();var watch=new Stopwatch();
        using(var w=new LabWindow(Path.Combine(work,"window-journal")))using(var ticks=new Timer())
        {
            var probe=new WindowProbe();w.State.Audio=null;w.ShowInTaskbar=false;
            w.StartPosition=FormStartPosition.Manual;w.Location=new Point(-1600,0);w.ClientSize=new Size(1280,760);
            int step=0;string answer="";bool ok=false;
            ticks.Interval=250;
            ticks.Tick+=delegate { try {
                if(step==0){w.Refresh();using(var surface=new Bitmap(w.ClientSize.Width,w.ClientSize.Height))w.DrawToBitmap(surface,w.ClientRectangle);probe.Click(w,170,543);if(w.State.Page!=Page.Lab)throw new Exception("Cannot enter lab");}
                if(step==1){probe.Click(w,1100,723);if(!w.State.Error)throw new Exception("Validation feedback missing");}
                if(step==2){probe.Click(w,932+(int)Math.Round(24.0/45*211),402);if(w.State.B.ObjectX!=24)throw new Exception("Slider failed");}
                if(step==3){probe.measure=true;watch.Start();}
                if(step>=3 && watch.Elapsed.TotalSeconds>=8)
                {
                    probe.measure=false;watch.Stop();probe.Click(w,1100,723);
                    if(w.State.Page!=Page.Result)throw new Exception("Expected result");
                    probe.Click(w,370,683);if(w.State.B.Distance!=36)throw new Exception("Replay failed");
                    answer=string.Format(CultureInfo.InvariantCulture,"{0}\n{1:F3}\n{2:F2}",probe.paints,watch.Elapsed.TotalSeconds,probe.paints/watch.Elapsed.TotalSeconds);
                    File.WriteAllText(Path.Combine(work,"window.txt"),answer);ok=true;ticks.Stop();w.Close();
                }
                step++;
                } catch(Exception ex) {File.WriteAllText(Path.Combine(work,"window-error.txt"),ex.ToString());ticks.Stop();w.Close();}
            };
            w.HandleCreated+=delegate{probe.AssignHandle(w.Handle);};ticks.Start();Application.Run(w);
            Console.WriteLine(answer);return ok?0:1;
        }
    }
}
