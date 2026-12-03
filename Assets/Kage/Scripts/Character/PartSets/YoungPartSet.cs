using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The two brothers as boys (SAN-158, the Interlude spar; JS 21-characters <c>ANIME_SKINS.youngKage</c> and <c>young_rem</c>): Kage's own
    /// body (<see cref="KageModel"/>, so the skeleton and every joint are his) in a training gi instead of his coat: an unbleached gi top with
    /// its crossed collar and full sleeves, dark hakama where the coat hung, an obi where his belt was (no buckle), no scarf, and a cloth
    /// headband knotted at the back of the head with two short tails. The build is smaller through the character's body scale.
    /// Young Kage wears a crimson band and a dark obi over his spiked hair; Young Rem a violet band and a violet sash over lower, swept hair.
    /// Drawing only: nothing here moves a joint or touches gameplay.
    /// </summary>
    public sealed class YoungPartSet : IPartSet
    {
        /// <summary>The colours one brother's gi is drawn in.</summary>
        public readonly struct Tones
        {
            public readonly Color gi, giShade, giFar, hakama, hakamaLo, obi, obiShade, band, bandShade, eye;
            /// <summary>The back-light rim and hair edges in place of Kage's crimson; null keeps his.</summary>
            public readonly Color? rim;
            public Tones(string gi, string giShade, string giFar, string hakama, string hakamaLo, string obi, string obiShade, string band, string bandShade, string eye, string rim = null)
            {
                this.gi = KMath.Hex(gi); this.giShade = KMath.Hex(giShade); this.giFar = KMath.Hex(giFar);
                this.hakama = KMath.Hex(hakama); this.hakamaLo = KMath.Hex(hakamaLo);
                this.obi = KMath.Hex(obi); this.obiShade = KMath.Hex(obiShade);
                this.band = KMath.Hex(band); this.bandShade = KMath.Hex(bandShade); this.eye = KMath.Hex(eye);
                this.rim = rim != null ? KMath.Hex(rim) : (Color?)null;
            }
        }

        /// <summary>Young Kage: an unbleached gi, slate hakama, a dark obi and a short crimson training band (JS headbandColor).</summary>
        public static readonly Tones KageTones = new("#cfc6b4", "#9a9080", "#8f8676", "#2b2c36", "#1b1b22", "#3a2b26", "#241a17", "#d5444b", "#731f23", "#f4f1ee");

        /// <summary>
        /// Young Rem: the same gi, indigo hakama, his violet sash (JS <c>sash</c> #9b5cf0) and a violet band; his eyes a pale violet (JS
        /// <c>eye</c>), and violet where Kage's rim and hair edges are crimson.
        /// </summary>
        public static readonly Tones RemTones = new("#d8d0c0", "#a39a89", "#968d7c", "#262a3c", "#171a26", "#9b5cf0", "#5e36a0", "#a970ff", "#5e36a0", "#e6dcff", "#8a5ad8");

        readonly string _id;
        readonly Tones _tones;

        public YoungPartSet(string id, Tones tones) { _id = id; _tones = tones; }

        public string Id => _id;

        public RigDef Build(CharacterDef c)
        {
            var d = KageModel.Build(KageModel.Look.Kage, c.hairstyle);
            d.name = _id.ToUpperInvariant();
            Dress(d, _tones);
            return d;
        }

        static readonly HashSet<string> GiNear = new() { "Torso", "ArmN_Upper", "ArmN_Fore" };
        static readonly HashSet<string> GiFar = new() { "ArmF_Upper", "ArmF_Fore" };
        static readonly HashSet<string> GiEdge = new() { "Lapel", "Collar", "ArmN_Cuff", "ArmN_CuffLine", "ArmN_Wrist", "ArmF_Cuff", "ArmF_Wrist" };
        static readonly HashSet<string> Hakama = new() { "Pelvis", "LegN_Thigh", "LegF_Thigh", "LegN_Shin", "LegF_Shin" };
        static readonly HashSet<string> Dropped = new()
        {
            "Buckle", "Buckle_In", "Belt_Loop",
            "LegN_KneeStrap", "LegN_KneeBuckle", "LegN_AnkleStrap", "LegF_KneeStrap", "LegF_AnkleStrap",
            "Scarf_Wrap", "Scarf_Fold", "Scarf_Knot", "Scarf_KnotShade",
        };

        /// <summary>Puts Kage's rig in the training gi of <paramref name="t"/>: the gi top, hakama, obi, no scarf, and the headband.</summary>
        public static void Dress(RigDef d, Tones t)
        {
            d.parts.RemoveAll(p => Dropped.Contains(p.name));
            d.scarf = false;
            if (t.rim.HasValue)
            {
                // his own accent where Kage's is crimson: the back-light rim, and the trim tones the hair's edges are drawn in
                KageModel.Recolour(d, d.rimColor, t.rim.Value);
                KageModel.Recolour(d, Palette.Trim, t.band);
                KageModel.Recolour(d, Palette.TrimDeep, t.bandShade);
                foreach (var p in d.parts)
                {
                    if (p.role != PartRole.Hair || p.polys == null) continue;
                    for (int i = 0; i < p.polys.Count; i++)
                    {
                        var c = p.polys[i].col;
                        // the hairstyles' crimson tips and their deep shade (#ee3545, #85202b and kin) take the band's violet
                        if (c.r > 0.35f && c.r > c.g * 1.8f && c.r > c.b * 1.6f)
                            p.polys[i] = (p.polys[i].pts, Color.Lerp(t.bandShade, t.band, Mathf.InverseLerp(0.5f, 0.93f, c.r)).WithA(c.a));
                    }
                }
            }
            foreach (var p in d.parts)
            {
                if (GiNear.Contains(p.name)) { p.color = t.gi; p.rim = true; }
                else if (GiFar.Contains(p.name)) p.color = t.giFar;
                else if (GiEdge.Contains(p.name)) p.color = t.giShade;
                else if (Hakama.Contains(p.name)) p.color = p.name.StartsWith("LegF") ? t.hakamaLo : t.hakama;
                else if (p.name == "Belt") p.color = t.obi;
                else if (p.name == "Belt_Line") p.color = t.obiShade;
                else if (p.name == "Eye") p.color = t.eye;
                else if (p.name.StartsWith("Coat") && p.polys != null)
                {
                    // the coat's panels hang where hakama do: every tone of the cloth (its trim and cloud motif too) becomes the hakama's,
                    // lighter tones to the lit side
                    for (int i = 0; i < p.polys.Count; i++)
                    {
                        float k = Mathf.Clamp01(p.polys[i].col.grayscale * 4f);
                        p.polys[i] = (p.polys[i].pts, Color.Lerp(t.hakamaLo, t.hakama, k).WithA(p.polys[i].col.a));
                    }
                }
            }
            AddHeadband(d, t);
        }

        static Vector2[] V(params float[] xy)
        {
            var r = new Vector2[xy.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = KageModel.P(xy[i * 2], xy[i * 2 + 1]);
            return r;
        }

        /// <summary>A cloth band round the brow (reference pixels, over the hair at 84, under the eye at 96), its knot and two short tails behind.</summary>
        static void AddHeadband(RigDef d, Tones t)
        {
            void Part(string name, int order, Color c, Vector2[] pts, bool rim) =>
                d.parts.Add(new PartDef { name = name, bone = B.Head, order = order, color = c, role = PartRole.Trim, pts = pts, rim = rim });
            Part("Headband_Tail2", 83, t.bandShade, V(896, 148, 934, 176, 940, 190, 928, 186, 892, 156), false);
            Part("Headband_Tail1", 83, t.band, V(898, 140, 944, 150, 962, 160, 948, 162, 896, 152), false);
            Part("Headband", 88, t.band, V(801, 150, 846, 141, 900, 133, 904, 148, 848, 156, 803, 165), true);
            Part("Headband_Shade", 89, t.bandShade, V(803, 160, 848, 152, 903, 144, 904, 148, 848, 156, 803, 165), false);
            Part("Headband_Knot", 90, t.band, V(894, 132, 910, 134, 914, 148, 904, 156, 892, 150), true);
        }
    }
}
