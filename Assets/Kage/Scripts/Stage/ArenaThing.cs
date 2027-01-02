using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>One thing of an arena (SAN-339): where it is, who has it, and its picture. <see cref="ArenaThings"/> does everything with it.</summary>
    public sealed class ArenaThing
    {
        /// <summary>crate, lantern, jar, keg, bomb or flamer.</summary>
        public readonly string Kind;
        /// <summary>The encounter whose arena it belongs to (its index).</summary>
        public readonly int Encounter;
        /// <summary>The middle of its base, world.</summary>
        public Vector2 Feet { get; internal set; }
        /// <summary>Who has it in his hands, or null.</summary>
        public Fighter Holder { get; internal set; }
        /// <summary>It lies on a floor, whole, and nobody has it.</summary>
        public bool Lies => !Gone && Holder == null && Flight == null && still;
        /// <summary>It is broken or burst.</summary>
        public bool Gone { get; internal set; }
        /// <summary>A keg's fuse burns, or a bomb ticks.</summary>
        public bool Burns => fuse > 0;
        /// <summary>It bursts when its time is up.</summary>
        internal bool Explodes => Kind is RoadThing.Keg or RoadThing.Bomb;
        /// <summary>The share of its time that is left, 1 to 0.</summary>
        internal float Left => fuse > 0 ? Mathf.Clamp01(fuse / (float)Mathf.Max(1, whole)) : 0f;

        internal Projectile Flight;         // the shot it is while it flies
        internal Fighter thrower;           // who threw it last
        internal int fuse = -1, whole, left;       // frames to the burst, and how many they were; frames its pieces still lie
        internal int bounced;               // times a bomb has come off a floor
        internal float way = 1f;            // the way a dragon's head looks
        internal ArenaStream stream;        // the fire it breathes
        internal bool spent;                // thrown: it breathes as soon as it lies
        internal int beat = -99;            // the frame of the fight of its last tick
        internal bool still, struck, rolls;          // rolls: it lies on its side (ArenaThings.Powder.cs)
        internal float fall, spin;
        internal ThingPicture picture;

        /// <summary>Its picture's height, metres.</summary>
        internal float Height => Kind switch { RoadThing.Crate => .6f, RoadThing.Lantern => .66f, RoadThing.Jar => .59f, RoadThing.Bomb => .56f, RoadThing.Flamer => .52f, _ => rolls ? .54f : .74f };
        internal Vector2 Centre => Feet + Vector2.up * (Height / 2f);
        internal ThingTuning.Kind Numbers
        {
            get
            {
                var t = Tuning.Get<ThingTuning>();
                return Kind switch { RoadThing.Crate => t.crate, RoadThing.Lantern => t.lantern, RoadThing.Jar => t.jar, RoadThing.Bomb => t.bomb, RoadThing.Flamer => t.flamer, _ => t.keg };
            }
        }

        internal ArenaThing(string kind, int encounter) => (Kind, Encounter) = (kind, encounter);
    }

    /// <summary>
    /// The picture of a thing (<see cref="ArenaPropArt"/>). It follows after the fighters are drawn, so one that is carried stands in the hands of the drawing on show, behind
    /// him (<see cref="SpriteBridge.Carried"/>).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class ThingPicture : MonoBehaviour
    {
        ArenaThing _of;
        Transform _art;
        float _half;

        internal static ThingPicture Make(ArenaThing thing, Transform parent)
        {
            var p = new GameObject("Thing_" + thing.Kind).AddComponent<ThingPicture>();
            p.transform.SetParent(parent, false);
            p._of = thing;
            p.Show(ArenaPropState.Whole);
            return p;
        }

        internal void Show(ArenaPropState state)
        {
            if (_art != null) MeshKit.DestroySafe(_art.gameObject);
            var (root, size) = ArenaPropArt.Build(_of.Kind, state, transform);
            (_art, _half) = (root, size.y / 2f);
            Place();
        }

        void LateUpdate() => Place();

        internal void Place()
        {
            var feet = _of.Feet;
            float turn = 0f;
            if (_of.Kind == RoadThing.Flamer) transform.localScale = new Vector3(_of.Holder is { } has && has != null ? has.facing : _of.way, 1f, 1f);
            if (_of.Holder is { } by && by != null)
            {
                if (by.Sprites == null || !by.Sprites.Carried(out feet, out turn))
                    feet = (Vector2)by.transform.position + new Vector2(Things.Held.x * by.facing, Things.Held.y);
            }
            else if (_of.Flight != null)
            {
                transform.SetPositionAndRotation(_of.Flight.transform.position, Quaternion.Euler(0f, 0f, _of.spin));
                return;
            }
            var way = Quaternion.Euler(0f, 0f, turn);
            transform.SetPositionAndRotation((Vector3)feet + way * new Vector3(0f, _half, 0f), way);
        }
    }
}
