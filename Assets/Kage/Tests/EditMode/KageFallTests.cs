using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Kage's falls as they are drawn, frame by frame, by every way he can be knocked down and with every set of his (KageFall.cs, moves_body.py). They
    /// used to pitch him forwards while his body was thrown back onto its back, drop his hips by up to .44 m between two frames, hold one
    /// picture for as long as he was in the air, and stand him upright again on every blow of a juggle.
    /// </summary>
    public class KageFallTests
    {
        public enum Route { Knockdown, Launch, HighLaunch, Juggle, AirHit, FromBehind, Thrown, Wall, KnockOut, KnockOutInTheAir, KnockOutInAJuggle }

        /// <summary>One frame of a fall as it is drawn. Metres in the world.</summary>
        struct Shot
        {
            public FState state;
            public string clip;
            public float exposure, x, y, hips, low, tumble, lean, faces, right, left;      // right and left: his heels
            public int drawing;
            public bool held;           // by hit-stop: nothing of the fight moved
            public bool Falling => state is FState.Launched or FState.Down or FState.KO || (state == FState.Thrown && clip != SpriteClips.HitRecoil);
        }

        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        public static IEnumerable<string> Weapons() =>
            new[] { "mumei", "kagetsu", "shizuka", "fists" }.Concat(SpriteRoster.KageWeapons.Keys);

        (FightLoop loop, Fighter kage, Fighter foe) Fight(string weapon, float distance)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Kage falls");
            var b = new FightBuilder(_root.transform, 174, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            var kage = b.Spawn(def, 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
            b.Build().Begin();
            kage.ResetForRound(-distance / 2, 1f);
            foe.ResetForRound(distance / 2, -1f);
            kage.BeginFight();
            foe.BeginFight();
            for (int i = 0; i < 20; i++) b.Loop.StepHeadless();
            return (b.Loop, kage, foe);
        }

        static void Hit(Fighter kage, Fighter foe, float x, float y, float dmg = 1f, bool launch = true)
        {
            var w = new HitWindow { dmg = (int)dmg, level = HitLevel.Mid, stun = 20, kb = new Vector2(Mathf.Abs(x), y), launch = launch, knockdown = !launch, heavy = true };
            kage.ReceiveHit(new HitInfo { attacker = foe, w = w, dmg = (int)dmg, kb = new Vector2(x, y), contact = kage.Pos + Vector2.up, moveId = "test", window = -1 });
        }

        static Shot Now(Fighter kage)
        {
            var view = kage.Sprites;
            var clip = view.Clip;
            int at = clip.At(view.Exposure);
            var image = clip.images[at];
            float unit = view.Scale / clip.sprites[0].pixelsPerUnit;
            Vector2 stands = view.Body.transform.parent.position;
            float faces = view.Body.transform.lossyScale.x < 0f ? -1f : 1f;
            // from the hips to the neck, degrees over backwards from upright
            float lean = image.neck is { Length: 2 } n ? Mathf.Atan2(image.pivot[0] - n[0], n[1] - image.pivot[1]) * Mathf.Rad2Deg : 0f;
            return new Shot
            {
                state = kage.state, clip = clip.id, exposure = view.Exposure, drawing = at, x = stands.x, y = stands.y, tumble = kage.TumbleAngle, lean = lean, faces = faces,
                hips = SpriteFighterView.Anchor(clip, image.pivot, stands, faces, view.Scale).y,
                right = Heel(0), left = Heel(1),
                // two transparent pixels round the drawing (pack.py)
                low = stands.y + (2 - image.anchor[1] * image.rect[3]) * unit,
            };
            float Heel(int k) => image.heels is { Length: 4 } h ? SpriteFighterView.Anchor(clip, new[] { h[2 * k], h[2 * k + 1] }, stands, faces, view.Scale).y : float.NaN;
        }

        /// <summary>Plays a route from the blow to the end of the get-up, or to a second after a knock-out has come to rest.</summary>
        List<Shot> Play(string weapon, Route route)
        {
            var (loop, kage, foe) = Fight(weapon, route == Route.Thrown ? .8f : 3f);
            var shots = new List<Shot> { Now(kage) };
            void Step(int n = 1) { for (int i = 0; i < n; i++) { bool ran = loop.StepHeadless(); var shot = Now(kage); shot.held = !ran; shots.Add(shot); } }
            switch (route)
            {
                case Route.Knockdown: Hit(kage, foe, -2f, -1f, launch: false); break;
                case Route.Launch: Hit(kage, foe, -2f, 5.5f); break;
                case Route.HighLaunch: Hit(kage, foe, -3f, 8f); break;
                case Route.Juggle: Hit(kage, foe, -2f, 5.5f); Step(22); Hit(kage, foe, -1.5f, 4f); Step(16); Hit(kage, foe, -1.5f, 3f); break;
                case Route.AirHit:
                    kage.input = new ScriptedInput().Add(20, buttons: "W");
                    kage.rb.linearVelocity = new Vector2(0f, 6f);
                    Step(14); Hit(kage, foe, -2f, 1f, launch: false); break;
                case Route.FromBehind: Hit(kage, foe, 2f, 4f); break;
                case Route.Thrown:
                    foe.StartMove(foe.moves.throwGrab);
                    for (int i = 0; i < 30 && kage.state != FState.Thrown; i++) Step();
                    break;
                case Route.Wall:
                    kage.ResetForRound(kage.ctx.Bounds.Left + .6f, 1f); foe.ResetForRound(kage.ctx.Bounds.Left + 2.2f, -1f);
                    kage.BeginFight(); foe.BeginFight(); Step(10); shots.RemoveRange(0, 10); Hit(kage, foe, -5f, 4f); break;
                case Route.KnockOut: kage.health = 1f; Hit(kage, foe, -2f, 1f, 50f, false); break;
                case Route.KnockOutInTheAir: Hit(kage, foe, -2f, 6f); Step(18); kage.health = 1f; Hit(kage, foe, -2f, 1f, 50f); break;
                case Route.KnockOutInAJuggle: Hit(kage, foe, -2f, 5.5f); Step(20); Hit(kage, foe, -2f, 5.5f); Step(14); kage.health = 1f; Hit(kage, foe, -2f, 5.5f, 50f); break;
            }
            bool rose = false;
            for (int i = 0; i < 420; i++)
            {
                Step();
                // the knock-out's slow motion holds most of the first frames
                if (kage.state == FState.KO && i > 300) break;
                if (kage.move != null && (kage.move == kage.moves.getUp || kage.move == kage.moves.getUpFront)) rose = true;
                else if (rose) { Step(6); break; }
            }
            return shots;
        }

        [Test, Explicit("Writes Logs/falls-<weapon>.csv: every frame of each of Kage's falls as it is drawn.")]
        public void Trace([ValueSource(nameof(Weapons))] string weapon)
        {
            var lines = new List<string> { "route,frame,state,clip,exposure,drawing,x,feet,hips,low,tumble,lean,faces" };
            foreach (Route route in System.Enum.GetValues(typeof(Route)))
            {
                var shots = Play(weapon, route);
                for (int i = 0; i < shots.Count; i++)
                {
                    var s = shots[i];
                    lines.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:0.00},{5},{6:0.000},{7:0.000},{8:0.000},{9:0.000},{10:0},{11:0},{12:0}",
                        route, i, s.state, s.clip, s.exposure, s.drawing, s.x, s.y, s.hips, s.low, s.tumble, s.lean, s.faces));
                }
            }
            string dir = Path.Combine(Application.dataPath, "..", "Logs");
            File.WriteAllLines(Path.Combine(dir, $"falls-{weapon}.csv"), lines);
        }

        /// <summary>Degrees his lean may swing back in one fall: the curl of his trunk as his back lands, and as he folds round the next blow of a juggle.</summary>
        const float Curl = 14f, Refold = 50f;

        /// <summary>
        /// By every route: his hips go with the body, never by a jump; he only ever goes further over, to level on his back; nothing of him sinks
        /// through the deck, and lying he is on it; and no picture stands still while he is in the air.
        /// </summary>
        [Test]
        public void HeGoesOverBackwards_WithHisHipsOnTheirArc_AndLandsOnTheDeck([ValueSource(nameof(Weapons))] string weapon)
        {
            var wrong = new List<string>();
            foreach (Route route in System.Enum.GetValues(typeof(Route)))
            {
                var shots = Play(weapon, route);
                int still = 0, blows = 0;
                float furthest = 0f;
                for (int i = 1; i < shots.Count; i++)
                {
                    var (a, b) = (shots[i - 1], shots[i]);
                    if (!b.Falling) { if (i > 3 && a.Falling && a.state != FState.Down) furthest = 0f; continue; }
                    string at = $"{route} frame {i} ({b.state} {b.clip} {b.exposure:0.0}): ";
                    float hips = Mathf.Abs(b.hips - a.hips), along = Mathf.Abs(b.x - a.x);
                    // a thrower swings him up and down faster than he would fly, and the last blow throws the loose body up at 10 m/s
                    if (hips > (b.state == FState.Thrown ? .22f : b.state == FState.KO ? .19f : .17f)) wrong.Add(at + $"his hips jump {b.hips - a.hips:0.00} m");
                    if (along > .3f) wrong.Add(at + $"he jumps {b.x - a.x:0.00} m along the deck");
                    if (b.low < -.04f) wrong.Add(at + $"he is {-b.low:0.00} m through the deck");
                    if (b.state == FState.Down && b.low > .06f) wrong.Add(at + $"he lies {b.low:0.00} m above the deck");
                    if (route != Route.FromBehind && b.faces != a.faces) wrong.Add(at + "he turns round");
                    // a blow in the air folds him up again, no further
                    if (b.lean < furthest - Curl)
                    {
                        bool struckAgain = route is Route.Juggle or Route.KnockOutInAJuggle && b.lean > furthest - Refold && ++blows <= 2;
                        if (!struckAgain) wrong.Add(at + $"he comes back up from {furthest:0} to {b.lean:0} degrees");
                        furthest = b.lean;
                    }
                    furthest = Mathf.Max(furthest, Mathf.Min(90f, b.lean));     // his shoulders go a little lower than his hips as he lands
                    bool moved = Mathf.Abs(b.y - a.y) > .004f || along > .004f;
                    still = b.drawing == a.drawing && b.clip == a.clip && moved && b.state == FState.Launched ? still + 1 : 0;
                    // at 30 drawings a second (docs/sprite-footprint.md) one is on show for two frames of the fight, and in a slow fall for five at the most
                    if (still > 4) wrong.Add(at + $"one picture for {still + 1} frames in the air");
                }
                var lying = shots.Where(x => x.state is FState.Down or FState.KO).ToList();
                Assert.IsNotEmpty(lying, route + ": he comes down");
                var end = lying[^1];
                if (end.lean < 75f) wrong.Add($"{route}: he ends leaning {end.lean:0} degrees, not on his back");
                if (end.hips > .3f) wrong.Add($"{route}: his hips lie {end.hips:0.00} m up");
            }
            CollectionAssert.IsEmpty(wrong, weapon);
        }

        /// <summary>The launch ends on the very pose the landing goes on from, and he gets up from the one he lies in: no pop between two clips.</summary>
        [Test]
        public void TheClipsOfAFall_MeetOnTheSamePoses([ValueSource(nameof(Weapons))] string weapon)
        {
            var (_, kage, _) = Fight(weapon, 3f);
            var set = kage.Sprites.Set;
            var (launched, death, rise) = (set.Clips[SpriteClips.Launched], set.Clips[SpriteClips.Death], set.Clips[SpriteClips.GetUp]);
            var lands = death.images[death.At(.648f * (death.frameCount - .01f))];      // KageFall.Lands
            Same(launched.images[launched.drawings[^1]], lands, "the launch and the landing");
            Same(death.images[death.drawings[^1]], rise.images[rise.drawings[0]], "lying and getting up");

            void Same(SpriteDrawing a, SpriteDrawing b, string what)
            {
                foreach (var (name, p, q, most) in new[] { ("hips", a.pivot, b.pivot, .02f), ("neck", a.neck, b.neck, .03f), ("the weapon's point", a.Blade_Tip, b.Blade_Tip, .1f) })
                    Assert.Less(Vector2.Distance(new Vector2(p[0], p[1]), new Vector2(q[0], q[1])), most, $"{weapon}, {what}: {name}");
                for (int k = 0; k < 4; k++) Assert.AreEqual(a.heels[k], b.heels[k], .02f, $"{weapon}, {what}: his {(k < 2 ? "right" : "left")} heel");
            }
        }

        const float OnTheDeck = .04f, Hollow = .06f;            // metres: his ink is .015 of it; and what there may be under a thigh beside his sash

        /// <summary>
        /// By every route his legs come down after his back and stay down: they never stop in the air on the way, both heels have struck within
        /// 11 frames of the first touch, and from the end of the landing until he gets up his hips and both heels lie on the deck.
        /// </summary>
        [Test]
        public void HisLegsFallAfterHisBack_AndLieOnTheDeck([ValueSource(nameof(Weapons))] string weapon)
        {
            var wrong = new List<string>();
            foreach (Route route in System.Enum.GetValues(typeof(Route)))
            {
                var shots = Play(weapon, route).Where(s => !s.held).ToList();
                // the last time he comes down: in a juggle he is struck off the deck again
                int touch = Enumerable.Range(1, shots.Count - 1).Last(i => shots[i].clip == SpriteClips.Death && shots[i - 1].clip != SpriteClips.Death), end = shots.FindIndex(touch, s => s.clip != SpriteClips.Death);
                Assert.Greater(touch, 0, route + ": he lands");
                if (end < 0) end = shots.Count;
                float last = Has(shots[touch]).frameCount - 1f;
                bool slow = shots[touch].state == FState.KO;            // its slow motion draws a frame of the fight more than once
                // the whole body may spring off the deck once more, so his legs are measured from under his back
                int right = shots.FindIndex(touch, s => s.right - s.y < OnTheDeck), left = shots.FindIndex(touch, s => s.left - s.y < OnTheDeck);
                int lies = shots.FindIndex(touch, s => s.exposure >= last);
                if (right < 0 || left < 0 || lies < 0 || right >= end || left >= end || lies >= end) { wrong.Add($"{route}: a leg never comes down"); continue; }
                Debug.Log($"[Landing] {weapon} {route}: right heel {right - touch}, left heel {left - touch}, still {lies - touch}, up again {end - touch} frames after the touch");
                if (!slow && Mathf.Max(right, left) - touch > 11) wrong.Add($"{route}: his heels strike after {right - touch} and {left - touch} frames");
                if (!slow && lies - touch > 16) wrong.Add($"{route}: he lies still only after {lies - touch} frames");
                for (int i = touch + 1; i < end; i++)
                {
                    var (a, b) = (shots[i - 1], shots[i]);
                    string at = $"{route} frame {i - touch} of the landing ({b.exposure:0.0}): ";
                    // the next drawing has to take his legs further. The same one again says nothing: at 30 a second it is on show for two frames
                    bool next = b.drawing != a.drawing;
                    if (!slow && next && i < right && b.right - b.y > a.right - a.y - .005f) wrong.Add(at + $"his right leg stops in the air, {b.right:0.00} m up");
                    if (!slow && next && i < left && b.left - b.y > a.left - a.y - .005f) wrong.Add(at + $"his left leg stops in the air, {b.left:0.00} m up");
                    if (i < lies) continue;
                    foreach (var (what, up) in new[] { ("right heel", b.right), ("left heel", b.left) })
                        if (up is > OnTheDeck or < -.02f) wrong.Add(at + $"his {what} lies at {up:0.00} m");
                    if (b.hips is > .145f or < .1f) wrong.Add(at + $"his hips lie at {b.hips:0.00} m");
                }
            }
            CollectionAssert.IsEmpty(wrong, weapon);

            SpriteClip Has(Shot s) => SpriteRoster.Get(SetOf(weapon)).Clips[s.clip];
        }

        /// <summary>
        /// The pictures themselves: from his hips to the hem there is no air under his trousers as he lies, and as he starts to get up. Looks at the
        /// paint of the trousers, so that neither his scarf nor a weapon on the deck passes for his legs.
        /// </summary>
        [Test]
        public void AsHeLies_ThereIsNoAirUnderHisLegs([ValueSource(nameof(Weapons))] string weapon)
        {
            var clips = SpriteRoster.Get(SetOf(weapon)).Clips;
            var wrong = new List<string>();
            foreach (var (clip, slot) in new[] { (clips[SpriteClips.Death], clips[SpriteClips.Death].drawings.Length - 1), (clips[SpriteClips.GetUp], 0) })
            {
                var (share, most) = Air(clip, clip.images[clip.drawings[slot]]);
                if (share > .05f) wrong.Add($"{clip.id} drawing {slot}: air under {share:0%} of his legs, up to {most:0.00} m");
            }
            CollectionAssert.IsEmpty(wrong, weapon);
        }

        static string SetOf(string weapon) => weapon == "fists" ? "kage_bare" : SpriteRoster.KageKatanas.TryGetValue(weapon, out string id) ? id : SpriteRoster.KageWeapons[weapon];

        /// <summary>The share of the trousers' length with more than a hollow of air between them and the deck, and the most of it anywhere, metres.</summary>
        static (float share, float most) Air(SpriteClip clip, SpriteDrawing image)
        {
            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                sheet.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(clip.sprites[0].texture)));
                var r = image.rect;
                var pixels = sheet.GetPixels32();
                Color32 At(int x, int y) => pixels[y * sheet.width + x];
                // the hakama and its shaded folds (PAINT in dynamics.py)
                static bool Trousers(Color32 p) => p.a > 229 && (Near(p, 45, 39, 40) || Near(p, 32, 27, 28));
                static bool Near(Color32 p, int red, int green, int blue) => Mathf.Abs(p.r - red) < 4 && Mathf.Abs(p.g - green) < 4 && Mathf.Abs(p.b - blue) < 4;
                int deck = Mathf.RoundToInt(r[1] + image.anchor[1] * r[3]);
                int hips = Mathf.RoundToInt(r[0] + image.anchor[0] * r[2] + (image.pivot[0] - clip.pivotNormalized[0]) * clip.cellWidth);
                float metres = 1.9f / 2.98f * 5.12f / clip.cellWidth;
                int columns = 0, hanging = 0, most = 0;
                for (int x = hips; x < r[0] + r[2]; x++)
                {
                    int low = deck;
                    while (low < r[1] + r[3] && !Trousers(At(x, low))) low++;
                    if (low == r[1] + r[3]) continue;
                    int air = 0;
                    for (int y = deck; y < low; y++) if (At(x, y).a < 25) air++;
                    columns++;
                    if (air * metres > Hollow) hanging++;
                    most = Mathf.Max(most, air);
                }
                Assert.Greater(columns, 100, clip.id + ": his trousers");
                return ((float)hanging / columns, most * metres);
            }
            finally { Object.DestroyImmediate(sheet); }
        }

        /// <summary>Struck from behind he is thrown the way he faces. The drawing whips round to the blow, so he still goes over backwards, and he gets up so.</summary>
        [Test]
        public void FromBehind_HeWhipsRoundToTheBlow_Once()
        {
            var shots = Play("mumei", Route.FromBehind);
            int turns = 0;
            for (int i = 1; i < shots.Count; i++) if (shots[i].faces != shots[i - 1].faces) turns++;
            Assert.AreEqual(-1f, shots.First(s => s.state == FState.Launched).faces, "turned to the blow");
            Assert.LessOrEqual(turns, 2, "round to the blow, and back to his foe when he is up");
        }
    }
}
