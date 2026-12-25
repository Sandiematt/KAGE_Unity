using System.Linq;
using Kage.Rules;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>His armour, hair and helmets, with nothing of the effects in the picture.</summary>
    internal sealed partial class KageGalleryPictures
    {
        /// <summary>
        /// Every armour standing, running, guarding and cutting, facing both ways: a sheet of each and one of all of them. And every hairstyle and helmet close up.
        /// </summary>
        public static void Lineup(KageGalleryOptions o, KageGalleryFiles files)
        {
            string weapon = o.weapons[0];
            using var stage = new KageGalleryStage(weapon, o.Armor, o.Hair, o.stage ?? KageGalleryStage.Home(null), null, o.backdrop) { Plain = true, Effects = false };
            if (o.armors.Length > 0) Armours(stage, o, files, weapon);
            if (o.hairs.Length > 0) Heads(stage, o, files);
        }

        static void Armours(KageGalleryStage stage, KageGalleryOptions o, KageGalleryFiles files, string weapon)
        {
            const int Large = 720, High = 540, Small = 360, Low = 270;
            var poses = new[] { "idle", "run", "block", "cut" };
            using var all = new ActTwoGallerySheet(poses.Length * 2, Small, Low, $"His armour, with {NameOf(weapon)}");
            foreach (string armor in o.armors)
            {
                string id = armor ?? "none", name = armor == null ? "No armour" : JsTables.Armor(armor)?.Name ?? armor;
                files.Try("lineup, " + id, () =>
                {
                    using var own = new ActTwoGallerySheet(poses.Length, Large, High, $"{name} ({id}), {Hairstyles.Name(o.Hair)}, with {NameOf(weapon)}");
                    stage.Wear(armor, o.Hair);
                    foreach (float face in new[] { 1f, -1f })
                        foreach (string pose in poses)
                        {
                            Pose(stage, pose, face);
                            // the scarf trails more than a metre behind him, and a blade reaches further than that ahead
                            stage.Look(new Vector2(Stands(stage) + face * (pose == "cut" ? .45f : -.1f), 1.17f), 1.3f);
                            string text = pose + (face < 0f ? ", facing left" : "");
                            own.Add(stage.Shoot(Large, High), text);
                            all.Add(stage.Shoot(Small, Low), $"{id}, {text}");
                        }
                    files.Save(own, "lineup", $"armor-{id}.png");
                });
                all.Row();
            }
            files.Save(all, "lineup", "armor.png");
        }

        static void Heads(KageGalleryStage stage, KageGalleryOptions o, KageGalleryFiles files)
        {
            const int Square = 420;
            using var heads = new ActTwoGallerySheet(8, Square, Square, "His hair and his helmets");
            foreach (string hair in o.hairs)
            {
                files.Try("lineup, " + hair, () =>
                {
                    stage.Wear(o.Armor, hair);
                    foreach (var (pose, face) in new[] { ("idle", 1f), ("idle", -1f), ("run", 1f), ("block", -1f) })
                    {
                        Pose(stage, pose, face);
                        // a crest stands high over his eyes, and hair hangs behind them
                        stage.Look(stage.Head + new Vector2(face * -.08f, .04f), .52f);
                        heads.Add(stage.Shoot(Square, Square), $"{Hairstyles.Name(hair)}, {pose}{(face < 0f ? ", facing left" : "")}");
                    }
                });
                while (heads.Count % 4 != 0) heads.Add(null, null);         // one that failed leaves its place empty
            }
            files.Save(heads, "lineup", "heads.png");
        }

        /// <summary>Kage in a pose of the lineup, held long enough for cloth and hair to hang as they do in it.</summary>
        static void Pose(KageGalleryStage stage, string pose, float face)
        {
            var kage = stage.Kage;
            stage.Place(pose == "run" ? 5.4f : 0f, face, settle: 40, holds: pose == "block" ? "G" : "");
            int steps = 0;
            if (pose == "run")
            {
                kage.input = new ScriptedInput().Add(KageGalleryStage.Forever, fwd: 1);
                steps = 44;
            }
            else if (pose == "cut")
            {
                var cut = kage.moves.Select(kage.HasBlade ? Btn.S : Btn.P, 0, 0, false, kage);
                kage.StartMove(cut);
                steps = cut.hits.Count > 0 ? cut.hits[0].from + 1 : cut.total / 3;
            }
            for (int i = 0; i < steps; i++) stage.Step();
        }

        static float Stands(KageGalleryStage stage) => stage.Kage.Sprites != null ? stage.Kage.Sprites.X : stage.Kage.Pos.x;
    }
}
