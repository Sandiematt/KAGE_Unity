using UnityEngine;
using Kage.Rules;

namespace Kage
{
    /// <summary>One thing of an arena (SAN-339): where it is, who has it, and its picture. <see cref="ArenaThings"/> does everything with it.</summary>
    public sealed class ArenaThing
    {
        /// <summary>crate, lantern, jar or keg.</summary>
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
        /// <summary>A keg's fuse burns.</summary>
        public bool Burns => fuse > 0;

        internal Projectile Flight;         // the shot it is while it flies
        internal Fighter thrower;           // who threw it last
        internal int fuse = -1, left;       // frames to the burst; frames its pieces still lie
        internal bool still, struck, rolls;          // rolls: it lies on its side (ArenaThings.Powder.cs)
        internal float fall, spin;
        internal ThingPicture picture;

        /// <summary>Its picture's height, metres.</summary>
        internal float Height => Kind switch { RoadThing.Crate => .6f, RoadThing.Lantern => .66f, RoadThing.Jar => .59f, _ => rolls ? .54f : .74f };
        internal Vector2 Centre => Feet + Vector2.up * (Height / 2f);
        internal ThingTuning.Kind Numbers
        {
            get
            {
                var t = Tuning.Get<ThingTuning>();
                return Kind switch { RoadThing.Crate => t.crate, RoadThing.Lantern => t.lantern, RoadThing.Jar => t.jar, _ => t.keg };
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
