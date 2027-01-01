using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>What a picture shows: both fighters near by, Kage alone, Kage close, or what the campaign's camera shows of the two.</summary>
    internal enum KageView { Both, Kage, Close, Game }

    /// <summary>A light blow of the foe's that meets Kage from <see cref="apart"/> metres on the step <see cref="lands"/> after it begins, counted from 0.</summary>
    internal sealed class FoeBlow
    {
        public MoveDef move;
        public float apart;
        public int lands;
    }

    /// <summary>
    /// Kage on a stage of the campaign in the gear a picture asks for, for <see cref="KageGallery"/>. The fight, its effects and its camera are
    /// <see cref="ActTwoGalleryStage"/>'s, stepped by hand; here he is the one the pictures are about, his gear can change where he stands, the camera can
    /// follow as in play, and the HUD can lie over the picture.
    /// </summary>
    internal sealed class KageGalleryStage : IDisposable
    {
        public const float Dt = ActTwoGalleryStage.Dt;
        /// <summary>Longer than any picture: an input that is held.</summary>
        public const int Forever = 1000000;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        readonly ActTwoGalleryStage _stage;
        KageGalleryHud _hud;
        FoeBlow _blow;
        bool _follow, _plain;

        public Fighter Kage => _stage.Hero;
        public Fighter Foe => _stage.Foe;
        public FightContext Fight => _stage.Fight;
        CameraRig Rig => _stage.Rig;
        public (int effects, int particles) Alive => _stage.Alive;

        public event Action<string, Fighter> Cue { add => _stage.Cue += value; remove => _stage.Cue -= value; }
        public event Action<Fighter, Fighter, HitResult> Met { add => _stage.Met += value; remove => _stage.Met -= value; }

        /// <summary>Off: the fight goes on with nothing of its effects made, which finds out when things happen. The HUD is out of it then, too.</summary>
        public bool Effects
        {
            get => _stage.Effects;
            set { _stage.Effects = value; Fight.Hud = value ? _hud?.Hud : null; }
        }

        /// <summary>For pictures of his gear: with the effects off, his cloth and hair move all the same, and what shines on his armour is there.</summary>
        public bool Plain { set => _stage.Plain = _plain = value; }

        /// <summary>Both are healed after every frame.</summary>
        public bool Heal { set => _stage.Heal = value; }

        /// <param name="where">A stage of the campaign: act1.stretch4, act1.sub2.</param>
        /// <param name="foe">Null: he is alone.</param>
        public KageGalleryStage(string weapon, string armor, string hair, string where, string foe, string backdrop)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            (def.weaponId, def.weaponLevel, def.armor, def.hairstyle) = (weapon, 1, armor, hair);
            def.family = WeaponFamilies.FamilyIdOf(weapon) ?? throw new ArgumentException($"no weapon {weapon}");
            // The stage spawns the catalog's Kage, so for that moment the catalog has him in this gear.
            var was = InCatalog(def);
            try { _stage = new ActTwoGalleryStage(where, backdrop); }
            finally { InCatalog(was); }
            Rig.cam.aspect = 16f / 9f;
            if (foe != null)
            {
                _stage.Enter(foe);
                // Beaten long enough without an answer he makes room, and shows it first (AIInputSource.GetsOut). Here his answer is dropped, so he
                // showed it again on every frame: a white star of a dozen glints on top of each other, over the weapon that was to be seen.
                _stage.Mind(_stage.Foe).passive = true;
            }
            if (Kage.Sprites == null) ActTwoGalleryStage.Notes.Add($"no sprite set draws Kage with {weapon}, so its pictures show his old part set");
        }

        static CharacterDef InCatalog(CharacterDef def)
        {
            var all = (Dictionary<string, CharacterDef>)typeof(CharacterCatalog).GetField("_defs", Any).GetValue(null);
            var was = all[KageCharacter.Id];
            all[KageCharacter.Id] = def;
            return was;
        }

        /// <summary>The stage a foe is photographed on when none is asked for: his own arena, else the road of the military archive.</summary>
        public static string Home(string foe) => BossArena.StageFor(foe) ?? "act1.stretch4";

        /// <summary>Changes his armour and his hair or helmet where he stands: his drawing reads both each time it is drawn (SpriteBridge). Null is no armour.</summary>
        public void Wear(string armor, string hair)
        {
            (Kage.Character.armor, Kage.Character.hairstyle) = (armor, hair);
            ArmorAura.AttachIfLegendary(Kage, armor);
            _hud?.Hud.RefreshPortraits();
        }

        // ------------------------------------------------------------------------------------------------ who stands where

        static ScriptedInput Holding(string buttons, int fwd = 0) => new ScriptedInput().Add(Forever, fwd: fwd, buttons: buttons);

        /// <summary>
        /// Kage faces <paramref name="face"/> (1 right) and the foe faces him, <paramref name="apart"/> metres between them, both round the middle of the floor. Without a foe he
        /// stands half as far to one side of it. Whoever holds something (G is the guard) holds it from here on.
        /// </summary>
        public void Place(float apart, float face = 1f, int settle = 14, string holds = "", string foeHolds = "")
        {
            bool shown = Effects;
            _stage.Clear();
            Effects = false;
            if (shown) Fight.SimulateVisuals = true;
            _stage.Stand(Kage, _stage.X - face * apart / 2f, face, Holding(holds));
            if (Foe != null) _stage.Stand(Foe, _stage.X + face * apart / 2f, -face, _stage.Still(Foe, foeHolds));
            for (int i = 0; i < settle; i++) Step();
            Effects = shown;
            _stage.Clear();
            Rig.targets.Clear();
            Rig.targets.Add(Kage.rig.Bone(B.Hips));
            if (Foe != null) Rig.targets.Add(Foe.rig.Bone(B.Hips));
            Look(KageView.Game);
            Rig.Snap();
        }

        /// <summary>Puts one of them somewhere else in the middle of things: the foe back in reach for the next blow, Kage off the ground for one from the air.</summary>
        public static void Put(Fighter f, float x, float y = .02f) => f.rb.position = f.transform.position = new Vector2(x, y);

        /// <summary>The foe on its feet again, <paramref name="apart"/> metres ahead of Kage where he stands now.</summary>
        public void FoeAgain(float apart) => _stage.Stand(Foe, Kage.Pos.x + Kage.facing * apart, -Kage.facing, _stage.Still(Foe));

        // ------------------------------------------------------------------------------------------------ time

        /// <summary>The camera eases after the fight as in play, a flight, a rage art's own framing and all. Off: it is where <see cref="Look"/> puts it.</summary>
        public bool Follow { set => _follow = value; }

        public void Step()
        {
            float dt = _stage.Step() ? Dt : 0f;
            if (_plain && !Effects && Kage.TryGetComponent<ArmorAura>(out var aura) && aura.enabled) Shine("his armour's light", () => aura.Tick(dt));
            if (_plain || Effects) Burn(Kage, dt);
            if (_follow)
            {
                Rig.Follow(Dt);
                // A rage art's scene hangs on the camera. The stage has moved it already, by where the camera was, so it is laid out again in no time.
                foreach (var scene in ArtScenes())
                    foreach (var part in scene.GetComponents<MonoBehaviour>())
                        if (part.GetType().GetMethod("Tick", Any, null, new[] { typeof(float) }, null) is { } lay) Shine("the rage art's scene", () => lay.Invoke(part, new object[] { 0f }));
            }
            if (_hud != null && Effects) _hud.Tick();
        }

        static readonly MethodInfo Fire = typeof(LegendaryHelmetFire).GetMethod("Tick", Any, null, new[] { typeof(Fighter), typeof(float) }, null);

        /// <summary>The fire of the two Legendary helmets follows his drawn head after every drawing of his. It does nothing for any other.</summary>
        public static void Burn(Fighter f, float dt) => Shine("his helmet's fire", () => Fire?.Invoke(null, new object[] { f, dt }));

        // A picture without one of its lights is better than no picture. What went wrong is in the report, once.
        static void Shine(string what, Action act)
        {
            try { act(); }
            catch (Exception e)
            {
                e = e.InnerException ?? e;
                if (ActTwoGalleryStage.Notes.Add($"{what} broke: {e.GetType().Name}: {e.Message}")) Debug.LogWarning($"{KageGallery.Tag}{what} broke: {e}");
            }
        }

        // ------------------------------------------------------------------------------------------------ pictures

        static float Seen(Fighter f) => f.Sprites != null ? f.Sprites.X : f.Pos.x;

        public void Look(KageView view)
        {
            if (view == KageView.Game) { _stage.Game(); return; }
            float x = Seen(Kage), y = Kage.Pos.y;
            if (view == KageView.Both && Foe != null)
            {
                float left = Mathf.Min(x, Seen(Foe)) - 1.2f, right = Mathf.Max(x, Seen(Foe)) + 1.2f;
                float size = Mathf.Clamp((right - left) * 9f / 32f, 1.7f, 2.7f);
                _stage.Look(new Vector2(Rig.ClampX((left + right) / 2f, size * 16f / 9f), Mathf.Max(size * .66f, y + .9f)), size);
            }
            else if (view == KageView.Close) _stage.Look(new Vector2(x + Kage.facing * .2f, y + 1.08f), 1.25f);
            else _stage.Look(new Vector2(x + Kage.facing * .2f, Mathf.Max(1.15f, y + 1f)), 1.75f);
        }

        /// <summary>The camera on a place: its centre and half its height, metres.</summary>
        public void Look(Vector2 centre, float size) => _stage.Look(centre, size);

        /// <summary>The middle of his head as it is drawn, or where a standing Kage has it when his set does not say.</summary>
        public Vector2 Head => Kage.Sprites != null && Kage.Sprites.Point(CombatLab.SpritePoint.Eyes, out var at, out _) ? at : new Vector2(Seen(Kage), Kage.Pos.y + 1.66f);

        /// <summary>A picture of this moment, with the HUD over it when it is on. The caller destroys it.</summary>
        public Texture2D Shoot(int width, int height)
        {
            var shot = Bare(width, height);
            return _hud != null ? _hud.Over(shot) : shot;
        }

        /// <summary>The same without the HUD.</summary>
        public Texture2D Bare(int width, int height)
        {
            if (!_follow) return _stage.Shoot(width, height);
            // the picture snaps the camera to where it should be, and here it is still on its way
            var (own, centre, size) = (Rig.useOverride, Rig.overrideCenter, Rig.overrideSize);
            try
            {
                _stage.Look((Vector2)typeof(CameraRig).GetField("_pos", Any).GetValue(Rig), (float)typeof(CameraRig).GetField("_size", Any).GetValue(Rig));
                return _stage.Shoot(width, height);
            }
            finally { (Rig.useOverride, Rig.overrideCenter, Rig.overrideSize) = (own, centre, size); }
        }

        /// <summary>Lays the fight's HUD over the pictures from here on, which are all of this size then.</summary>
        public KageGalleryHud Hud(int width, int height)
        {
            if (_hud != null) return _hud;
            UnityEngine.Object.DestroyImmediate(Bare(width, height));       // what the HUD hangs on the fight goes by the size of the camera's last picture
            _hud = new KageGalleryHud(this, Rig.cam, width, height);
            Fight.Hud = _hud.Hud;
            return _hud;
        }

        /// <summary>
        /// Ends a rage art that is still going, and takes its HUD and its scene away with it: they would fade in a time that nobody gives them.
        /// </summary>
        public void EndArt()
        {
            if (Kage.Art != null) _stage.Stand(Kage, Kage.Pos.x, Kage.facing, Holding(""));
            HudOff();
            foreach (var scene in ArtScenes()) UnityEngine.Object.DestroyImmediate(scene.gameObject);
            _follow = false;
        }

        // Beside the fighters, open or not (ArtScene.Prepare).
        List<Transform> ArtScenes() => Kage.transform.parent.Cast<Transform>().Where(t => t.name.StartsWith("Art scene", StringComparison.Ordinal)).ToList();

        public void HudOff()
        {
            _hud?.Dispose();
            _hud = null;
            Fight.Hud = null;
        }

        // ------------------------------------------------------------------------------------------------ the foe's blow

        /// <summary>
        /// A light blow of the foe's for Kage to guard, parry or catch: one that any guard stops, the blade's before a limb's, single ones before strings. It is timed on a Kage who
        /// only stands there. Null when none of them reaches him.
        /// </summary>
        public FoeBlow FoesBlow()
        {
            if (_blow != null || Foe == null) return _blow;
            bool shown = Effects, met = false;
            Action<Fighter, Fighter, HitResult> hit = (by, _, _) => met |= by == Foe;
            var blows = Foe.moves.All.Concat(Foe.AbilityIds.Select(Foe.AbilityMove)).Where(m => m != null && m.hits.Count > 0 && !m.isThrow && !m.airborne && m.counterFrom < 0 &&
                m.hits.All(h => !h.unguardable && !h.breaksWeapon && h.level is HitLevel.High or HitLevel.Mid)).Distinct()
                .OrderBy(m => m.hits.Any(h => h.heavy || h.launch || h.knockdown)).ThenBy(m => !m.hits[0].sword).ThenBy(m => m.hits.Count).ThenBy(m => m.hits[0].from).Take(6).ToList();
            Effects = false;
            _stage.Met += hit;
            try
            {
                foreach (var blow in blows)
                    foreach (float apart in new[] { 1.4f, 1.2f, 1.7f, 1f, 2.1f })
                    {
                        Place(apart);
                        met = false;
                        Foe.StartMove(blow);
                        for (int i = 0; i < blow.total * 2 && Foe.IsAttacking; i++)
                        {
                            _stage.Step();
                            if (met) return _blow = new FoeBlow { move = blow, apart = apart, lands = i };
                        }
                    }
            }
            finally { _stage.Met -= hit; Effects = shown; }
            return null;
        }

        public void Dispose()
        {
            HudOff();
            var set = Kage != null && Kage.Sprites != null ? Kage.Sprites.Set.Whole : null;
            _stage.Dispose();
            if (set != null) set.Forget();
        }
    }
}
