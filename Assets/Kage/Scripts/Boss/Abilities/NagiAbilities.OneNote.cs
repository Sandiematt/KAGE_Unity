using System.Collections.Generic;
using UnityEngine;
using static Kage.NagiMoves;

namespace Kage
{
    /// <summary>
    /// The One Note (<see cref="PhaseDef.lastStand"/>), once, below a quarter of Nagi's health. The iron tongue goes back into the bell and the hush over the whole arena. Three rings nobody hears, one at each height and in
    /// any order, and then the note: the first sound for seconds, too high to jump and too low to duck. Turned aside, it is the only blow of the fight Nagi hears coming, and Nagi is on the knees for it
    /// (<see cref="Silenced"/>).
    /// <para>It is five moves one after the other, each beginning and ending with the bell at the breast, so that the order can be drawn from the fight's own dice.</para>
    /// </summary>
    public static partial class NagiAbilities
    {
        public const float NoteBelow = 0.25f;
        const int RingAt = 28, NoteAt = 45;

        static Pose Held() => Hands(Upright(), 0.36f, 1.28f, -90f, 0.10f, 1.00f);

        static MoveDef Unsung(string id, NagiRings.Height at, Pose hang, Pose back, Pose struck) => GonryuCues.Beats(new MoveDef(id, "The One Note", 50)
            .Hold(8, hang, Ease.InOutQuad)
            .Hold(24, back)
            .Hold(RingAt, struck, Ease.OutExpo)
            .Hold(38, struck)
            .Home(50, Held())
            .Unflinching(50)
            .Tolls(RingAt, at, 7, () => T.bellSpeed, silent: true)
            .Step(49, Next).Fx(6, 6, FxKind.Glint).Sword(), 24);

        static readonly MoveDef NoteLow = Unsung(OneNoteLow, NagiRings.Height.Low, Hands(Bent(), 0.40f, 0.72f, -90f, -0.06f, 0.70f), Hands(Bent(), 0.40f, 0.70f, -90f, -0.20f, 0.74f),
                Hands(Bent(), 0.40f, 0.70f, -86f, 0.28f, 0.42f)),
            NoteMid = Unsung(OneNoteMid, NagiRings.Height.Mid, Hands(Turned(), 0.38f, 1.28f, -90f, -0.20f, 1.06f), Hands(Turned(), 0.38f, 1.28f, -90f, -0.36f, 1.08f),
                Hands(Leaning(), 0.48f, 1.28f, -84f, 0.44f, 1.02f)),
            NoteHigh = Unsung(OneNoteHigh, NagiRings.Height.High, Hands(Tall(), 0.40f, 1.60f, -90f, 0.04f, 1.40f), Hands(Tall(), 0.40f, 1.64f, -90f, -0.14f, 1.46f),
                Hands(Tall().Chest(-2f), 0.42f, 1.64f, -84f, 0.36f, 1.36f));

        /// <summary>The note itself: the bell over everything, let go into, and Nagi still after it. Whoever is against Nagi when it leaves is inside it.</summary>
        static readonly MoveDef Note = GonryuCues.Beats(new MoveDef(OneNoteLast, "The One Note", 125)
            .Hold(18, Hands(Tall(), 0.24f, 1.72f, 70f, -0.10f, 1.30f), Ease.InOutQuad)
            .Hold(41, Hands(Tall().Chest(16f), 0.20f, 1.74f, 80f, -0.30f, 1.24f))
            .Hold(NoteAt, Hands(Leaning(), 0.44f, 1.40f, -70f, 0.46f, 1.10f), Ease.OutExpo)
            .Hold(104, Hands(Leaning(), 0.42f, 1.34f, -88f, 0.44f, 1.04f))
            .Home(125, Hushed())
            .Unflinching(NoteAt)
            .Step(NoteAt, f =>
            {
                var hush = NagiHush.Of(f);
                hush?.RingsAloud();
                hush?.Lift();
                NagiRings.Of(f)?.Send(NagiRings.Height.Man, 14, T.noteSpeed);
            })
            .Mark(18, NagiCues.NoteLifts).Mark(NoteAt, NagiCues.NoteRings)
            .Gust(NoteAt, new Vector2(12f, 2f), 0.60f).Fx(18, 18, FxKind.Glint).Fx(NoteAt, NoteAt, FxKind.Dust).Sword(), 41);

        /// <summary>The cloth falls off the bell and the tongue is hung back in. Forced, once; a blow into it is a blow, and stops nothing.</summary>
        public static readonly MoveDef Last = GonryuCues.Beats(new MoveDef(OneNote, "The One Note", 60)
            .Hold(14, Hands(Kneeling(), 0.30f, 0.90f, -90f, 0.10f, 0.80f), Ease.InOutQuad)
            .Hold(34, Hands(Gathered(), 0.32f, 1.10f, -90f, 0.30f, 0.70f), Ease.InOutQuad)
            .Hold(48, Hands(Upright(), 0.34f, 1.24f, -90f, 0.32f, 0.80f), Ease.InOutQuad)
            .Home(60, Held())
            .Invuln(1, 3).Unflinching(60)
            .Step(20, Begin).Step(59, Next)
            .Mark(14, NagiCues.NoteBares).Mark(34, NagiCues.NoteTongue).Sword(), 48);

        /// <summary>What is left of the order the three come in, for each Nagi.</summary>
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Fighter, Queue<MoveDef>> Orders = new();

        static void Begin(Fighter f)
        {
            if (f.ctx == null) return;
            var left = new List<MoveDef> { NoteLow, NoteMid, NoteHigh };
            var dice = f.ctx.Random.Stream("nagi/note");
            var order = Orders.GetOrCreateValue(f);
            order.Clear();
            while (left.Count > 0)
            {
                int k = Mathf.Min(left.Count - 1, (int)(dice.Value() * left.Count));
                order.Enqueue(left[k]);
                left.RemoveAt(k);
            }
            order.Enqueue(Note);
            NagiHush.Of(f)?.LayWhole();
        }

        static void Next(Fighter f)
        {
            if (!Orders.TryGetValue(f, out var order) || order.Count == 0) return;
            // each of them is sent to where Nagi last heard him
            float way = f.opponent != null ? (f.believesFoeAt ?? f.opponent.Pos.x) - f.Pos.x : 0f;
            if (way * f.facing < -0.2f) f.SetFacing(-f.facing, true);
            f.StartMove(order.Dequeue());
        }

        /// <summary>The note has come home: Nagi on the knees, the bell bare on the stone, and nothing covers either.</summary>
        internal static readonly MoveDef Silenced = GonryuCues.Beats(new MoveDef(SilencedId, "Silenced", 130)
            .Hold(6, Hands(P().Hip(-0.10f, -0.20f, 10f).Chest(16f).Head(-18f).Feet(0.30f, -0.34f), 0.30f, 1.00f, -80f, 0.20f, 1.30f), Ease.OutExpo)
            .Hold(26, Hands(Kneeling().Chest(-40f).Head(30f), 0.44f, 0.56f, -90f, 0.30f, 0.30f), Ease.InOutQuad)
            .Hold(108, Hands(Kneeling().Chest(-42f).Head(32f), 0.44f, 0.56f, -90f, 0.30f, 0.28f))
            .Home(130, Hushed())
            .Mark(6, NagiCues.NoteHome).Fx(26, 26, FxKind.Dust).Sword(), 6);

        static void RegisterOneNote() { }
    }
}
