using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Yari's halo: the wheel once it has closed. Its rim is the braided golden silk of YariThread.fbx, bent into a circle by YariSilk.shader, six lengths
    /// of it whose joins lie behind spokes. It turns, and is then flared off spoke by spoke, the rim burning away behind them.
    /// </summary>
    public partial class Vfx
    {
        const int HaloParts = 6;

        static Mesh _nichirinBraid;
        static Material _nichirinSilk, _nichirinHull;
        static readonly int HaloRing = Shader.PropertyToID("_Ring"), HaloSeg = Shader.PropertyToID("_Seg"), HaloBurn = Shader.PropertyToID("_Burn");
        readonly Stack<NichirinHalo> _nichirinHalos = new();

        /// <summary>The rim of one closed wheel. What draws its spokes shows it each time (<see cref="Show"/>); left alone for a frame it is out of sight.</summary>
        sealed class NichirinHalo : Fx
        {
            public Vfx owner;
            public MeshRenderer[] rims;
            public MaterialPropertyBlock block;
            bool _shown;

            /// <param name="turn">Degrees the wheel has turned; the spoke at the top is where it burns from, clockwise as the pen has it.</param>
            /// <param name="from">Degrees of the rim that are gone, and <paramref name="to"/> how far it goes; 361 for all of it.</param>
            public void Show(Vector2 hub, float radius, float thick, float turn, float from, float to, float heat, float face)
            {
                if (go == null) return;
                bool on = from < Mathf.Min(to, 360f);
                _shown = on;
                for (int i = 0; i < rims.Length; i++)
                {
                    var r = rims[i];
                    r.enabled = on;
                    if (!on) continue;
                    block.SetVector(HaloRing, new Vector4(face < 0f ? -hub.x : hub.x, hub.y, radius, thick));
                    block.SetVector(HaloSeg, new Vector4(i % HaloParts * (360f / HaloParts), 360f / HaloParts, turn, face < 0f ? -1f : 1f));
                    block.SetVector(HaloBurn, new Vector4(from, to, heat * NichirinLight, 1f));
                    r.SetPropertyBlock(block);
                    // the shader bends the braid far outside its own bounds
                    r.localBounds = new Bounds(new Vector3(face < 0f ? -hub.x : hub.x, hub.y, 1f), Vector3.one * (2f * radius + 1f));
                }
            }

            public override void Tick(float u)
            {
                if (_shown) { _shown = false; return; }
                foreach (var r in rims) if (r != null) r.enabled = false;
            }

            public override void Kill()
            {
                if (owner == null || owner._destroying || go == null) { base.Kill(); return; }
                foreach (var r in rims) r.enabled = false;
                owner._nichirinHalos.Push(this);
            }
        }

        static bool NichirinSilk()
        {
            if (_nichirinBraid == null) _nichirinBraid = Resources.Load<Mesh>("Kage/Weapons/YariThread");
            if (_nichirinSilk == null)
            {
                var shader = Resources.Load<Shader>("Kage/Weapons/YariSilk");
                if (shader == null) return false;
                _nichirinSilk = new Material(shader) { name = "Yari silk" };
                _nichirinHull = new Material(shader) { name = "Yari silk, ink" };
                _nichirinHull.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Front);
                _nichirinHull.SetFloat("_Hull", NichirinLine);
            }
            return _nichirinBraid != null;
        }

        /// <summary>Reads the braid and makes the first halo, so that the first parry does not wait for them.</summary>
        internal void NichirinReady()
        {
            if (_nichirinHalos.Count == 0 && NichirinRim(0) is { } halo) _nichirinHalos.Push(halo);
        }

        NichirinHalo NichirinRim(int order)
        {
            NichirinHalo halo = null;
            while (halo == null && _nichirinHalos.Count > 0)
            {
                halo = _nichirinHalos.Pop();
                if (halo.go == null) halo = null;
            }
            if (halo == null)
            {
                if (!NichirinSilk()) return null;
                var go = new GameObject("Nichirin halo");
                go.transform.SetParent(transform, false);
                var rims = new MeshRenderer[2 * HaloParts];
                for (int i = 0; i < rims.Length; i++)
                {
                    rims[i] = MeshKit.MakeRenderer(i < HaloParts ? "Ink" : "Silk", go.transform, _nichirinBraid, i < HaloParts ? _nichirinHull : _nichirinSilk, 0);
                    rims[i].enabled = false;
                }
                halo = new NichirinHalo { owner = this, go = go, rims = rims, block = new MaterialPropertyBlock() };
            }
            for (int i = 0; i < halo.rims.Length; i++) halo.rims[i].sortingOrder = i < HaloParts ? order : order + 1;
            return halo;
        }

        // How far each spoke has flared, 0 to 1; below 0 it still stands, from 1 on it is gone.
        static readonly float[] _nichirinFlared = new float[12];

        struct NichirinWheelLook
        {
            public float thick, stub, wide, flare, hub, needle;
        }

        /// <summary>
        /// The spokes, clasps and hub of a closed wheel, as <see cref="_nichirinFlared"/> has them. A spoke that flares leaves the hub, shoots out past the rim
        /// and thins to nothing.
        /// </summary>
        static void NichirinWheel(in NichirinPen pen, Vector2 hub, float radius, float turn, float heat, float hubSize, in NichirinWheelLook look, float deck)
        {
            float inner = look.hub * 1.3f;
            for (int k = 0; k < 12; k++)
            {
                float u = _nichirinFlared[k];
                if (u >= 1f) continue;
                Vector2 d = KMath.Dir(turn + 90f - 30f * k), rim = hub + d * radius, root = hub + d * (radius + look.thick + .01f);
                if (u < 0f)
                {
                    NichirinNeedle(pen, hub + d * inner, hub + d * (radius - look.thick), look.needle);
                    NichirinRay(pen, root, d, look.stub * (1f + .4f * heat), look.wide, heat > 0f, deck);
                    NichirinBead(pen, rim, d, look.thick * 1.42f, look.thick * .88f, NichirinPale);
                    continue;
                }
                float g = NichirinOpen(u * 1.6f);
                NichirinNeedle(pen, hub + d * Mathf.Lerp(inner, radius, .75f * g), hub + d * (radius - look.thick), look.needle * (1f - g));
                NichirinRay(pen, root + d * (look.flare * .8f * g * u), d, (look.stub + look.flare * g) * (1f - .55f * u * u), look.wide * 1.5f * (1f - u * u), u < .45f, deck);
                if (u < .3f) NichirinBead(pen, rim, d, look.thick * 1.42f * (1f - 3f * u), look.thick * .88f * (1f - 3f * u), NichirinPale);
            }
            NichirinHub(pen, hub, look.hub * hubSize, turn);
        }

        // =====================================================================================
        //  SUN WHEEL CLOSES
        // =====================================================================================
        static readonly NichirinWheelLook NichirinGreat = new() { thick = .074f, stub = .17f, wide = .05f, flare = .5f, hub = .15f, needle = .017f };

        /// <summary>
        /// The second blow of Sun Wheel lands: the rim closes at <paramref name="tip"/>, white-hot for two frames, turns once, and its twelve spokes flare off one
        /// after another. Half a second in all, on real time, behind them both.
        /// </summary>
        public void NichirinClose(Fighter f, Vector2 tip, float face)
        {
            const float Life = 32f, Flares = 6f, Beat = 1.35f, Out = 9f;
            float deck = f.rig.groundY;
            Vector2 at = NichirinPen.In(tip, face), hub = new(0f, deck + NichirinStroke.WheelHub);
            float up = Mathf.Clamp(hub.y - at.y, -.9f * NichirinStroke.WheelRim, .9f * NichirinStroke.WheelRim);
            hub.x = at.x - .97f * Mathf.Sqrt(NichirinStroke.WheelRim * NichirinStroke.WheelRim - up * up);
            WeaponAccents.Play("VFX_Kage_Nichirin_Corona", NichirinPen.In(hub, face), 1f, face, real: true);
            int order = NichirinBehind(f);
            var halo = NichirinLit(order - 2, Life);
            NichirinShot("Nichirin halo", order, false, Life, true, face, (pen, frame) =>
            {
                float left = 1f - Mathf.Min(1f, frame / 17f), turn = -360f * (1f - left * left * left), pop = 1f + .10f * Mathf.Max(0f, 1f - frame / 3f);
                float heat = Mathf.Max(0f, 1f - frame / 2.5f), burnt = Mathf.Max(0f, (frame - Flares - 1.5f) / Beat * 30f);
                for (int k = 0; k < 12; k++) _nichirinFlared[k] = frame < Flares + Beat * k ? -1f : (frame - Flares - Beat * k) / Out;
                halo?.Show(hub, NichirinStroke.WheelRim * pop, NichirinGreat.thick, turn, burnt, 361f, heat, face);
                NichirinWheel(pen, hub, NichirinStroke.WheelRim * pop, turn, heat, 1f - KMath.Smooth01((frame - Flares - 9f * Beat) / 8f), NichirinGreat, deck);
            });
        }

        // A halo that lives as long as the shot that shows it.
        NichirinHalo NichirinLit(int order, float frames)
        {
            var halo = NichirinRim(order);
            if (halo == null) return null;
            (halo.t, halo.life, halo.unscaled) = (0f, frames / 60f + .1f, true);
            _live.Add(halo);
            return halo;
        }

        // =====================================================================================
        //  THE PARRY
        // =====================================================================================
        static readonly NichirinWheelLook NichirinShield = new() { thick = .042f, stub = .13f, wide = .045f, flare = .30f, hub = .09f, needle = .013f },
            NichirinAegis = new() { thick = .052f, stub = .17f, wide = .045f, flare = .42f, hub = .09f, needle = .013f };

        /// <summary>
        /// The whole wheel stands at the clash for three frames. Then it turns, the rim that faces the attacker going up, and takes the blow with it: its spokes
        /// fly off that way one after another. A perfect one is half as large again and turns further.
        /// </summary>
        public void NichirinParry(Fighter f, Vector2 at, Vector2 toward, bool perfect)
        {
            float face = toward.x < 0f ? -1f : 1f, radius = perfect ? .88f : .60f, beat = perfect ? .75f : .62f, life = perfect ? 23f : 21f;
            Vector2 hub = NichirinPen.In(at, face), way = NichirinPen.In(toward, face);
            float along = KMath.Ang(way), deck = f.rig.groundY;
            // it burns away from the top round, so the blow meets a spoke that goes among the first
            int order = NichirinBehind(f);
            var halo = NichirinLit(order - 2, life);
            NichirinShot("Nichirin parry", order, false, life, true, face, (pen, frame) =>
            {
                float t = KMath.Smooth01((frame - 3f) / 14f), turn = (perfect ? 150f : 90f) * (1f - Mathf.Pow(1f - t, 1.5f));
                float heat = Mathf.Max(0f, 1f - frame / 3f), pop = 1f + .12f * Mathf.Max(0f, 1f - frame / 2f);
                for (int k = 0; k < 12; k++) _nichirinFlared[k] = frame < 4f + beat * k ? -1f : (frame - 4f - beat * k) / 8f;
                var look = perfect ? NichirinAegis : NichirinShield;
                halo?.Show(hub, radius * pop, look.thick, turn, Mathf.Max(0f, (frame - 5f) / beat * 30f), 361f, heat, face);
                NichirinWheel(pen, hub, radius * pop, turn, heat, 1f - KMath.Smooth01((frame - 4f) / 5f), look, deck);
            });
            float seed = Random.value * 10f;
            NichirinShot("Nichirin parry flash", NichirinFront, false, 36f, true, face, (pen, frame) =>
            {
                NichirinFlash(pen, false, hub, perfect ? .42f : .30f, 12, along, frame, 4f);
                NichirinEmbers(pen, seed, hub, along + 55f, perfect ? 16 : 9, 4.6f, frame, .5f, 50f);
            });
            NichirinShot("Nichirin parry light", NichirinGlow, true, 4f, true, face, (pen, frame) =>
                NichirinFlash(pen, true, hub, perfect ? .42f : .30f, 12, along, frame, 4f));
        }

        // =====================================================================================
        //  THE FINISHER
        // =====================================================================================
        static readonly NichirinWheelLook NichirinDial = new() { thick = .055f, stub = .15f, wide = .045f, flare = .3f, hub = .10f, needle = .013f },
            NichirinNoon = new() { thick = .085f, stub = .22f, wide = .07f, flare = .7f, hub = .19f, needle = .02f };

        /// <summary>
        /// A blow of the finisher: the wheel behind the foe counts it, spoke by spoke from the top, <paramref name="lit"/> of twelve. It snaps on like the hand of
        /// a clock and is gone in a third of a second.
        /// </summary>
        public void NichirinCount(Fighter f, Vector2 at, int lit, float face)
        {
            const float Radius = .92f, Stands = 12f, Beat = .8f;
            float life = Stands + Beat * lit + 8f, deck = f.rig.groundY;
            Vector2 hub = NichirinPen.In(at, face);
            hub.y = Mathf.Max(hub.y, deck + Radius + .075f);
            int order = NichirinBehind(f);
            var halo = NichirinLit(order - 2, life);
            NichirinShot("Nichirin count", order, false, life, true, face, (pen, frame) =>
            {
                float turn = 14f * (1f - NichirinOpen((frame + 1f) / 6f)), heat = Mathf.Max(0f, 1f - frame / 3f), pop = 1f + .08f * heat;
                for (int k = 0; k < 12; k++) _nichirinFlared[k] = k >= lit ? 1f : frame < Stands + Beat * k ? -1f : (frame - Stands - Beat * k) / 7f;
                halo?.Show(hub, Radius * pop, NichirinDial.thick, turn, Mathf.Max(0f, (frame - Stands - 1f) / Beat * 30f), lit * 30f, heat, face);
                NichirinWheel(pen, hub, Radius * pop, turn, heat, 1f - KMath.Smooth01((frame - Stands) / 6f), NichirinDial, deck);
            });
        }

        /// <summary>
        /// The last blow of the finisher: noon. The great wheel stands whole behind the foe, turns once and flares off; the deck splits both ways under it and a
        /// pillar of light stands where the glaive went in.
        /// </summary>
        public void NichirinNoonday(Fighter f, Vector2 at, float face)
        {
            const float Radius = 1.9f, Life = 42f, Flares = 11f, Beat = 1.7f;
            float deck = f.rig.groundY, x = NichirinPen.In(at, face).x;
            Vector2 hub = new(x, deck + Radius + .1f);
            WeaponAccents.Play("VFX_Kage_Nichirin_Corona", NichirinPen.In(hub, face), Radius / NichirinStroke.WheelRim, face, real: true);
            WeaponAccents.Play("VFX_Kage_Nichirin_Daybreak", new Vector2(at.x, deck), 1.2f, face, real: true);
            int order = NichirinBehind(f);
            var halo = NichirinLit(order - 2, Life);
            NichirinShot("Nichirin noon", order, false, Life, true, face, (pen, frame) =>
            {
                float left = 1f - Mathf.Min(1f, frame / 24f), turn = -360f * (1f - left * left * left), heat = Mathf.Max(0f, 1f - frame / 3f), pop = 1f + .08f * heat;
                for (int k = 0; k < 12; k++) _nichirinFlared[k] = frame < Flares + Beat * k ? -1f : (frame - Flares - Beat * k) / 10f;
                halo?.Show(hub, Radius * pop, NichirinNoon.thick, turn, Mathf.Max(0f, (frame - Flares - 1f) / Beat * 30f), 361f, heat, face);
                NichirinWheel(pen, hub, Radius * pop, turn, heat, 1f - KMath.Smooth01((frame - Flares - 9f * Beat) / 8f), NichirinNoon, deck);
                NichirinPillar(pen, NichirinStroke.Layer.Behind, x, deck, frame, 3.6f, .075f, 26f);
            });
            float seed = Random.value * 10f;
            NichirinShot("Nichirin noon crack", NichirinFront, false, 54f, true, face, (pen, frame) =>
            {
                NichirinFissure(pen, x, deck, 2.3f, 2f, frame, 20f, seed);
                NichirinPillar(pen, NichirinStroke.Layer.Front, x, deck, frame, 3.6f, .075f, 26f);
                NichirinEmbers(pen, seed, new Vector2(x, deck + .1f), 90f, 20, 6.5f, frame, .9f, 70f, .4f, .04f);
            });
            NichirinShot("Nichirin noon light", NichirinGlow, true, 34f, true, face, (pen, frame) =>
                NichirinPillar(pen, NichirinStroke.Layer.Light, x, deck, frame, 3.6f, .075f, 26f));
        }
    }
}
