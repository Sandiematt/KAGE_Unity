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
using Kage;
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
    string[] ids = "Idle Walk Run Block HitRecoil Death ironclad.sunder cleaver.slam cleaver.charge cleaver.kick".Split(' ');
    Check(ids.All(clips.ContainsKey) && clips.Values.All(c => c.travel.Length == c.drawings.Length && c.fps is >= 12 and <= 15),
        $"{clips.Count} clips, with travel");
    Check("Idle Walk Run Death".Split(' ').All(i => clips[i].drawings.Length > clips[i].frameCount) && table.All(a => clips[a.clip].drawings.Length == clips[a.clip].frameCount),
        "Steps and falls have in-betweens, attacks are stepped");

    // Both fighters stand apart, and the foe does only what a case asks.
    void Place(float kage, float at, bool passive = true)
    {
        type.GetMethod("Warp", Any).Invoke(arena, new object[] { kage });
        foe.Meet(CombatArena.Size);
        foe.Place(at, kage);
        Set("wake", 0f);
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
        Check(walked && speed is > 1.6f and < 3.2f && gap > foe.Spacing - .02f && gap < foe.Spacing + .4f, $"Stalks at {speed:F1} units/s and stops {gap:F2} away at dt {dt:F3}");
    }
    // A planted boot stays put: the drawing's lowest edge follows the source stride exactly.
    Check(Mathf.Abs(clips["Walk"].stride - 2.82f) < .05f, $"One walk cycle carries him {clips["Walk"].stride:F2} units");

    // The runtime moves the attack clips are named after.
    var def = CharacterCatalog.Get(OrderIronclad.Id);
    var moves = new MoveSets().Get(def.family).All.ToDictionary(m => m.id);
    foreach (var id in def.abilities) if (AbilityCatalog.Get(id)?.move is MoveDef m) moves[m.id] = m;

    foreach (var a in table)
    {
        var clip = clips[a.clip];
        float windup = clip.strikes[0] / (float)clip.fps, wanted = moves[a.clip].hits[0].from / 60f;
        Check(Mathf.Abs(windup - wanted) <= .12f, $"{a.clip} winds up for {windup:F2} s, its MoveDef for {wanted:F2} s");
        Place(-.6f, 1.3f);
        Order(a.clip);
        foe.Take(1, X());
        Check(foe.State == "HitRecoil", $"{a.clip} can be stopped early in its windup ({foe.State})");
        foreach (float dt in new[] { 1 / 60f, .1f })
        {
            Place(-.6f, 1.3f);
            Order(a.clip);
            float at = -1, clock = 0;
            for (; clock < 2 && foe.State == a.clip; clock += dt)
            {
                Step(dt);
                if (at < 0 && arena.Move == SpriteClips.HitRecoil) at = clock;
            }
            Check(at >= windup - 2 * dt && (int)Get("blows") == 1, $"{a.clip} hits once, {at:F2} s in, at dt {dt:F2} ({Get("blows")} blows)");
        }
        // far is the reach: it lands from there and misses from a step further out.
        Place(-a.far / 2, a.far / 2);
        Order(a.clip);
        Until(() => foe.State != a.clip);
        Check((int)Get("blows") == 1, $"{a.clip} lands from its far of {a.far:F2} ({Get("blows")} blows)");
        float apart = a.far + .9f;
        Place(-apart / 2, apart / 2);
        Order(a.clip);
        Until(() => foe.State != a.clip);
        Check((int)Get("blows") == 0, $"{a.clip} misses from {apart:F1} away");
        // Held guard, then a late press.
        Place(-.6f, 1.2f);
        Order(a.clip);
        Set("guardHeld", true);
        type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.F, 0 });
        Until(() => (bool)FoeGet("landed") || foe.State != a.clip);
        Check(arena.Move == SpriteClips.Block && foe.State == a.clip, $"{a.clip} is guarded ({arena.Move})");
        Place(-.6f, 1.2f);
        Order(a.clip);
        Until(() => foe.Frame == clip.strikes[0] - 1 && (float)FoeGet("elapsed") > .5f / clip.fps);
        type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.F, 0 });
        Until(() => arena.Move == "Parry" || foe.State != a.clip);
        Check(arena.Move == "Parry" && foe.State == "HitRecoil", $"{a.clip} is parried and he reels ({arena.Move}, {foe.State})");
    }

    // The shape of the blows. Kage stands out of range, so no swing is spent. The foe faces left.
    bool Reach(float ahead, float height) => foe.Reaches(new Vector2(foe.X - ahead, height));
    void Show(string clip, int after)
    {
        Place(-3, 1.3f);
        Order(clip);
        Until(() => foe.Frame == clips[clip].strikes[0] + after);
    }
    Show("cleaver.kick", 0);
    var boot = clips["cleaver.kick"];
    float foot = SpriteFighterView.Anchor(boot, boot.frames[foe.Frame].contact, Vector2.zero, 1).x;
    Check(Reach(foot, 0) && !Reach(-1, 0), $"The boot lands at {foot:F2} and nowhere behind him");
    Show("ironclad.sunder", 0);
    Check(Reach(1.2f, 1.35f) && !Reach(1.2f, 5), "The overhead catches a low jump");
    Show("ironclad.sunder", 1);
    Check(Reach(2, 0) && !Reach(2, 1.6f * CombatArena.Size), "A full jump clears the hammer once it is low");
    Show("cleaver.charge", 0);
    Check(Reach(-1.2f, 0), "The charge strikes behind him too");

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
    float dug = foe.X;
    Until(() => foe.State != "HitRecoil");
    Check(foe.X > dug + .1f, $"The recoil slides him {foe.X - dug:F2} back");
    Place(-.6f, 1.2f);
    Order("ironclad.sunder");
    Until(() => foe.Frame == clips["ironclad.sunder"].strikes[0] - 1);
    foe.Take(1, X());
    Check(foe.State == "ironclad.sunder" && White() == 1, "A committed swing flashes but goes through");
    // A blocked cut: a spark, a short stop and no damage.
    var spark = typeof(InkImpact).GetField("guardAge", Any);
    Place(-.6f, 1.2f);
    brain.GetMethod("Block", Any).Invoke(foe, null);
    Check(!foe.Guarding, "His guard takes a moment to come up");
    Until(() => foe.Guarding);
    hits = arena.Hits;
    type.GetMethod("Begin", Any).Invoke(arena, new object[] { "LightCut1", 0 });
    Until(() => (bool)Get("struck") || arena.Move == null);
    float stop = arena.effects.FreezeRemaining, age = (float)spark.GetValue(arena.effects);
    Check(arena.Hits == hits && foe.Health == foe.health && foe.State == "Block", $"His block stops a cut ({foe.State})");
    Check(stop > 0 && stop < .06f && age < .02f, $"The block sparks and stops the fight for {stop * 1000:F0} ms");

    // Three blows in a row: the third lands, then armour until the guard is up.
    Place(-.6f, 1.2f);
    bool three = foe.Take(1, X()) && foe.Take(1, X()) && foe.Take(1, X());
    Check(three && foe.State == "Block" && !foe.Guarding && foe.Health == foe.health - 3, $"The third stagger lands and raises his guard ({foe.State})");
    Check(foe.Take(1, X()) && foe.State == "Block" && foe.Health == foe.health - 4, "A blow while the guard comes up hurts but does not stagger him");
    Until(() => foe.Guarding);
    Check(!foe.Take(1, X()) && foe.Health == foe.health - 4, "Then he blocks");
    Check(foe.Take(1, foe.X + 1) && foe.State == "HitRecoil", $"A blow from behind is never blocked ({foe.State})");
    // Hammering on his guard does not keep it up for ever.
    Place(-.6f, 1.2f);
    brain.GetMethod("Block", Any).Invoke(foe, null);
    float guarded = 0;
    for (; guarded < 5 && foe.State == "Block"; guarded += 1 / 60f)
    {
        if (foe.Guarding) foe.Take(1, X());
        Step();
    }
    Check(guarded < 1.9f, $"Under steady blows his guard drops after {guarded:F2} s");

    // Without the effects the hits and blocks still happen.
    var fx = arena.effects;
    foreach (var (label, off, on) in new (string, Action, Action)[] {
        ("no", () => arena.effects = null, () => arena.effects = fx),
        ("disabled", () => fx.enabled = false, () => fx.enabled = true),
        ("hidden", () => fx.gameObject.SetActive(false), () => fx.gameObject.SetActive(true)) })
    {
        off();
        try
        {
            Place(-.6f, 1.2f);
            hits = arena.Hits;
            Cut();
            bool cut = arena.Hits == hits + 1 && foe.Health == foe.health - 1;
            Place(-.6f, 1.2f);
            brain.GetMethod("Block", Any).Invoke(foe, null);
            Until(() => foe.Guarding);
            Cut();
            bool blocked = arena.Hits == hits + 1 && foe.Health == foe.health;
            Place(-.6f, 1.3f);
            Order("cleaver.kick");
            Until(() => foe.State != "cleaver.kick");
            Check(cut && blocked && (int)Get("blows") == 1, $"With {label} effects a cut lands {cut}, a block holds {blocked}, the boot hits {Get("blows")}");
        }
        finally { on(); }
    }

    Place(-.6f, 1.2f);
    Foe("left", 1);
    Cut();
    Check(foe.Dead, "The last blow drops him");
    bool lies = Until(() => foe.Frame == clips["Death"].frameCount - 1);
    int over = arena.Hits;
    Cut();
    Check(lies && foe.Dead && arena.Hits == over && foe.Health <= 0, "He lies still and takes no more hits");
    Check(Until(() => !foe.Dead) && foe.Health == foe.health, "He stands up again at full health");

    // Nobody overlaps: standing, walking into each other, through a whole swing with Kage at the wall, and on his return.
    float wall = (float)type.GetProperty("Limit", Any).GetValue(arena);
    foreach (var a in table)
    {
        Place(-wall, -wall + foe.Spacing + .1f);
        Order(a.clip);
        float closest = 9;
        Until(() => { closest = Mathf.Min(closest, Mathf.Abs(foe.X - X())); return foe.State != a.clip; });
        Check(closest >= foe.Core - .02f, $"{a.clip} against the wall never comes closer than {closest:F2} (core {foe.Core:F2})");
    }
    Place(-1, 1.6f);
    float nearest = 9;
    for (int i = 0; i < 180; i++) { Step(1 / 60f, 1); nearest = Mathf.Min(nearest, foe.X - X()); }
    Check(nearest >= foe.Core - .02f, $"Kage walking into him stops {nearest:F2} away");
    foreach (float at in new[] { -wall, 0, wall })
    {
        Place(at, 0);
        Foe("left", 1);
        foe.Take(1, X());
        Until(() => foe.Dead);
        type.GetField("x", Any).SetValue(arena, foe.X);
        Until(() => !foe.Dead);
        Check(Mathf.Abs(foe.X - X()) > foe.Spacing + .3f, $"He returns {Mathf.Abs(foe.X - X()):F2} away from Kage standing on him");
    }

    // Mercy: nothing lands on a downed Kage, and the foe backs off until he has his guard again.
    Place(-.4f, 1.4f, false);
    foe.blockChance = 0;
    type.GetMethod("Begin", Any).Invoke(arena, new object[] { SpriteClips.Death, 0 });
    int swings = 0;
    string doing = null;
    float farthest = 0;
    bool stood = false;
    for (int i = 0; i < 400; i++)
    {
        Step();
        if (foe.State != doing) { doing = foe.State; if (foe.Attacking) swings++; }
        farthest = Mathf.Max(farthest, foe.X - X());
        if (arena.Move == null && (float)Get("wake") <= 0) { stood = true; break; }
    }
    Check(stood && swings == 0 && (int)Get("blows") == 0 && farthest > foe.Spacing + 1, $"He gives a downed Kage {farthest:F2} units and starts {swings} swings");
    Place(-.4f, 1.4f);
    Order("ironclad.sunder");
    Until(() => foe.Frame == clips["ironclad.sunder"].strikes[0] - 1);
    type.GetMethod("Begin", Any).Invoke(arena, new object[] { SpriteClips.Death, 0 });
    Until(() => foe.State != "ironclad.sunder");
    Check(arena.Move == SpriteClips.Death && (int)Get("blows") == 0, "A swing already on its way passes over him");

    // The brain on its own, against a Kage who only stands there.
    Place(-1.5f, 3.4f, false);
    foe.blockChance = 1;
    var seen = new Dictionary<string, int>();
    string last = null;
    float sum = 0, tapped = -9;
    for (float t = 0; t < 60; t += 1 / 60f)
    {
        Step();
        if (foe.State != last) { last = foe.State; seen[last] = seen.GetValueOrDefault(last) + 1; }
        sum += Mathf.Abs(foe.X) > 5.01f ? 1 : 0;
        // A cut every couple of seconds, thrown when he stands free to answer it.
        if (t - tapped > 2 && arena.Move == null && (foe.State is "Idle" or "Walk") && foe.X - X() < 2.5f && (tapped = t) >= 0) type.GetMethod("Press", Any).Invoke(arena, new object[] { Key.J, 0 });
    }
    Check(table.All(a => seen.GetValueOrDefault(a.clip) > 0) && seen.GetValueOrDefault("Block") > 0 && seen.GetValueOrDefault("Walk") > 0 && sum == 0,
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
