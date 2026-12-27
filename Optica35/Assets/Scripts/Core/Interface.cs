using System;
using System.Collections.Generic;

namespace FocusLab
{
    public interface ISurface
    {
        void Box(float x,float y,float w,float h,int color);
        void Line(float x,float y,float x2,float y2,float width,int color);
        void Dot(float x,float y,float radius,int color);
        void Text(string s,float x,float y,float w,float h,int size,int color,bool bold,bool serif);
        void Art(float x,float y,float w,float h);
    }
    public struct Hit
    {
        public string Id; public float X,Y,W,H;
        public bool Contains(float x,float y) { return x>=X && x<=X+W && y>=Y && y<=Y+H; }
    }
    public partial class Interface
    {
        public const int Paper=0xF5F2E9, White=0xFFFEF8, Ink=0x142C32, Muted=0x4F696B,
            Teal=0x127464, Mint=0x9DE5D2, Brass=0xEDB75F, Rule=0xCFD8CE, Rose=0xECA49F;
        public readonly Session S;
        readonly IBeam[] beams;
        ISurface g;
        public readonly List<Hit> Hits=new List<Hit>();
        int drag=-1; float pointerX=-1,pointerY=-1; double clock;
        public Interface(Session s,IBeam[] rays) { S=s; beams=rays; }
        void Box(float x,float y,float w,float h,int c) { g.Box(x,y,w,h,c); }
        void L(float x,float y,float u,float v,int c,float n=1) { g.Line(x,y,u,v,n,c); }
        void T(string t,float x,float y,float w,float h,int size,int c=Ink,bool bold=false,bool serif=false)
        { g.Text(t,x,y,w,h,size,c,bold,serif); }
        bool Over(float x,float y,float w,float h) { return pointerX>=x && pointerX<=x+w && pointerY>=y && pointerY<=y+h; }
        void Target(string id,float x,float y,float w,float h)
        { Hits.Add(new Hit{Id=id,X=x,Y=y,W=w,H=h}); }
        void Button(string id,string label,float x,float y,float w,float h,bool primary=false)
        {
            bool over=Over(x,y,w,h);
            Box(x,y,w,h,primary ? (over?0x20554E:Ink) : (over?0xD7E8DE:0xE4EBE2));
            T(label,x+12,y+(h-23)/2,w-18,27,16,primary?White:Ink,true);
            Target(id,x,y,w,h);
        }
        public Hit? At(float x,float y)
        { for(int i=Hits.Count-1;i>=0;i--) if(Hits[i].Contains(x,y)) return Hits[i]; return null; }
        public void Down(float x,float y)
        {
            pointerX=x;pointerY=y; Hit? hit=At(x,y); if(!hit.HasValue) return;
            string id=hit.Value.Id;
            if(id.StartsWith("slide") || id.StartsWith("plot"))
            {
                drag=id.StartsWith("plot")?3+int.Parse(id.Substring(4)):int.Parse(id.Substring(5));
                Move(x,y); return;
            }
            if(id.StartsWith("kind")) S.SelectElement(int.Parse(id.Substring(4)));
            else if(id.StartsWith("task")) S.Start(int.Parse(id.Substring(4)));
            else if(id.StartsWith("step"))
            {
                int i=id[4]-'0';int delta=id[5]=='+'?1:-1;S.Set(i,Value(i)+delta);
            }
            else switch(id)
            {
                case "free": S.Start(-1);break;
                case "restore": S.Restore();break;
                case "home": S.Home();break;
                case "save": S.Save();break;
                case "check": S.Check();break;
                case "replay": S.Start(S.Mission);break;
                case "next": if(S.Mission<2) S.Start(S.Mission+1); else S.Home();break;
                case "help": S.Help=!S.Help;break;
                case "pause": S.Frozen=!S.Frozen;break;
                case "ext": S.Extensions=!S.Extensions;break;
                case "sound": S.Journal.Sound=!S.Journal.Sound; if(!S.Journal.Write()) S.Notice=S.Journal.Warning; S.Tone("tap");break;
                case "quit": if(S.Quit!=null) S.Quit();break;
            }
        }
        public void Move(float x,float y)
        {
            pointerX=x;pointerY=y;
            if(drag<0) return;
            if(drag>=3) { S.Set(drag-3,(int)Math.Round((x-X0)/Scale));return; }
            int lo=Min(drag),hi=Max(drag);
            S.Set(drag,lo+(int)Math.Round((x-932)/211.0*(hi-lo)));
        }
        public void Up() { drag=-1; }
        int Value(int n) { return n==0?S.B.ObjectX:n==1?S.B.ElementX:S.B.Focal; }
        int Min(int n) { return n==0?0:n==1?Math.Max(26,S.B.ObjectX+3):6; }
        int Max(int n) { return n==0?S.B.ElementX-3:n==1?76:24; }
        public void Key(string key)
        {
            if(key=="Escape") { if(S.Help) S.Help=false; else if(S.Page!=Page.Menu) S.Home(); }
            if(key=="F1") S.Help=!S.Help;
            if(!S.Help && S.Page==Page.Lab && key=="Space") S.Frozen=!S.Frozen;
        }
        public void Tick(double dt) { if(!S.Frozen && !S.Help) clock+=dt; }
        public void Paint(ISurface surface)
        {
            g=surface; Hits.Clear(); Box(0,0,1280,760,Paper);
            Box(0,0,1280,58,Ink);
            for(int i=0;i<3;i++) { L(35,18+i*9,53,27, Mint,1.7f);L(53,27,69,18+i*9,Brass,1.7f); }
            T("ФОКУС",84,11,190,40,25,White,true);
            T("Лаборатория геометрической оптики",232,18,510,28,17,0xBDD7D1);
            Button("help","Справка  F1",995,11,124,36);
            Button("sound",S.Journal.Sound?"Звук вкл.":"Звук выкл.",1128,11,116,36);
            if(S.Page==Page.Menu) Menu();
            if(S.Page==Page.Lab) Laboratory();
            if(S.Page==Page.Result) Result();
            if(S.Help) Help();
        }
        void Menu()
        {
            Box(36,82,1208,294,Ink);g.Art(608,82,636,294);
            T("ПРАКТИКУМ ПО ФИЗИКЕ",64,110,510,24,14,Mint,true);
            T("Оптическая\nмастерская",60,140,535,140,55,White,false,true);
            Button("free","Открыть свободный опыт   →",65,307,275,44);
            T("Учебные опыты",36,399,600,55,36,Ink,false,true);
            T("Выполнено   "+S.Count+" / 3",1018,416,224,28,17,Teal,true);
            string[] sub={"Сравните высоту предмета и изображения.","Посмотрите, откуда расходятся лучи.","Измерьте расстояние до изображения."};
            for(int i=0;i<3;i++)
            {
                int x=36+i*407;bool over=Over(x,467,394,161);
                Box(x,467,394,161,over?0xE2EEE5:White);
                Box(x,467,394,3,i==0?Teal:i==1?0xA57238:0x546F99);
                bool done=(S.Journal.Completed&(1<<i))!=0;
                T("ОПЫТ  0"+(i+1),x+18,483,125,22,14,Muted,true);
                T(done?"Выполнен":"Открыть  →",x+253,482,131,25,15,Teal,true);
                T(Session.Titles[i],x+17,519,370,42,26,Ink,false,true);
                T(sub[i],x+18,572,365,45,16,Muted);
                Target("task"+i,x,467,394,161);
            }
            L(36,660,1244,660,Rule);
            if(S.Journal.Saved!=null) Button("restore","Открыть запись",36,679,178,42);
            else if(S.Notice=="") T("Журнал пуст. Сохраните установку во время опыта.",36,689,695,32,16,Muted);
            if(S.Notice!="") T(S.Notice,S.Journal.Saved==null?36:242,688,800,48,15,Muted);
            Button("quit","Выход",1142,679,102,42);
        }
        void Help()
        {
            Hits.Clear();Box(185,102,910,553,Ink);Box(195,112,890,533,White);
            T("Как работать со скамьёй",232,149,830,70,42,Ink,false,true);
            string[] heads={"Разместите предмет и прибор","Проследите ход света","Проверьте результат","Вернитесь к опыту"};
            string[] notes={"Перетащите стрелку A или сам прибор. Кнопки − и + меняют координату на 1 см.",
                "Сплошные линии идут по ходу света. Пунктир показывает продолжения мнимых лучей.",
                "Сравните показания с целью и нажмите «Проверить». В свободном опыте доступна запись.",
                "«Записать» сохраняет установку. Откройте её из меню даже после перезапуска."};
            for(int i=0;i<4;i++){int y=225+i*77;T(heads[i],234,y,810,29,20,Teal,true);T(notes[i],234,y+29,800,42,17,Ink);}
            Button("help","Вернуться",232,560,175,46,true);
        }
        void Result()
        {
            Box(36,85,1208,405,Ink);g.Art(682,85,562,405);
            T("ОПЫТ  0"+(S.Mission+1)+"   /   ВЫПОЛНЕН",66,119,580,26,16,Mint,true);
            T(Session.Titles[S.Mission],65,173,610,121,42,White,false,true);
            ImageResult r=S.B.Solve();
            T(r.Nature+" изображение",68,310,590,40,23,White);
            T("a = "+S.B.Distance+" см      b = "+Bench.Number(r.B)+" см      M = "+Bench.Number(r.M),
                68,364,602,46,22,Brass,true);
            T("Журнал опытов",36,522,700,54,34,Ink,false,true);
            T(S.Error?S.Notice:"Выполнено "+S.Count+" из 3. Настройки этого опыта сохранены.",38,587,1190,57,20,Muted);
            Button("next",S.Mission<2?"Следующий опыт   →":"К выбору опытов",36,662,250,52,true);
            Button("replay","Повторить опыт",302,662,205,52);
            if(S.Mission<2) Button("home","В меню",522,662,125,52);
        }
    }
}
