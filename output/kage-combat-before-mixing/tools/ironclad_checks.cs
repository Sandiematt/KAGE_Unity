// Run in Prototype Play Mode with unity command script eval --file. Swaps Order Ironclad in and steps the
// arena directly at fixed rates, so no keyboard and no real time is involved. Swaps the dummy back at the end.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Kage.CombatLab;

var arena = UnityEngine.Object.FindAnyObjectByType<CombatArena>();
if (!Application.isPlaying || !arena || arena.Fighting) throw new System.InvalidOperationException("Start Prototype in Play Mode first.");
const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;
var type = typeof(CombatArena);
var brain = typeof(HeavyFoe);
object Get(string n) => type.GetField(n, Any).GetValue(arena);
void Set(string n, object v) => type.GetField(n, Any).SetValue(arena, v);
void Foe(string n, object v) => brain.GetField(n, Any).SetValue(arena.foe, v);
object FoeGet(string n) => brain.GetField(n, Any).GetValue(arena.foe);
var tick = type.GetMethod("Tick", Any);
var foe = arena.foe;
var clips = foe.view.Clips;
void Step(float dt = 1 / 60f, int axis = 0) => tick.Invoke(arena, new object[] { dt, axis });
float X() => (float)Get("x");
bool Until(Func<bool> done, float dt = 1 / 60f, int frames = 900)
{
    for (int i = 0; i < frames && !done(); i++) Step(dt);
    return done();
}
var log = new StringBuilder();
bool all = true;
void Check(bool ok, string label) { all &= ok; log.AppendLine((ok ? "PASS " : "FAIL ") + label); }
var table = foe.attacks;
var random = UnityEngine.Random.state;
UnityEngine.Random.InitState(7);
arena.enabled = false;
float block = foe.blockChance;
try
{
    string[] ids = "Idle Walk HeavyOverhead WideCleave SpinSweep360 HeavyBlock HitRecoil Death".Split(' ');
    Check(ids.All(clips.ContainsKey) && clips.Values.All(c => c.travel.Length == c.frameCount && c.fps is >= 12 and <= 15 && c.drawings.Length == c.frameCount),
        $"{clips.Count} stepped clips at 12-15 fps, with travel");

    // Both fighters stand apart, and the foe does only what a case asks.
    void Place(float kage, float at, bool passive = true)
    {
        type.GetMethod("Warp", Any).Invoke(arena, new object[] { kage });
        foe.Enter(at, kage);
        foe.attacks = passive ? new HeavyFoe.Attack[0] : table;
        foe.blockChance = 0;
        Set("blows", 0);
    }
    void Order(string clip)
    {
        Foe("attack", table.First(a => a.clip == clip));
        brain.GetMethod("Play", Any).Invoke(foe, new object[] { clip });
    }
    type.GetMethod("Swap", Any).Invoke(arena, null);
    Check(arena.Fighting && foe.gameObject.activeSelf && !arena.dummy.gameObject.activeSelf, "The swap brings him in and the dummy out");

    // Stalking: he closes in, then holds his distance.
    foreach (float dt in new[] { 1 / 30f, 1 / 144f })
    {
        Place(-2, 3.4f);
        float from = foe.X;
        for (float t = 0; t < .7f; t += dt) Step(dt);
        bool walked = foe.State == "Walk";
        float speed = (from - foe.X) / .7f;
        Until(() => foe.State == "Idle", dt);
        float gap = foe.X - X();
        Check(walked && speed is > 1.6f and < 3.2f && gap is > 1.3f and < 2.1f, $"Stalks at {speed:F1} units/s and stops {gap:F2} away at dt {dt:F3}");
    }
    // A planted boot stays put: the drawing's lowest edge follows the source stride exactly.
    Check(Mathf.Abs(clips["Walk"].stride - 2.75f) < .1f, $"One walk cycle carries him {clips["Walk"].stride:F2} units");

    foreach (var a in table)
    {
        var clip = clips[a.clip];
        float windup = clip.strikes[0] / (float)clip.fps;
        Check(windup >= .6f, $"{a.clip} telegraphs for {windup:F2} s");
        foreach (float dt in new[] { 1 / 60f, .1f })
        {
            Place(-.6f, 1.2f);
            Order(a.clip);
            float at = -1, clock = 0;
            for (; clock < 2 && foe.State == a.clip; clock += dt)
            {
                Step(dt);
                if (at < 0 && arena.Move == "Hit") at = clock;
            }
            Check(at >= windup - 2 * dt && (int)Get("blows") == 1, $"{a.clip} hits once, {at:F2} s in, at dt {dt:F2} ({Get("blows")} blows)");
        }
        Place(-2.6f, 1.6f);
        Order(a.clip);
        Until(() => foe.State != a.clip);
        Check((int)Get("blows") == 0, $"{a.clip} misses from {foe.X - X():F1} away");
        // Held guard, then a late press.
        Place(-.6f, 1.2f);
        Order(a.clip);
        Set("guardHeld", true);
        type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.F, 0 });
        Until(() => (bool)FoeGet("landed") || foe.State != a.clip);
        Check(arena.Move == "Guard" && foe.State == a.clip, $"{a.clip} is guarded ({arena.Move})");
        Place(-.6f, 1.2f);
        Order(a.clip);
        Until(() => foe.Frame == clip.strikes[0] - 1 && (float)FoeGet("elapsed") > .5f / clip.fps);
        type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.F, 0 });
        Until(() => arena.Move == "Parry" || foe.State != a.clip);
        Check(arena.Move == "Parry" && foe.State == "HitRecoil", $"{a.clip} is parried and he reels ({arena.Move}, {foe.State})");
    }

    // Kage's blows.
    var painted = new MaterialPropertyBlock();
    float White() { foe.view.body.GetPropertyBlock(painted); return painted.GetFloat("_Flash"); }
    void Cut(string id = "LightCut1")
    {
        type.GetMethod("Begin", Any).Invoke(arena, new object[] { id, 0 });
        int before = arena.Hits, was = foe.Health;
        Until(() => arena.Hits > before || foe.Health < was || arena.Move != id);
    }
    Place(-.6f, 1.2f);
    int hits = arena.Hits;
    Cut();
    Check(arena.Hits == hits + 1 && White() == 1 && foe.State == "HitRecoil" && foe.Health == foe.health - 1, $"A cut flashes him white and staggers him ({foe.State}, {foe.Health})");
    float stood = foe.X;
    Until(() => foe.State != "HitRecoil");
    Check(foe.X > stood + .1f, $"The recoil slides him {foe.X - stood:F2} back");
    Place(-.6f, 1.2f);
    Order("HeavyOverhead");
    Until(() => foe.Frame == clips["HeavyOverhead"].strikes[0] - 2);
    foe.Take(1, X());
    Check(foe.State == "HeavyOverhead" && White() == 1, "A committed swing flashes but goes through");
    Place(-.6f, 1.2f);
    brain.GetMethod("Block", Any).Invoke(foe, null);
    Until(() => foe.Frame > 3);
    hits = arena.Hits;
    Cut();
    Check(arena.Hits == hits && foe.Health == foe.health && foe.State == "HeavyBlock", $"His block stops a cut ({foe.State})");
    Place(-.6f, 1.2f);
    int landed = 0;
    while (landed < 8 && foe.Take(1, X())) landed++;
    Check(landed == 3 && foe.State == "HeavyBlock", $"He blocks after {landed} staggers in a row");

    Place(-.6f, 1.2f);
    Foe("left", 1);
    Cut();
    Check(foe.Dead, "The last blow drops him");
    bool lies = Until(() => foe.Frame == clips["Death"].frameCount - 1);
    int over = arena.Hits;
    Cut();
    Check(lies && foe.Dead && arena.Hits == over && foe.Health <= 0, "He lies still and takes no more hits");
    Check(Until(() => !foe.Dead) && foe.Health == foe.health, "He stands up again at full health");

    // The brain on its own, against a Kage who only stands there.
    Place(-1.5f, 3.4f, false);
    foe.blockChance = 1;
    var seen = new Dictionary<string, int>();
    string last = null;
    float sum = 0;
    for (float t = 0; t < 60; t += 1 / 60f)
    {
        Step();
        if (foe.State != last) { last = foe.State; seen[last] = seen.GetValueOrDefault(last) + 1; }
        sum += Mathf.Abs(foe.X) > 5.01f ? 1 : 0;
        if (t % 4 < 1 / 60f && arena.Move == null) type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.J, 0 });
    }
    Check(table.All(a => seen.GetValueOrDefault(a.clip) > 0) && seen.GetValueOrDefault("HeavyBlock") > 0 && seen.GetValueOrDefault("Walk") > 0 && sum == 0,
        "One minute of AI: " + string.Join(", ", seen.Select(s => $"{s.Key} {s.Value}")));

    // Sprite only: nothing but his own two renderers.
    Check(foe.GetComponentsInChildren<Renderer>(true).Length == 1 && foe.GetComponentsInChildren<ParticleSystem>(true).Length == 0, "No effects on him");
}
catch (Exception e) { Check(false, e.ToString()); }
finally
{
    foe.attacks = table;
    foe.blockChance = block;
    UnityEngine.Random.state = random;
    if (arena.Fighting) type.GetMethod("Swap", Any).Invoke(arena, null);
    type.GetMethod("Warp", Any).Invoke(arena, new object[] { -.83f });
    arena.enabled = true;
}
log.AppendLine(all ? "ALL PASS" : "FAILURES");
File.WriteAllText("Temp/kage-ironclad-checks.txt", log.ToString());
return log.ToString();
