using UnityEngine;
using FocusLab;

namespace FocusUnity
{
    public sealed class RayChannel : MonoBehaviour, IBeam
    {
        public int Channel { get; set; }
        public BeamPath Trace(Bench bench) { return new BeamPath(bench, Channel); }
    }
}
