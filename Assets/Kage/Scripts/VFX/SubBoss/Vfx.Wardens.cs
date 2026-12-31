using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.GonryuCues;

namespace Kage
{
    public partial class Vfx
    {
        // A move's beats are declared sound:false to leave the normal combat
        // tell intact. Give the material its own voice here, once per crossing.
        static void WardenBeats(System.Action<string> bind, string id, int count = 1)
        {
            bind(id + Windup);
            bind(id + Release);
            bind(id + GonryuCues.Contact);
            if (count >= 2) bind(id + GonryuCues.Contact + "2");
            if (count >= 3) bind(id + GonryuCues.Contact + "3");
            bind(id + Fade);
        }

        // Follow the move clock through hit-stop. End on interruption, including
        // Barred turning straight into Timber without passing through idle.
        void WardenRide(string name, Fighter f, float until, System.Action<Ribbon, float> draw)
        {
            var m = f.move;
            float start = f.MoveTime;
            Track(name, MeshKit.Alpha, Order + 44, (m.total + 12f) / 30f, (r, _) =>
            {
                if (!Playing(f, m) || f.MoveTime < start || f.MoveTime >= until) return false;
                draw(r, (f.MoveTime - start) / Mathf.Max(1f, until - start));
                return true;
            });
        }
    }
}
