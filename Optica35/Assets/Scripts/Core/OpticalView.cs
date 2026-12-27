using System;

namespace FocusLab
{
    public partial class Interface
    {
        const float X0=129, Scale=6.15f, Axis=332, Left=52, Right=852, Top=195, Bottom=475;
        static float X(double v) { return X0+(float)v*Scale; }
        static float Y(double v) { return Axis-(float)v*Scale; }
        static bool Clip(double p,double q,ref double low,ref double high)
        {
            if(p==0) return q>=0;
            double t=q/p;
            if(p<0) low=Math.Max(low,t); else high=Math.Min(high,t);
            return low<=high;
        }
        void Ray(float x,float y,float u,float v,int color,bool dash,bool pulse,int index)
        {
            double dx=u-x,dy=v-y,a=0,b=1;
            if(!Clip(-dx,x-Left,ref a,ref b)||!Clip(dx,Right-x,ref a,ref b)||
                !Clip(-dy,y-Top,ref a,ref b)||!Clip(dy,Bottom-y,ref a,ref b))return;
            float ax=x+(float)(a*dx),ay=y+(float)(a*dy);
            float bx=x+(float)(b*dx),by=y+(float)(b*dy);
            double len=Math.Sqrt((bx-ax)*(bx-ax)+(by-ay)*(by-ay));
            if(len<.1) return;
            if(dash)
            {
                for(double i=0;i<len;i+=10)
                {
                    float t=(float)(i/len),v2=(float)Math.Min(1,(i+5)/len);
                    L(ax+(bx-ax)*t,ay+(by-ay)*t,ax+(bx-ax)*v2,ay+(by-ay)*v2,color,1.3f);
                }
            }
            else
            {
                L(ax,ay,bx,by,color,1.65f);
                if(pulse)
                {
                    float t=(float)((clock*.28+index*.24)%1);
                    g.Dot(ax+(bx-ax)*t,ay+(by-ay)*t,2.7f,color);
                }
            }
        }
        void Arrow(float x,float end,int color,bool broken)
        {
            Ray(x,Axis,x,end,color,broken,false,0);
            if(end<Top+4||end>Bottom-4)return;
            float d=end<Axis?1:-1;
            L(x,end,x-4,end+d*7,color,2);L(x,end,x+4,end+d*7,color,2);
            if(!broken) L(x-4,Axis,x+4,Axis,color,2);
        }
        void Instrument(float x)
        {
            bool mirror=S.B.Mirror; int c=0x94DCCF;float lastA=0,lastB=0,lastY=0;
            for(int i=0;i<=36;i++)
            {
                float t=(i-18)/18f, py=Axis+t*78;
                float curve=1-t*t;
                float width=S.B.Kind==Element.Converging ? 1+11*curve : 3+8*t*t;
                float off=S.B.Kind==Element.Concave ? -12*t*t : S.B.Kind==Element.Convex ? 12*t*t : 0;
                float a=mirror?x+off:x-width,b=mirror?a+4:x+width;
                if(i>0){L(lastA,lastY,a,py,c,2);L(lastB,lastY,b,py,0x538D8D,1.3f);}
                if(i%4==0 && mirror)L(b,py,b+6,py-5,0x86A4A7,1);
                lastA=a;lastB=b;lastY=py;
            }
        }
        void Plot()
        {
            Bench q=S.B; ImageResult im=q.Solve();
            Box(36,152,832,362,0x10282F);
            T("ХОД ЛУЧЕЙ",56,164,260,25,14,Mint,true);
            T("A   предмет       A′   изображение       F   фокус",455,164,395,26,15,0xBCD0CF);
            for(int i=-10;i<=115;i+=5)
            {
                float px=X(i);L(px,Top,px,Bottom,0x1B373C);
                if(i%10==0){L(px,Bottom,px,Bottom+5,0x91ABAD);T(i.ToString(),px-12,Bottom+8,43,23,12,0xA6BEBD);}
            }
            for(int i=-20;i<=20;i+=5)L(Left,Y(i),Right,Y(i),0x1B373C);
            L(Left,Axis,Right,Axis,0x6E9695);
            T("x, см",819,482,45,20,12,Mint,true);
            int[] colors={Brass,0x75CEC3,0xC4A5E6};
            for(int i=0;i<beams.Length;i++)
            {
                BeamPath beam=beams[i].Trace(q);float hit=Y(beam.HitHeight);
                Ray(X(q.ObjectX),Y(Bench.Height),X(q.ElementX),hit,colors[i],false,true,i);
                Ray(X(q.ElementX),hit,X(q.ElementX+q.Direction*200),Y(beam.At(200)),colors[i],false,true,i);
                if(!im.Infinity && im.B<0 && S.Extensions)
                    Ray(X(q.ElementX),hit,X(im.X),Y(im.Y),colors[i],true,false,i);
            }
            if(q.Kind!=Element.Plane)
            {
                int sign=q.Power>0?1:-1;
                FocusMark(q.ElementX+q.Direction*sign*q.Focal,"F");
                if(!q.Mirror)FocusMark(q.ElementX-q.Direction*sign*q.Focal,"F");
            }
            Instrument(X(q.ElementX));
            Arrow(X(q.ObjectX),Y(Bench.Height),0xFDF0C6,false);
            T("A",X(q.ObjectX)-13,Y(Bench.Height)-26,28,24,16,0xFDF0C6,true);
            if(!im.Infinity && X(im.X)>Left+6 && X(im.X)<Right-7)
            {
                Arrow(X(im.X),Y(im.Y),Rose,im.B<0);
                if(Y(im.Y)>Top+20 && Y(im.Y)<Bottom-22)
                    T("A′",X(im.X)+5,Y(im.Y)+(im.Y>=0?-23:1),32,24,16,Rose,true);
            }
            string edge=im.Infinity?"Параллельные лучи":X(im.X)<Left||X(im.X)>Right||Y(im.Y)<Top||Y(im.Y)>Bottom?"Изображение за пределами поля":"";
            if(edge!=""){Box(53,201,294,26,0x10282F);T(edge,58,202,290,25,15,Brass,true);}
            Target("plot1",X(q.ElementX)-12,Axis-79,24,158);
            Target("plot0",X(q.ObjectX)-10,Y(Bench.Height)-10,20,52);
        }
        void FocusMark(int coord,string label)
        {
            float px=X(coord);if(px<Left+5||px>Right-12)return;
            g.Dot(px,Axis,3,Brass);T(label,px-4,Axis+7,24,23,13,Brass,true);
        }
        void Slider(int i,string title,int y)
        {
            bool locked=i==2 && S.B.Kind==Element.Plane;
            T(title,916,y,233,25,16,Ink,true);
            T(locked?"∞":(i==2 && S.B.Power<0?"−":"")+Value(i)+" см",1150,y,85,26,16,Teal,true);
            if(locked){T("У плоского зеркала оптическая сила равна нулю.",916,y+28,319,41,14,Muted);return;}
            int trackY=y+45;
            L(932,trackY,1143,trackY,Rule,4);
            int range=Max(i)-Min(i);
            float t=range==0?0:(float)(Value(i)-Min(i))/range;float px=932+211*t;
            L(932,trackY,px,trackY,Teal,4);g.Dot(px,trackY,7,Teal);
            Target("slide"+i,923,trackY-13,229,27);
            Button("step"+i+"-","−",1158,trackY-14,32,30);
            Button("step"+i+"+","+",1196,trackY-14,32,30);
        }
        void Laboratory()
        {
            Bench q=S.B;ImageResult r=q.Solve();
            T(S.Mission<0?"СВОБОДНЫЙ ОПЫТ":"УЧЕБНЫЙ ОПЫТ  0"+(S.Mission+1),36,74,750,23,13,Teal,true);
            T(S.Mission<0?"Оптическая скамья":Session.Titles[S.Mission],35,94,880,56,35,Ink,false,true);
            Button("home","В меню",1132,84,112,42);
            Plot();
            Box(36,514,832,68,White);
            Metric(52,"До предмета  a",q.Distance+" см");
            Metric(266,"До изображения  b",r.Infinity?"∞":Bench.Number(r.B)+" см");
            Metric(491,"Масштаб  M",r.Infinity?"—":Bench.Number(r.M));
            Metric(654,"Изображение",r.Nature);
            Box(891,152,353,430,White);
            T("Оборудование",914,167,313,39,26,Ink,false,true);
            string[] labels={"Линза +","Линза −","Вогнутое","Выпуклое","Плоское"};
            for(int i=0;i<5;i++)
            {
                int x=915+(i<2?i*154:(i-2)*103),y=i<2?221:263,w=i<2?148:97;
                Button("kind"+i,labels[i],x,y,w,35,(int)q.Kind==i);
            }
            T(Bench.Names[(int)q.Kind],916,310,315,26,16,Teal,true);
            L(915,344,1222,344,Rule);
            Slider(0,"Положение предмета",357);
            Slider(1,"Положение прибора",429);
            Slider(2,"Фокусное расстояние",501);
            T(S.Mission<0?"Наблюдение": "Задание",36,599,180,28,17,Teal,true);
            string status=S.Mission<0?"Двигайте предмет и прибор. Сравните продолжения лучей с положением A′.":Session.Goals[S.Mission];
            T(status,36,627,1190,29,19,Ink);
            if(S.Notice!="")T(S.Notice,36,657,1200,28,16,S.Error?0x9E3D30:Teal,true);
            Button("pause",S.Frozen?"Пустить точки":"Пауза точек",36,702,151,38);
            Button("ext",S.Extensions?"Пунктир вкл.":"Пунктир выкл.",197,702,164,38);
            Button("save","Записать",S.Mission<0?1087:879,696,157,49,S.Mission<0);
            if(S.Mission>=0)Button("check","Проверить   →",1046,696,198,49,true);
        }
        void Metric(int x,string head,string val)
        { T(head,x,520,211,23,14,Muted);T(val,x,543,220,35,head=="Изображение"?19:22,Ink,true); }
    }
}
