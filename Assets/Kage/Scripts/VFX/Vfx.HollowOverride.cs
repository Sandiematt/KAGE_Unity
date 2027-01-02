using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The effects of an echo in Hollow violet (docs/act4-design.md, "The three echoes"). No effect of Raikon, Akari or Takashi knows about it, and none of their colours is written twice.
    /// <para><b>The seam.</b> Every mesh effect asks <see cref="MeshKit"/> or <see cref="AddHDR"/> for its material as it is made. While the code of an echo runs (<see cref="As(Fighter)"/>: his tick, his cues, his
    /// shots and hazards, what hangs on him) those hand out a twin of the material that lays its light on the ramp of <see cref="EchoPalette"/> (Hollow.hlsl). An effect remembers whose it was, so what it
    /// makes later is violet too. What has no such material goes through <see cref="Violet"/>: particles, screen flashes, and shaders with colours of their own.</para>
    /// <para><b>Signs.</b> Magenta and violet go through the ramp as they are. So a mark that means "no guard stops this" says <see cref="Danger"/>, and comes out magenta; Akari's tones are turned in
    /// <see cref="AkariRings"/>.</para>
    /// </summary>
    public partial class Vfx
    {
        /// <summary>How what is made now comes out: as it is written, in violet, in violet but for ivory (the safe floor of Akari's echo), or in magenta and black. HollowFx goes by the same numbers.</summary>
        internal enum Voices { Plain = 0, Hollow = 1, HollowIvory = 2, Warning = 3 }
        static Voices _voice;

        /// <summary>What is made and drawn now belongs to an echo.</summary>
        public static bool Hollow => _voice != Voices.Plain;

        /// <summary>Until it is disposed of, what is made is <paramref name="f"/>'s: violet for an echo, as it always was for anybody else.</summary>
        public static Voice As(Fighter f) => As(f is not null && f.IsEcho);
        internal static Voice As(bool hollow) => new(hollow ? Voices.Hollow : Voices.Plain);
        internal static Voice As(Voices voice) => new(voice);
        /// <summary>As it is now.</summary>
        internal static Voice Same() => new(_voice);
        /// <summary>What is made until then says that no guard stops the blow: for an echo all of it is magenta on black.</summary>
        internal static Voice Warning() => new(Hollow ? Voices.Warning : Voices.Plain);

        public readonly struct Voice : IDisposable
        {
            readonly Voices _before;
            internal Voice(Voices voice) => (_before, _voice) = (_voice, voice);
            public void Dispose() => _voice = _before;
        }

        /// <summary>A colour of an echo's in violet, as bright as it was; what is violet or magenta stays. Anybody else's as it is.</summary>
        public static Color Violet(Color c) => _voice switch { Voices.Plain => c, Voices.Warning => EchoPalette.Warns(c), _ => EchoPalette.Keep(c) };

        /// <summary>The colour of a blow that no guard stops: an echo's is the act's magenta.</summary>
        public static Color Danger(Color otherwise) => Hollow ? EchoPalette.Unblockable.WithA(otherwise.a) : otherwise;

        // ---- materials
        internal static readonly int HollowId = Shader.PropertyToID("_Hollow");
        static readonly Dictionary<(Material, Voices), Material> Twins = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHollow()
        {
            _voice = Voices.Plain;
            Twins.Clear();
        }

        /// <summary>The material an effect gets for one that is shared: itself, or its violet twin while an echo's code runs.</summary>
        internal static Material Voiced(Material m) => Hollow ? Twin(m) : m;

        static Material Twin(Material m)
        {
            if (m == null || !m.HasProperty(HollowId) || m.GetFloat(HollowId) > 0f) return m;
            if (Twins.TryGetValue((m, _voice), out var twin) && twin != null) return twin;
            twin = new Material(m) { name = m.name + " hollow" };
            twin.SetFloat(HollowId, (float)_voice);
            return Twins[(m, _voice)] = twin;
        }

        /// <summary>A material that was just made, and is nobody else's.</summary>
        internal static Material Own(Material m)
        {
            if (Hollow && m != null && m.HasProperty(HollowId)) m.SetFloat(HollowId, (float)_voice);
            return m;
        }

        static void ForgetTwin(Material m)
        {
            for (var voice = Voices.Hollow; voice <= Voices.Warning; voice++) if (Twins.Remove((m, voice), out var twin)) MeshKit.DestroySafe(twin);
        }
    }
}
