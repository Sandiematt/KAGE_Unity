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
    /// <para><b>Signs.</b> Magenta and violet go through the ramp as they are. So a mark that means "no guard stops this" says <see cref="Danger"/>, and comes out magenta. Whether a parry does
    /// (<see cref="StopsOf"/>, <see cref="WhatStops"/>) is told by its heart: lavender-white when it does, magenta all through when nothing helps. Akari's tones are turned in <see cref="AkariRings"/>.</para>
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
        /// <summary>What is made until then says that neither guard nor parry stops the blow: for an echo all of it is magenta on black.</summary>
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

        // ---- what stops a blow
        /// <summary>What saves the one it is meant for: a guard or a parry, a parry alone, or only not being there.</summary>
        public enum Stops { Guard, Parry, Nothing }

        /// <summary><paramref name="parried"/>: something thrown is parried only when it says so (<see cref="ProjectileDef.parryable"/>); a melee blow always may be.</summary>
        internal static Stops StopsOf(HitWindow w, bool parried = true) =>
            w == null ? Stops.Guard : w.level == HitLevel.Unblockable ? Stops.Nothing : !w.unguardable ? Stops.Guard : parried ? Stops.Parry : Stops.Nothing;

        /// <summary>
        /// What stops the next blow of the move he is in, for the sign that goes before it. When a cut and something he throws come on the same beat, it is the worse of the two. His hazards are left out:
        /// they lay marks of their own.
        /// </summary>
        internal static Stops WhatStops(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null) return Stops.Guard;
            if (m.isThrow) return Stops.Nothing;
            const int Beat = 3;
            int first = int.MaxValue;
            foreach (var w in m.hits) if (w.from >= f.moveFrame) first = Mathf.Min(first, w.from);
            if (m.projectile != null && m.projectileFrame >= f.moveFrame) first = Mathf.Min(first, m.projectileFrame);
            foreach (var t in m.extraThrows) if (t.frame >= f.moveFrame) first = Mathf.Min(first, t.frame);
            if (first == int.MaxValue) return Stops.Guard;
            var worst = Stops.Guard;
            void Meet(Stops s) { if (s > worst) worst = s; }
            foreach (var w in m.hits) if (w.from >= f.moveFrame && w.from <= first + Beat) Meet(StopsOf(w));
            if (m.projectile != null && m.projectileFrame >= f.moveFrame && m.projectileFrame <= first + Beat) Meet(StopsOf(m.projectile.hit, m.projectile.parryable));
            foreach (var t in m.extraThrows) if (t.frame >= f.moveFrame && t.frame <= first + Beat) Meet(StopsOf(t.def.hit, t.def.parryable));
            return worst;
        }

        /// <summary>The colour that lies within the crimson of a warning: gold for the bosses, and for an echo the lavender-white that says a parry stops it, or magenta again when it doesn't.</summary>
        internal static Color Within(Color otherwise, Stops stops = Stops.Parry) =>
            !Hollow ? otherwise : (stops == Stops.Nothing ? EchoPalette.Unblockable : EchoPalette.Rim).WithA(otherwise.a);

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
