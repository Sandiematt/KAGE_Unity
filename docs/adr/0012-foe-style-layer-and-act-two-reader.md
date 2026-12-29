# ADR-0012: The foe style layer and the Act II reader

- Status: Accepted (2026-12-03, SAN-155). Addendum of 2026-12-25 (SAN-214): [the styles after the sprite run](#addendum-2026-12-25-the-styles-after-the-sprite-run)
- Affects: SAN-153 (Act II spec), the Act II sub-boss tickets (Tsugumi, Sayo, Utsushi, Kasane) and the Interlude's Young Rem, each of which adds one style

> **2026-12-29** — All fights use [one tuning](../combat-flow.md#2e-boss-tuning). Styles use their authored chances directly. The shared reaction floor is 10 frames.

## Phase 5 amendment

The [boss difficulty rules](../combat-flow.md#2e-bosses-and-difficulty) supersede the immediate Act II answer below. Observation still records a start immediately. For styles using delayed reads, the AI schedules the decision, rolls success and timing error on `style/read/<FighterId>`, and hands the result to the reader. This keeps extra draws separate from the style's offensive choices. Each jump allows one anti-air attempt. The original timing remains available through the tuning switches.

## Context

In the JS game each Act II sub-boss (and Young Rem) has a fighting-style file, `41-styles/<name>.js`. A style wraps the foe's AI: its `decide` is asked before the shared AI's decision (Kage mashing, his posture failing, its own posture failing, a guard held, Kage in the air, a corner), its `strings` are weighted sequences with situations of their own, its per-tick `update` reads Kage's blows (parry the cut it has seen, dash on the beat a blow would land), and two helpers in `kasane.js` are shared by all four: `act2Mash` (the attacks Kage started in the last 4 s) and `act2Guard` (a guard raised so it lands inside the parry window, timed by the blow and not by the AI's reaction).

Unity has one AI for every foe (`AIInputSource`, ADR-0005, SAN-95): the utility AI with a profile per JS archetype, ability slots and boss strings (ADR-0008), and its own read of repeated attacks (docs/combat-flow.md). Every one of its choices rolls on the fight's `ai/<FighterId>` stream (ADR-0002), so Act I's fights replay frame for frame and their tests depend on it. The JS style code cannot be ported: it drives the JS fighter's state directly. The spec (SAN-153) asks for a layer over the shared AI that overrides it only when one of its rules fires, a shared reader, one class per style, and no change at all for a foe without a style.

## Decision

### Shape

```csharp
public abstract class FoeStyle                       // Combat/FoeStyle.cs
{
    protected StyleRule Rule(string name, StyleResponse response);   // appended; asked in order
    public IReadOnlyList<StyleRule> Rules { get; }
    public virtual BlowRead ReadBlow(StyleView v, MoveDef blow);    // default: Pass
}

public sealed class StyleRule                        // situation -> response
{
    Vector2 range;                                   // distance band to Kage, metres
    bool? kageGuarding, kageAirborne, kageCornered, ownCornered;     // null = either
    float kagePostureAtLeast, ownPostureAtLeast;     // posture bar fill 0..1 ("failing" = nearly full); 0 = any
    int kageMashAtLeast;                             // reader's mash count; 0 = any
    Func<StyleView, bool> when;                      // anything else (a phase, a move Kage keeps using)
    float chance; int cooldownFrames; bool everyFrame;
}

public sealed class StyleResponse                    // Combat/StyleResponse.cs: a sequence of StyleSteps
{
    static Move(Btn, fwd, dy); Ability(id); String(params StyleStep[]); StepIn(frames); StepOut(frames); DashIn(); DashOut(); Guard(frames);
}

public enum BlowRead { Pass, Parry, Guard, Dodge }
public static class FoeStyles { For(characterId); Register(id, make); Unregister(id); }   // the registry
public sealed class ActTwoReader { Mash; IsMashing; TimesSeen(id); Repeats(id, lookback); Recent; Arm(read); TakeDue(framesToBlow); }
```

- **A style belongs to one character** and is looked up by character id. `AIInputSource.Configure(def)` asks `FoeStyles.For(def.id)`; a new instance is made per fighter (a rule's cooldown is that fighter's). The registry has one line per style, as `BossCatalog.Ensure` has one per boss. A character with no entry gets no style and no reader.
- **Rules are ordered.** At each of the AI's decision points (where it would run `DecideProfiled` or the legacy `Decide`) the style's rules are asked first, in order. The first rule whose situation holds, whose response can start (`StyleResponse.CanStart`: no retreat into a wall behind, an ability that is enabled and off cooldown), that is off its cooldown and whose chance rolls plays its response, and the shared AI's decision (and its `Restrain`) is skipped for that point. A rule marked `everyFrame` is asked on every frame the foe is free instead (a reaction: Tsugumi punishing a jump the moment she sees it), but never cuts into a response the style is already playing.
- **Situations** are what the spec names: the distance band, Kage guarding (`IsGuarding`), Kage airborne (`!Grounded`), either side's back to a wall (`AIInputSource.WallBehind`, the fight's bounds, SAN-116), Kage's posture and the foe's own (`PostureFill`; Unity's bar fills toward a guard-break, so the JS "guard < 40" is a fill of 0.6 or more), and Kage mashing (the reader's count). `when` covers the rest; `StyleView.Phase` gives the boss phase for a JS string marked `phase: 1`.
- **Responses** go through the same `FrameInput` as everything else: a move is a button with a direction, an ability is its slot, a string is a list of steps (`Press`, `Ability`, `Walk`, `Dash`, `Wait`, `Guard`). The steps become the AI's ordinary plan; each step after the first waits until the fighter can take it (out of its move, or in the running move's chain window for a button the move chains into) and the string is dropped after `AIInputSource.StyleStepMaxWait` (60) frames or when the foe is hit. A `Guard` step is held as a stance, so the shared AI's stance parry still applies.
- **Defensive reads.** On the frame the reader sees a new attack of Kage's, the style's `ReadBlow` says what to do about it: `Pass` (the default) leaves it to the shared AI's profile rolls, as today; `Parry`, `Guard` or `Dodge` arm the reader's timed answer, and the shared AI's own parry, guard and dodge rolls leave that attack alone.

