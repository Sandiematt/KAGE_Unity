using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kagetsu and Shizuka in Kage's hand and at his hip (characters/kage_blades_parts.py): each has sheets of its own with its own colours on them, times
    /// every move as his plain katana does, and is drawn from its grip to its point where the manifest says it is, which is what his strokes of
    /// ink, a parry and a clash go by.
    /// </summary>
    public class KageKatanaDesignTests
    {
        const string Kagetsu = "kagetsu", Shizuka = "shizuka";

        /// <summary>
        /// Paints of the drawings that his plain katana has none or next to none of: Kagetsu's dark back and Shizuka's pale needle in his hand,
        /// the bone-white and the plum grip at his hip.
        /// </summary>
        static readonly Color32 DarkBack = new(43, 45, 51, 255), Bone = new(217, 207, 184, 255), Needle = new(228, 230, 236, 255), Plum = new(47, 39, 56, 255);

        /// <summary>
        /// Pixels of those paints that tell a blade in his hand, and a grip at his hip, on the sheets of half the size (docs/sprite-footprint.md). The plain katana's pictures have up to 31 of the first
        /// and none of the second.
        /// </summary>
        const int Tells = 35, AtHisHip = 20;

        GameObject _root;
        SimulationMode2D _mode;
        readonly Dictionary<string, Texture2D> _sheets = new();

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            foreach (var sheet in _sheets.Values) Object.DestroyImmediate(sheet);
            _sheets.Clear();
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        static SpriteFighterSet Set(string weapon) => SpriteRoster.Get(SpriteRoster.KageKatanas[weapon]);

        /// <summary>A clip's sheet as it is on the disk, its pixels readable.</summary>
        Texture2D Sheet(SpriteClip clip)
        {
            string path = AssetDatabase.GetAssetPath(clip.sprites[0].texture);
            if (_sheets.TryGetValue(path, out var sheet)) return sheet;
            sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            sheet.LoadImage(File.ReadAllBytes(path));
            return _sheets[path] = sheet;
        }

        /// <summary>Pixels of a drawing within a few shades of a paint.</summary>
        int Painted(SpriteClip clip, int image, Color32 paint)
        {
            var r = clip.images[image].rect;
            return Sheet(clip).GetPixels(r[0], r[1], r[2], r[3]).Count(p => p.a > .9f && Mathf.Abs(p.r * 255 - paint.r) < 3.5f && Mathf.Abs(p.g * 255 - paint.g) < 3.5f && Mathf.Abs(p.b * 255 - paint.b) < 3.5f);
        }

        [Test]
        public void EachBlade_IsSeenInHisHand_AndInItsScabbard()
        {
            foreach (var (weapon, back, grip) in new[] { (Kagetsu, DarkBack, Bone), (Shizuka, Needle, Plum) })
            {
                var set = Set(weapon);
                Assert.IsNotNull(set, weapon + " has a set of its own");
                foreach (string id in new[] { SpriteClips.Idle, SpriteClips.Block, "LightCut1", "Thrust", "SpinSlashHigh" })
                {
                    // Shizuka's needle is too thin to be told in the middle of a cut, seen near its edge with the grip behind his hands: there it is before the cut and after it
                    var told = Enumerable.Range(0, set.Clips[id].images.Length).Where(i => i % 5 == 0).Select(i => Painted(set.Clips[id], i, back) + Painted(set.Clips[id], i, grip)).ToList();
                    string seen = $"{weapon}, {id}: this blade in his hand, on every fifth drawing: {string.Join(", ", told)}";
                    Assert.Greater(told[0], Tells, seen);
                    Assert.GreaterOrEqual(told.Count(t => t > Tells), weapon == Shizuka ? (told.Count + 1) / 2 : told.Count, seen);
                }
                foreach (string id in new[] { "HighKick", "PalmStrike1", "Throw" })
                    for (int i = 0; i < set.Clips[id].images.Length; i += 6)
                        Assert.Greater(Painted(set.Clips[id], i, grip), AtHisHip, $"{weapon}, {id} drawing {i}: its grip at his hip");
                var plain = Set("mumei").Clips;
                Assert.Less(Painted(plain[SpriteClips.Idle], 0, back) + Painted(plain[SpriteClips.Idle], 0, grip), Tells, weapon + ": his plain katana is another");
                Assert.Less(Painted(plain["HighKick"], 0, grip), 15, weapon + ": in its scabbard too");
            }
        }

        /// <summary>The same clips at the same exposures, strikes and cancels: the sword he holds changes the picture and nothing of the fight.</summary>
        [TestCase(Kagetsu)]
        [TestCase(Shizuka)]
        public void ItsClips_KeepThePlainKatanasTiming_OnSheetsOfTheirOwn(string weapon)
        {
            var (set, plain) = (Set(weapon), Set("mumei"));
            string folder = "/Kage" + char.ToUpperInvariant(weapon[0]) + weapon[1..] + "/";
            foreach (var clip in set.Clips.Values)
            {
                StringAssert.Contains(folder, AssetDatabase.GetAssetPath(clip.sprites[0].texture), clip.id + " shows this sword, at his hip too");
                var his = plain.Clips[clip.id];
                Assert.AreEqual(his.frameCount, clip.frameCount, clip.id);
                Assert.AreEqual(his.fps, clip.fps, clip.id);
                Assert.AreEqual(his.cancelFrame, clip.cancelFrame, clip.id);
                CollectionAssert.AreEqual(his.strikes, clip.strikes, clip.id);
            }
            float sheets = set.Clips.Values.Select(c => c.sprites[0].texture).Distinct().Sum(t => (float)t.width * t.height / (1 << 20));
            Debug.Log($"[Weapon memory] {weapon}: {sheets:F1} MB of its own as BC7");
        }

        /// <summary>From the guard to the point the picture is opaque, and just past the point it is not: the anchor is the visible point.</summary>
        [TestCase("mumei")]
        [TestCase(Kagetsu)]
        [TestCase(Shizuka)]
        public void ThePoint_IsWhereTheManifestSaysItIs(string weapon)
        {
            var set = Set(weapon);
            int past = 0, looked = 0;
            foreach (string id in new[] { SpriteClips.Idle, SpriteClips.Block, "Parry", "LightCut1", "LightCut2", "Thrust", "HeavyOverhead" })
            {
                var clip = set.Clips[id];
                for (int i = 0; i < clip.images.Length; i++)
                {
                    // Parry crosses sheets. The rectangle belongs to the source of this particular drawing.
                    var sheet = Sheet(clip.sources == null ? clip : clip.sources[i].clip);
                    var image = clip.images[i];
                    var r = image.rect;
                    Vector2 At(float[] uv) => new(r[0] + image.anchor[0] * r[2] + (uv[0] - clip.pivotNormalized[0]) * clip.cellWidth,
                                                  r[1] + image.anchor[1] * r[3] + (uv[1] - clip.pivotNormalized[1]) * clip.cellHeight);
                    Vector2 hilt = At(image.Blade_Hilt), tip = At(image.Blade_Tip), along = (tip - hilt).normalized;
                    bool Inside(Vector2 p) => p.x >= r[0] && p.y >= r[1] && p.x < r[0] + r[2] && p.y < r[1] + r[3];
                    // the blade curves a little off the straight line to its point, so any pixel within 5 of the line counts
                    bool Seen(Vector2 p)
                    {
                        var across = new Vector2(-along.y, along.x);
                        for (int s = -5; s <= 5; s++)
                            if (Inside(p + across * s) && sheet.GetPixel((int)(p + across * s).x, (int)(p + across * s).y).a > .5f) return true;
                        return false;
                    }
                    for (float t = .5f; t < .98f; t += .08f) Assert.IsTrue(Seen(Vector2.Lerp(hilt, tip, t)), $"{weapon}, {id} drawing {i}: no blade {t:0%} of the way to its point");
                    looked++;
                    if (Seen(tip + along * 9f)) past++;       // his scarf or a leg may lie behind it
                }
            }
            Assert.Less(past / (float)looked, .35f, "the blade does not go on past its point");
        }

        /// <summary>A blow he parries meets the drawn blade: the clash is as close to it as with his plain katana, a hand's breadth or two.</summary>
        [TestCase("mumei")]
        [TestCase(Kagetsu)]
        [TestCase(Shizuka)]
        public void AParry_MeetsTheDrawnBlade(string weapon)
        {
            _root = new GameObject("Kage's katanas");
            var b = new FightBuilder(_root.transform, 174, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.Katana;
            var kage = b.Spawn(def, 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
            b.Build().Begin();
            var blow = SpriteFighterTests.MovesOf(foe).First(m => m.hits.Count > 0 && !m.airborne && !m.isThrow && m.hits[0].level is HitLevel.Mid or HitLevel.High);
            kage.ResetForRound(-.7f, 1f);
            foe.ResetForRound(.7f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            foe.StartMove(blow);
            for (int i = 0; i < blow.hits[0].from - 2; i++) b.Loop.StepHeadless();
            kage.input = new ScriptedInput().Add(30, buttons: "G");
            float nearest = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                b.Loop.StepHeadless();
                if (!kage.HasParryContact) continue;
                Vector2 p = kage.LastParryContact, a = kage.Sprites.Weapon(0f), z = kage.Sprites.Weapon(1f);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, z - a) / (z - a).sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector2.Distance(p, a + (z - a) * t));
            }
            Assert.IsTrue(kage.HasParryContact, "he parried it");
            Debug.Log($"[Parry] {weapon}: the clash {100 * nearest:0} cm from the drawn blade");
            Assert.Less(nearest, .3f, weapon);
        }
    }
}
