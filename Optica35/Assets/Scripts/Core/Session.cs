using System;

namespace FocusLab
{
    public enum Page { Menu, Lab, Result }
    public sealed class Session
    {
        public static readonly string[] Titles = { "В натуральную величину", "Соберите лупу", "Поймайте отражение" };
        public static readonly string[] Goals = { "Получите перевёрнутое изображение масштаба 1:1.",
            "Получите прямое мнимое изображение с увеличением ×2.",
            "Получите действительное изображение в 30 см перед вогнутым зеркалом." };
        public static readonly string[] Hints = { "Поставьте предмет в двойной фокус собирающей линзы.",
            "Установите предмет на половине фокусного расстояния собирающей линзы.",
            "Выберите вогнутое зеркало. При f = 15 см попробуйте a = 30 см." };
        public readonly Journal Journal;
        public Page Page;
        public Bench B = new Bench();
        public int Mission = -1;
        public string Notice = "";
        public bool Error, Help, Frozen, Extensions = true;
        public Action<string> Audio;
        public Action Quit;
        public Session(Journal journal) { Journal = journal; Notice = journal.Warning; }
        public int Count { get { int a = Journal.Completed; return (a&1) + ((a>>1)&1) + ((a>>2)&1); } }
        public void Tone(string name) { if (Journal.Sound && Audio != null) Audio(name); }
        public void Start(int mission)
        {
            Mission = mission; B = new Bench();
            if (mission == 1) B.ObjectX = 32;
            if (mission == 2) { B.Kind = Element.Plane; B.Focal = 15; B.ObjectX = 8; }
            OpenBench();
        }
        public void Restore()
        {
            if (Journal.Saved == null) return;
            Mission = Journal.SavedMission; B = Journal.Saved.Copy(); OpenBench();
            Notice = "Установка восстановлена из журнала.";
        }
        void OpenBench() { Page = Page.Lab; Help = false; Frozen = false; Extensions = true; Notice = ""; Error = false; Tone("tap"); }
        public void Save()
        {
            Journal.Saved = B.Copy(); Journal.SavedMission = Mission;
            Error = !Journal.Write(); Notice = Error ? Journal.Warning : "Установка записана в журнал."; Tone(Error ? "miss" : "tap");
        }
        public void Set(int control, int value)
        {
            int lo = control == 1 ? Math.Max(26, B.ObjectX+3) : control == 2 ? 6 : 0;
            int hi = control == 0 ? B.ElementX-3 : control == 1 ? 76 : 24;
            int actual = Math.Max(lo, Math.Min(hi, value));
            if (control == 0) B.ObjectX = actual;
            else if (control == 1) B.ElementX = actual;
            else B.Focal = actual;
            Error = value != actual; Notice = Error ? "Достигнута граница шкалы. Между предметом и элементом нужно ≥ 3 см." : "";
        }
        public void SelectElement(int kind)
        {
            B.Kind = (Element)kind; Notice = ""; Error = false; Tone("tap");
        }
        public void Check()
        {
            if (Mission < 0) { Save(); return; }
            ImageResult r = B.Solve();
            bool ok = !r.Infinity && (Mission == 0 ? B.Kind == Element.Converging && Math.Abs(r.M+1) <= .02 :
                Mission == 1 ? B.Kind == Element.Converging && Math.Abs(r.M-2) <= .02 :
                B.Kind == Element.Concave && Math.Abs(r.B-30) <= .25);
            if (!ok) { Error = true; Notice = Hints[Mission]; Tone("miss"); return; }
            Journal.Completed |= 1 << Mission; Journal.Saved = B.Copy(); Journal.SavedMission = Mission;
            Error = !Journal.Write(); Notice = Error ? Journal.Warning : "";
            Page = Page.Result; Tone("success");
        }
        public void Home() { Page = Page.Menu; Help = false; Notice = Journal.Warning; Error = false; Tone("tap"); }
    }
}