### The shared Act II reader

One `ActTwoReader` per foe with a style, fed Kage every poll on the fight clock:

- **Mash count**: the attacks Kage started (`Fighter.InAttackMove` moves: a blow, a throw, a projectile or a counter window; each chain link counts) in the last `WindowFrames` = 240 (4 s). `NormalPlay` = 6 (the JS styles' "a flurry" threshold) and `Mashing` = 9 (9 to 12 is a masher).
- **Seen moves**: `TimesSeen(id)` over the fight, the last `RecentKept` (8) starts in order, and `Repeats(id, lookback)`: how many of the `lookback` starts before his latest were this move (Sayo's "a cut seen in the last two", Utsushi's "seen twice in the last four"). The JS `world.predictability` is not ported; a style that wants it reads `TimesSeen` against `AttacksSeen`.
- **The timed answer**: the armed read is handed to the AI once the blow is its lead away, measured from the blow's own frames (`firstHit - moveFrame`), never from the AI's reaction delay. A parry presses Guard half a parry window ahead (`ParryTuning.windowFrames / 2`, the JS `win` of 0.075 s), as a parry attempt (`AIInputSource.ParryAttempt`), so the blow lands in the middle of the window; a guard already up drops for one frame first so the press opens a window. `Guard` raises a plain guard 10 frames ahead; `Dodge` starts the back step 6 frames ahead (its invulnerability runs frames 2 to 16), or the forward slide out of a corner. Nothing is answered while the foe is attacking, in the air or reeling; an unblockable blow or a throw gets no guard.

### Determinism

- The style rolls on its own stream, `style/<FighterId>` (`StyleView.Chance`), never on `ai/<FighterId>`. A style whose rules never fire leaves the fight frame for frame as it is with no style (`FoeStyleTests` compares the two for a footman, a Hollow Shade and Kuroe). A rule that fires changes the AI's later draws, as any decision would.
- With no style the layer costs a null check: no reader, no rolls, no gated steps. Act I's foes have none, so their fights and tests are unchanged.

### Adding a style (the Act II tickets)

```csharp
public sealed class KasaneStyle : FoeStyle
{
    public KasaneStyle()
    {
        Rule("a flurry: the weight into it from range", StyleResponse.String(StyleStep.Ability("kasaneChain"), StyleStep.Press(Btn.S)))
            .Within(1.5f, 3.0f).KageMashing().Chance(0.7f);
        Rule("his posture failing: give ground", StyleResponse.StepOut(24)).Within(0f, 2.1f).OwnPostureAtLeast(0.65f).Chance(0.55f);
        Rule("too close for the chain", StyleResponse.String(StyleStep.Walk(-1, 14), StyleStep.Wait(8), StyleStep.Ability("kasaneChain")))
            .Within(0f, 0.85f).Chance(0.4f);
    }

    public override BlowRead ReadBlow(StyleView v, MoveDef blow)
    {
        bool read = v.Mash >= ActTwoReader.NormalPlay || v.Reader.TimesSeen(blow.id) >= 3;
        return v.Chance(read ? 0.8f : 0.22f) ? BlowRead.Parry : BlowRead.Pass;
    }
}
// FoeStyles: [Kasane.Id] = () => new KasaneStyle(),
```

## Considered options

- **Port the JS style hooks** (`decide`, `strings`, `update`, `on.*`): rejected. They write the JS fighter's state directly (`f.setState('block')`, `f.ctrl.dashP`), which Unity's fighter only takes through input (ADR-0004).
- **A second AI class per sub-boss**: rejected. Everything the shared AI already does well (profiles, abilities, boss strings, the read and the stance parry, wall checks, engagement) would be copied, and Act I's sub-bosses showed one AI with data is enough.
- **Rolling the style's chances on the AI's stream**: rejected. Any style, even one that never acts, would shift every later AI draw and make "no rule fired" impossible to tell apart from "the shared AI changed".
- **Rules asked on every frame by default**: rejected. A rule with a 0.55 chance would fire almost at once; the JS `decide` runs on the decision clock. Reactions opt in with `everyFrame`.
- **Event hooks on parry, block, land and hurt** (the JS `on.*`): not built. The Unity AI already answers its own parry (`AnswerParry`) and punishes a guarded blow. A style ticket that needs one adds a virtual method to `FoeStyle` called from the AI's existing spot; this ADR is the place to note it.

## Consequences

- An Act II style is one class and one registry line, and touches no other fighter.
- The four sub-boss styles share one reader, so "mashing", "a cut he keeps using" and "the parry on the beat" mean the same in every fight and are tested once.
- A style can only do what the input interface can: no teleports, no state writes. A JS move a style needs that Unity lacks becomes an ability (ADR-0008), not a style trick.
- `AIInputSource.StyleRulesFired`, `LastStyleRule`, `StyleDecisionsAsked` and `Reader` are public for tests; nothing in play reads them.

## Young Rem's style (SAN-160)

`YoungRemStyle` (Roster/YoungRemStyle.cs, registered for `young_rem`) is the first style built on the layer and needed no new hook. Four rules, asked in this order: Kage airborne within 2.2 m (Iai Draw, the rising cut, 0.8); the family form from 1.4 to 3.2 m (dash, Iai Draw, Rising Moon, a jump, the air cut; 0.6, 150-frame cooldown); two light cuts within 1.5 m (jab into cross, 0.5); a skip back 18 frames (0.2). He is no sub-boss: no rule asks the reader about Kage and `ReadBlow` stays `Pass`, so the shared AI answers Kage's blows as it does for any foe. A style string's ordered steps are gated on the fighter being free, so a `Press` after a dash is pressed at once and replaces the first press in the buffer: put a `Wait` between a dash-started cut and its chain press.

## Sayo's deflection answer (SAN-164)

`FoeStyle.AfterParry(StyleView)` returns an optional input sequence when the shared AI observes a successful parry. The default delegates to the existing tier delay and attack roll. Sayo rolls her wait on the style stream, remembers the last beat per fighter and queues the critical Kaeshi ability. Her defensive read uses the reader's two most recent preceding cuts and four-second mash count.

## Tsugumi's reactions during footwork (SAN-163)

`FoeStyle.ReactDuringFootwork` lets a style's every-frame rules replace a standalone walking or waiting response. Tsugumi opts in so she can answer a jump, dash or held guard as soon as she sees it while making room to throw. Committed attacks and queued strings keep their existing gates, except a string of which only walks and waits are left (`AIInputSource.OnlyFootworkLeft`, 2026-12-29): that is footwork too, and she used to finish it while he dashed at her. A timed step scheduled by the Act II reader takes its own frame before the next rule can act.

A string's button step that chains waits for the move the previous button started (`AIInputSource.StepGateOpen`). Before SAN-163 the third press of a three-button string opened in the first move's chain window, was spent on the same link and the string lost its last cut.

## Act II road styles

Act I's checkpoints (the Order's footmen, runners, chainthrowers, shieldbearers and ironclads, and the odd Hollow) fight on the shared AI alone. By Act II Kage has beaten Raikon and carries a whole act's weapons and armour, and the Hollows have watched him: the foes at Act II's checkpoints fight like foes that know how he fights. `ActTwoRoadStyles` (Combat/ActTwoRoadStyles.cs) gives each Act II road foe a style with the reader: the Hollow Shade (parries the cut he repeats, draw-cuts a spent blow, throws or reaps a held guard), the Hollow Flicker (steps back from a habit or a flurry, dashes back through a whiff), the Hollow Mimic (turns aside his favourite blow, keeps knife range, kunai into a retreat), the Hollow Ward (guards a flurry, parries a blow seen twice, lunges at spear's length), the Hollow Husk (walls up against a habit, grapples a guard, quakes his landing) and the Order Runner (darts through a whiff or a retreat, steps out of a habit). Their shared reads (a spent blow, a habit, a retreat, a jump) are on `ActTwoRoadStyle`.

The same characters appear on Act I roads, so these styles are looked up by chapter, not only by character id: `FoeStyles.For(characterId, chapterId)` returns the Act II road style when the chapter is `act2`, else the character's own (`For(characterId)`). `AIInputSource.chapter` carries the chapter to `Configure`; `StretchSession` sets it from `StretchData.Chapter` on the foes it spawns. An Act I road (and any fight without a chapter) gets exactly what it got before, so Act I's fights still replay frame for frame. Act II's sub-bosses and Akari are not in the road map and keep their own styles.

## Addendum, 2026-12-25: the styles after the sprite run

SAN-214 gave Act II's sub-bosses, the Ward and the Mimic fights of their own (ADR-0015), and the Shade, the Flicker and the Husk new plans on Act II's roads. **The layer did not change**: `FoeStyle.cs`, `StyleResponse.cs`, `ActTwoReader.cs` and `AIInputSource*.cs` are as they were, and no style needed a new hook. Akari uses all of them, so that was also a condition. Where the sections above describe what one of these nine does, this one replaces them. Young Rem, the Order Runner and Akari fight as before.

### The sub-bosses

Each style now holds two fights. A rule belongs to one phase, and nothing of the second begins before the change has been shown: until `PhaseController.InStance` holds, the buttons still give the first phase's moves. All four set `PicksItsMoment` and `ReactDuringFootwork`: against a player they have read they begin no blow he would cut into, and a jump or a missed blow ends a step of theirs at once. No rule of a phase holds over a Kage who lies there or is getting up: that is left to the wake strings of the move set (`PatternGate.Down`). None of the four stands and waits: the last rules of a phase walk in, step out or shift the feet. The shared AI's jump-in is off for Sayo, Utsushi and Kasane (`AiProfile.jumpRate` 0), who have nothing to strike with in the air.

| Style | First phase | Second phase | After a parry of its own | Its read of Kage's blows |
| --- | --- | --- | --- | --- |
| `TsugumiStyle` | Fan from throwing distance, one or two touches at different heights, away again | Knee, dives and returning knives; closes in from 1.3 m on | 13 frames, then two heights: Slit and Doorstep, or Flying Knee and Talon | A repeat or a flurry is parried. Anything else she steps out of; as the Sender she guards half of them instead |
| `SayoStyle` | One draw at a time, each out of the same stillness | Strings from hand to hand, the scabbard held out against a flurry, Late Moon given room | 10 or 18 frames, half the time 4 more, and never the same wait twice running; then Kaeshi, or the Second Kaeshi | A cut among his last two, or a flurry: parry (0.92). Else 0.5 |
| `UtsushiStyle` | Gives back what he did last, slips a blow it knows with Echo Step, takes hold of a guard | Low under a guard, backwards at a Kage a step away, crossed blades against a flurry, the play under 42 % of its health | The parried technique as a Borrowed Cut; in the second phase one of its own cuts | A blow seen twice in his last four, or a flurry: parry (0.78) or a step. Else parry 0.28 |
| `KasaneStyle` | A cast for each thing Kage does at the end of the chain, a step back from whoever gets inside it | Sickle and weight by turns, over his head when there is no way through, the ultimate under 36 % | 13 frames, then by distance: Countersign or Weight Flick; Dead Weight or Debit | Parry 0.8 for a known blow, 0.22 for a new one, else a guard. A projectile or a flying chain is guarded |

The chances are Normal's. Difficulty moves them (`StyleView.Edge`), and the reader's own delay and misses come on top.

What the four taught, for the next style:

- **A situation is asked by the rule, not by the ability.** A rule that starts an ability does not ask that ability's own `when`. Tsugumi's Dead Letters checks it inside the rule (`AbilityHolds`), and Utsushi's play has one test for both (`UtsushiAbilities.MayPlay`).
- **A chance on an `EveryFrame` rule is rolled on every frame.** What reads like "half the time" is then as good as certain. The sub-bosses use it on purpose: a small chance for each frame of a miss (0.12 to 0.14) punishes a long recovery more often than a short one. The foes of the roads roll once for each thing he does instead (`Once` in `EchoShadeStyle`), because a miss is one opening.
- **A string waits 60 frames for its next step** (`AIInputSource.StyleStepMaxWait`) and is dropped after that. A plan whose first move is longer needs a second rule for its second half, as Utsushi's rehearsal has.
- **Close-range attacks stay the shared AI's.** `AbilityDef.inside` is asked before the style (`FightInside`), so a style needs no rule for them, only one that brings him there.

### The roads

Every road style has a file of its own now: `EchoShadeStyle.cs`, `EchoFlickerStyle.cs`, `EchoMimicStyle.cs`, `EchoWardStyle.cs`, `EchoHuskStyle.cs` and `EchoRunnerStyle.cs`. `ActTwoRoadStyles.cs` keeps the table by chapter and the shared reads (`Spent`, `Habit`, `Withdrawing`, `Jumping`, `Throwable`).

| Foe | Its plan | Every rule |
| --- | --- | --- |
| Hollow Ward | Kage stays at the point of the staff. It answers what fails, throws out whoever gets past the point, opens a held guard from its other side, and does not chase | [hollow_ward.md](../act2-sprite-moves/hollow_ward.md) |
| Hollow Mimic | The length of a throw. A real knife first, then the empty hand of the same throw | [hollow_mimic.md](../act2-sprite-moves/hollow_mimic.md) |
| Hollow Shade | He moves first. It knows the blow he repeats, baits the one he has not thrown, and adds a beat to a string that seems over | [hollow_shade.md](../act2-sprite-moves/hollow_shade.md) |
| Hollow Flicker | A whole plan each time: the way in, the cut, the way out. Never the same one twice running | [hollow_flicker.md](../act2-sprite-moves/hollow_flicker.md) |
| Hollow Husk | Light blows don't stop it. It takes hold of a guard and breaks the deck under a retreat | [hollow_husk.md](../act2-sprite-moves/hollow_husk.md) |

The Shade, the Flicker and the Husk also stand on Act I's roads, where nothing may change. Two patterns keep it so:

- **A move only the style can start.** Vacant Step (`echoFlickerThrough`), Grave Clutch (`husk.clutch`) and Grave Tremor (`husk.tremor`) are abilities on the character with `when = (_, _) => false`. The shared AI drops such an ability before it rolls anything, so a fight without the style falls on the same dice, and a style's rule does not ask `when`.
- **Effects that the style hangs on its own fighter.** The first time it is asked for a plan it attaches them (`EchoShadeLight.Attach`, `Vfx.EchoFlickerFollow`, `EchoHuskBout`), and on every frame they look again whether that style is still in charge (`AIInputSource.Of(fighter)?.Style`). `CombatLook` could not do it, because it goes by the character's id alone.

What the roads taught: a delayed read comes too late for a habit. The Shade, the Flicker, the Mimic and the Ward know a blow Kage keeps throwing, and while it is on its way they say so by turning `UsesDelayedReads` off (`UsesDelayedReads => !Anticipates`). Then the read is made on the frame the blow starts. Every other blow is still read late.

### Known, and left

- A foe of Act II who is engaged but does not have the turn stands still: `AIInputSource.Poll` returns before any style is asked. Act I's foes prowl there since 2026-12-24. The shared AI was out of bounds.
- `copyWait`, `echoWait` and `echoSpeed` of `boss.json` are read by nothing any more.
- The project's tests ran on these styles for the first time on 2026-12-29, and nobody has played them ([the commands](../act2-character-design.md#what-was-tested)). Four reviewers read the code and its authors repaired what they found, and `SubBossMoveSetTests.Report_EachPhase` prints how often each move comes up.
