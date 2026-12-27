using System;
using System.Globalization;

namespace FocusLab
{
    public enum Element { Converging, Diverging, Concave, Convex, Plane }

    public sealed class Bench
    {
        public Element Kind = Element.Converging;
        public int ObjectX = 12, ElementX = 48, Focal = 12;
        public const double Height = 4;
        public int Distance { get { return ElementX - ObjectX; } }
        public bool Mirror { get { return Kind >= Element.Concave; } }
        public int Direction { get { return Mirror ? -1 : 1; } }
        public double Power
        {
            get
            {
                if (Kind == Element.Plane) return 0;
                return (Kind == Element.Diverging || Kind == Element.Convex ? -1.0 : 1.0) / Focal;
            }
        }
        public Bench Copy() { return (Bench)MemberwiseClone(); }
        public bool Valid()
        {
            return (int)Kind >= 0 && (int)Kind <= 4 && ElementX >= 26 && ElementX <= 76 &&
                   ObjectX >= 0 && Distance >= 3 && Focal >= 6 && Focal <= 24;
        }
        public static string Number(double n)
        {
            return n.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',').Replace('-', '−');
        }
        public static readonly string[] Names = { "Собирающая линза", "Рассеивающая линза",
            "Вогнутое зеркало", "Выпуклое зеркало", "Плоское зеркало" };
        public ImageResult Solve()
        {
            double inverse = Power - 1.0 / Distance;
            if (Math.Abs(inverse) < 1e-10) return new ImageResult { Infinity = true };
            double b = 1.0 / inverse;
            double m = -b / Distance;
            return new ImageResult { B = b, M = m, X = ElementX + Direction * b, Y = m * Height };
        }
    }

    public struct ImageResult
    {
        public bool Infinity;
        public double B, M, X, Y;
        public string Nature { get { return Infinity ? "На бесконечности" : B > 0 ? "Действительное" : "Мнимое"; } }
    }

    public struct BeamPath
    {
        public double HitHeight, Slope;
        public BeamPath(Bench b, int channel)
        {
            HitHeight = channel == 0 ? Bench.Height : channel == 1 ? 0 : -Bench.Height * .65;
            double incoming = (HitHeight - Bench.Height) / b.Distance;
            Slope = incoming - HitHeight * b.Power;
        }
        public double At(double outgoingDistance) { return HitHeight + Slope * outgoingDistance; }
    }

    public interface IBeam { BeamPath Trace(Bench bench); }
    public sealed class Beam : IBeam
    {
        readonly int index;
        public Beam(int index) { this.index = index; }
        public BeamPath Trace(Bench bench) { return new BeamPath(bench, index); }
    }
}
