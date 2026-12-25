using System;
using System.Collections.Generic;
using System.Linq;
using Kage.CombatLab;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>The character sheets: what he does besides striking, on his stage, and every clip of his sprite set as the game has it.</summary>
    internal sealed partial class ActTwoGalleryPictures
    {
        /// <summary>His states beside Kage, and his clips when he has a set.</summary>
        public void Sheets()
        {
            Each(new (string name, Action take)[] { ("his states", States), ("his clips", Clips) }, x => x.name, x => x.take());
        }

        void States()
        {
            using var sheet = new ActTwoGallerySheet(4, Wide, High, $"{Foe.Character.displayName}: his states");
            var hero = _stage.Hero;
            void Keep(string text)
            {
                _stage.Game();
                string clip = Foe.Sprites != null ? $"  {Foe.Sprites.Clip.id} {Foe.Sprites.Exposure:F1}" : "";
                sheet.Add(_stage.Shoot(Wide, High), $"{text}  ({Foe.state.ToString().ToLowerInvariant()}){clip}");
            }
            void Steps(int n) { for (int i = 0; i < n; i++) _stage.Step(); }
            void Until(Func<bool> done, int most = 240) { for (int i = 0; i < most && !done(); i++) _stage.Step(); }
            void Holding(string buttons, int fwd, float apart, int phase, float face)
            {
                _stage.Place(apart, face, phase);
                Foe.input = _stage.Still(Foe, buttons, fwd);
            }
            _stage.Effects = false;
            _stage.Plain = true;
            try
            {
                for (int phase = 0; phase < Phases; phase++)
                {
                    string stance = phase == 0 ? "" : $", phase {phase + 1}";
                    _stage.Place(2.2f, -1f, phase, settle: 26); Keep("stands" + stance);
                    Holding("", 1, 3.4f, phase, -1f); Steps(24); Keep("walks" + stance);
                    Holding("G", 0, 2.2f, phase, -1f); Steps(40); Keep("guards" + stance);
                    _stage.Place(2.2f, 1f, phase, settle: 26); Keep("stands facing right" + stance);
                }
                _stage.Place(2f); Blow(hero, Foe, new Vector2(1.5f, 0f), false); Steps(6); Keep("struck");
                _stage.Place(2f); Blow(hero, Foe, new Vector2(2f, 5.5f), true); Steps(4); Keep("launched");
                Until(() => Foe.rb.linearVelocity.y <= 0f); Keep("at the top of it");
                Until(() => Foe.state == FState.Down); Steps(25); Keep("lies");
                Until(() => Foe.move != null && (Foe.move == Foe.moves.getUp || Foe.move == Foe.moves.getUpFront)); Steps(Foe.moves.getUp != null ? Foe.moves.getUp.total / 2 : 12); Keep("gets up");
                _stage.Heal = false;
                _stage.Place(2f);
                Foe.health = 1f;
                Blow(hero, Foe, new Vector2(2f, 2f), false, 9);
                Steps(24); Keep("knocked out");
                Steps(170); Keep("knocked out, at rest");
                if (Foe.Phases != null) { Foe.StoryKneel(hero, true); Steps(60); Keep("kneels, beaten"); }
            }
            finally
            {
                _stage.Heal = true;
                _stage.Plain = false;
                _stage.Effects = true;
            }
            Written.AddRange(sheet.Save(In($"{_name}-states.png")));
        }

        static void Blow(Fighter by, Fighter to, Vector2 kb, bool launch, int dmg = 1) => to.ReceiveHit(new HitInfo
        {
            attacker = by, w = new HitWindow { dmg = dmg, level = HitLevel.Mid, stun = 24, kb = kb, launch = launch, heavy = true, points = new[] { HitPoint.Fist } },
            dmg = dmg, kb = new Vector2(kb.x * by.facing, kb.y), contact = to.Pos + Vector2.up, moveId = "gallery", window = -1,
        });

        /// <summary>
        /// Every clip of the set, as the game has it: a drawing for each exposure, at one scale, his feet on one line. The clips named with -clips are shown whole,
        /// every drawing of them.
        /// </summary>
        void Clips()
        {
            var set = Foe.Sprites?.Set.Whole;
            if (set == null) { Debug.Log($"[Act2 gallery] {_id} has no sprite set yet, so there is no sheet of his clips"); return; }
            const int W = 256, H = 224;
            const float Deck = -200f, Size = 1.42f;
            var clips = set.Library.clips.Where(c => _o.clips.Length == 0 || _o.clips.Contains(c.id)).ToList();
            using var sheet = new ActTwoGallerySheet(10, W, H, $"{Foe.Character.displayName}: {clips.Count} clips, {clips.Sum(c => c.images.Length)} drawings, {(_o.clips.Length == 0 ? "one shown for each exposure" : "all shown")}");
            var root = new GameObject("Clip", typeof(SpriteFighterView));
            var picture = new GameObject("Body", typeof(SpriteRenderer));
            picture.transform.SetParent(root.transform, false);
            var view = root.GetComponent<SpriteFighterView>();
            view.set = set;
            view.body = picture.GetComponent<SpriteRenderer>();
            view.body.sharedMaterial = MeshKit.Alpha;
            // SpriteBridge's size of him
            picture.transform.localScale = Vector3.one * (1.9f / 2.98f * (Foe.Character?.bodyScale ?? 1f) * SpriteClips.KageSize / set.Size);
            view.body.sortingOrder = 10;
            // over the stage's sky, which follows the camera down here
            var paper = MeshKit.MakeRenderer("Paper", root.transform, MeshKit.Quad(12f, 8f, new Color(.43f, .42f, .47f)), MeshKit.Alpha, 1);
            var deck = MeshKit.MakeRenderer("Deck", root.transform, MeshKit.Quad(12f, .02f, new Color(.25f, .24f, .28f)), MeshKit.Alpha, 2);
            paper.transform.localPosition = new Vector3(0f, 1f, 0f);
            deck.transform.localPosition = new Vector3(0f, -.01f, 0f);
            _stage.Grade(false);
            try
            {
                foreach (var clip in clips)
                {
                    sheet.Row();
                    var times = new List<(float exposure, string text)>();
                    if (_o.clips.Length == 0) for (int e = 0; e < clip.frameCount; e++) times.Add((e, $"{e}{(clip.strikes.Contains(e) ? " strikes" : "")}"));
                    else
                    {
                        // finer than the drawings lie, and each only once
                        int last = -1;
                        for (float e = 0f; e < clip.frameCount; e += .05f)
                            if (clip.At(e) != last) { last = clip.At(e); times.Add((e, $"{e:F1}")); }
                    }
                    for (int i = 0; i < times.Count; i++)
                    {
                        view.Show(clip, times[i].exposure, new Vector2(0f, Deck), 1f);
                        _stage.Look(new Vector2(.12f, Deck + 1.1f), Size);
                        sheet.Add(_stage.Shoot(W, H), i == 0 ? $"{clip.id}, {clip.images.Length} drawn" : times[i].text);
                    }
                }
            }
            finally { Object.DestroyImmediate(root); _stage.Grade(true); }
            Written.AddRange(sheet.Save(In($"{_name}-clips{(_o.clips.Length == 0 ? "" : "-" + Safe(string.Join("-", _o.clips)))}.png")));
        }
    }
}
