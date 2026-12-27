using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using FocusLab;
using FocusWindows;

class CheckLab
{
    static string folder;
    static Session s;
    static Interface ui;
    static WindowsCanvas canvas;
    static Bitmap bitmap;
    static Graphics g;
    static readonly List<string> rows=new List<string>();
    static int failures;
    static void Paint(){canvas.Draw(g,bitmap.Size,ui);}
    static void Shot(string name){Paint();bitmap.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);}
    static void Click(string id)
    {
        Paint();Hit h=ui.Hits.First(x=>x.Id==id);ui.Down(h.X+h.W/2,h.Y+h.H/2);ui.Up();Paint();
    }
    static void Drag(int index,int target)
    {
        Paint();Hit h=ui.Hits.First(x=>x.Id=="plot"+index);ui.Down(h.X+h.W/2,h.Y+h.H/2);
        ui.Move(129+target*6.15f,h.Y+h.H/2);ui.Up();Paint();
    }
    static void Row(string input,string expect,string actual,bool ok)
    {rows.Add(input+"\t"+expect+"\t"+actual+"\t"+(ok?"Пройден":"Сбой"));if(!ok)failures++;}
    static string Data(){var r=s.B.Solve();return "b = "+Bench.Number(r.B)+" см, M = "+Bench.Number(r.M);}
    static void Bind(string name)
    {s=new Session(new Journal(Path.Combine(folder,name)));ui=new Interface(s,new IBeam[]{new Beam(0),new Beam(1),new Beam(2)});}
    static bool Near(double a,double b){return Math.Abs(a-b)<1e-8;}
    static void Suite()
    {
        Bind("journal");Shot("menu");Click("task0");
        Row("Открыть опыт 1 из меню","Открыта скамья, a = 36 см","a = "+s.B.Distance+" см",s.Page==Page.Lab && s.B.Distance==36);
        Click("check");Shot("hint");
        Row("Проверить исходную установку","Подсказка, опыт остаётся открыт",s.Notice,s.Page==Page.Lab&&s.Error&&s.Count==0);
        Drag(0,24);Shot("lens");Click("check");Shot("result");
        Row("Линза, f = 12, a = 24 см","b = 24 см, M = −1, опыт зачтён",Data()+", зачтено "+s.Count,s.Page==Page.Result&&s.Count==1&&Near(s.B.Solve().M,-1));
        Click("replay");
        Row("Повторить первый опыт","Старт при a = 36 см, отметка остаётся","a = "+s.B.Distance+" см, зачтено "+s.Count,s.B.Distance==36&&s.Count==1);
        Click("home");Click("task1");Drag(0,42);Shot("loupe");Click("check");
        Row("Лупа, f = 12, a = 6 см","b = −12 см, M = +2, опыт зачтён",Data()+", зачтено "+s.Count,s.Page==Page.Result&&s.Count==2&&Near(s.B.Solve().B,-12));
        Click("next");Click("kind2");Drag(0,18);Shot("mirror");Click("check");
        Row("Вогнутое зеркало, f = 15, a = 30 см","b = +30 см, x′ = 18 см, третий зачёт",Data()+", x′ = "+Bench.Number(s.B.Solve().X)+" см",s.Count==3&&s.Page==Page.Result&&Near(s.B.Solve().X,18));
        Click("next");Click("free");Drag(0,36);Shot("infinity");
        Row("Предмет в фокусе при a = f = 12 см","Параллельные лучи, b = ∞",s.B.Solve().Nature,s.B.Solve().Infinity&&Near(new BeamPath(s.B,0).Slope,new BeamPath(s.B,1).Slope));
        Drag(0,99);
        Row("Тянуть предмет через прибор","Зазор 3 см, сообщение о границе","a = "+s.B.Distance+" см",s.B.Distance==3&&s.Error);
        Drag(1,76);Drag(0,73);Click("slide1");
        Row("Предмет у правой границы, x = 73 см","Прибор сохраняет x = 76 см, шкала доступна","x прибора = "+s.B.ElementX+" см",s.B.ElementX==76&&s.B.Distance==3);
        Drag(0,24);Drag(1,48);
        Drag(0,24);Click("kind1");Shot("diverging");
        Row("Рассеивающая линза, a = 24, |f| = 12 см","b = −8 см, M = +⅓",Data(),Near(s.B.Solve().B,-8)&&Near(s.B.Solve().M,1.0/3));
        Click("kind3");Shot("convex");
        Row("Выпуклое зеркало с теми же параметрами","Мнимое изображение за зеркалом, x′ = 56 см","x′ = "+Bench.Number(s.B.Solve().X)+" см",Near(s.B.Solve().X,56)&&s.B.Solve().B<0);
        Click("kind4");
        Row("Заменить прибор плоским зеркалом","b = −24 см, M = +1",Data(),Near(s.B.Solve().B,-24)&&Near(s.B.Solve().M,1));
        Click("pause");bool paused=s.Frozen;Click("ext");bool noExt=!s.Extensions;Click("help");bool help=s.Help;ui.Key("Escape");Paint();
        Row("Пауза, пунктир, справка и Esc","Точки остановлены, пунктир скрыт, справка закрыта","Пауза "+paused+", пунктир скрыт "+noExt+", справка закрыта "+(!s.Help),paused&&noExt&&help&&!s.Help&&s.Page==Page.Lab);
        Click("sound");Click("save");Click("home");
        Row("Записать плоское зеркало и выключить звук","Файл журнала создан, запись доступна","Файл "+new FileInfo(s.Journal.FileName).Length+" байт",File.Exists(s.Journal.FileName)&&ui.Hits.Any(x=>x.Id=="restore")&&!s.Journal.Sound);
        var fault=Path.Combine(folder,"damaged");Directory.CreateDirectory(fault);
        File.WriteAllText(Path.Combine(fault,"journal-v1.txt"),"broken");var recovered=new Journal(fault);
        Row("Открыть повреждённый журнал","Пустой журнал и сообщение",recovered.Warning,recovered.Saved==null&&recovered.Warning.Length>0);
        double max=0;int n=0;
        foreach(Element e in Enum.GetValues(typeof(Element)))for(int f=6;f<=24;f+=3)for(int a=3;a<=48;a++)
        {
            var b=new Bench{Kind=e,Focal=f,ElementX=48,ObjectX=48-a};var r=b.Solve();
            for(int i=0;i<3;i++){var ray=new BeamPath(b,i);double err=r.Infinity?Math.Abs(ray.Slope-new BeamPath(b,0).Slope):Math.Abs(ray.At(r.B)-r.Y);max=Math.Max(max,err);n++;}
        }
        Row("Сверить лучи с формулой для пяти приборов","Отклонение менее 10⁻⁸ см для конечных изображений",n+" сравнений, max < 10⁻¹⁰",max<1e-10);
        Click("restore");Click("kind0");Drag(0,24);Shot("bench");
        for(int i=0;i<20;i++)Paint();
        var times=new List<double>();var total=Stopwatch.StartNew();
        for(int i=0;i<240;i++){var t=Stopwatch.StartNew();ui.Tick(.032);Paint();times.Add(t.Elapsed.TotalMilliseconds);}
        total.Stop();times.Sort();var ci=CultureInfo.InvariantCulture;
        File.WriteAllLines(Path.Combine(folder,"timing.txt"),new[]{(total.Elapsed.TotalMilliseconds/240).ToString("F2",ci),times[227].ToString("F2",ci),(240/total.Elapsed.TotalSeconds).ToString("F1",ci)});
    }
    static void Reload()
    {
        Bind("journal");Click("restore");
        Row("Запустить новый процесс и открыть запись","Плоское зеркало, a = 24 см, три зачёта, звук выключен",Bench.Names[(int)s.B.Kind]+", a = "+s.B.Distance+" см, зачтено "+s.Count+", звук "+(s.Journal.Sound?"вкл.":"выкл."),s.Page==Page.Lab&&s.B.Kind==Element.Plane&&s.B.Distance==24&&s.Count==3&&!s.Journal.Sound);
    }
    [STAThread] static int Main(string[] args)
    {
        folder=args[0];Directory.CreateDirectory(folder);
        using(canvas=new WindowsCanvas())using(bitmap=new Bitmap(1280,760))using(g=Graphics.FromImage(bitmap))
        {
            if(args.Length>1 && args[1]=="restore")Reload();else Suite();
        }
        File.AppendAllLines(Path.Combine(folder,"results.tsv"),rows,new UTF8Encoding(true));
        Console.WriteLine(rows.Count+" checks, failures = "+failures);return failures;
    }
}
