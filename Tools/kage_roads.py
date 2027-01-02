"""Reads Act III and IV roads out of the stage table and checks them (SAN-356), without opening Unity.

  py Tools/kage_roads.py              the roads, their arenas, how long a wave takes, and what is wrong; the exit code is 1 when something is
  py Tools/kage_roads.py --waves      every wave by itself as well

The table is not parsed: Kage.Rules is compiled with Unity's compiler (kage_compile.py) and asked by a small program, so these are the roads the game gets. The sprite
sizes, healths, foes' ways about ledges and the numbers of a jump and a climb are read out of the sources that hold them. What only the running game can say (whether a
fight is fair, whether a foe finds his way) is not in here.
"""
import json, re, subprocess, sys, tempfile
from itertools import combinations
from pathlib import Path
import kage_compile as kc

ROOT = Path(__file__).resolve().parents[1]
CODE = ROOT/'Assets/Kage/Scripts'
PX = 115.0
GUARD = 'order_guard'
# Which road is about whom, and which of two roads before one sub-boss is the one of numbers (the brief of SAN-356).
ABOUT = ['order_mirror','order_stalker','order_halberdier','order_lamp','order_powder','order_dancer','order_breaker','order_mute']
PAIRS = [(1,2),(4,5),(7,8)]             # (numbers, climbing)
ECHOES = {'hollow_'+x:'order_'+x for x in ('stalker','dancer','halberdier','mute','breaker')}
HOLLOW = [
    'shade husk', 'stalker flicker ward', 'mimic ward shade', 'dancer flicker mimic',
    'halberdier ward husk', 'mute mimic husk', 'breaker shade husk flicker ward mimic',
    'ward shade husk flicker mimic stalker dancer halberdier mute breaker',
]
JUMP = 215/PX                           # what Kage is asked to jump: his best is 2.04 m
WIDEST = 5.15                           # half the height of the picture in dev.crossing, the furthest back the camera has been tried
# Seconds a wave took on Act I's four roads, mean, in the full run of 2026-12-30 (ADR-0010). What the reckoning is measured by.
MEASURED = {'act1.stretch1': 59.7, 'act1.stretch2': 55.7, 'act1.stretch3': 56.3, 'act1.stretch4': 58.8}

PROGRAM = r'''
using System; using System.Linq; using System.Text.Json; using System.Collections.Generic; using Kage.Rules;
static class P
{
    // The gear of the ADR's report: every coin into the weapon he holds, each stage a B-rated first clear. At the merchant's he buys the dearest he can pay, or nothing.
    static List<object> Gear(bool buys)
    {
        var save = GameRules.DefaultSave(false);
        var list = new List<object>();
        foreach (var st in GameRules.Chapters.SelectMany(c => c.Stages))
        {
            if (st.ComingSoon) continue;
            if (GameRules.PhaseAt(st.Id) == WeaponPhase.Second && buys && GameRules.EquippedWeapon(save, WeaponPhase.Second) == null)
                foreach (var id in GameRules.SecondPhaseWeapons.OrderByDescending(w => GameRules.WeaponPrices[w]))
                    if (GameRules.BuyItem(save, GearKind.Weapons, id)) { GameRules.EquipItem(save, GearKind.Weapons, id, st.Id); break; }
            string held = GameRules.HeldWeapon(save, st.Id);
            while (GameRules.Owns(save, GearKind.Weapons, held) && GameRules.UpgradeItem(save, GearKind.Weapons, held)) { }
            var c = GameRules.PlayerCombatStats(save, st.Id);
            list.Add(new { stage = st.Id, weapon = held, coins = save.coins, level = save.level, mul = c.DamageMul * c.WeaponDmg });
            GameRules.CompleteStage(save, st.Id, new FightResult { win = true, hpLeft = 0.8, time = 40, maxCombo = 4 });
        }
        return list;
    }

    static object Road(CampaignStage st)
    {
        var d = StretchData.FromStage(st.Id);
        return new
        {
            id = st.Id, name = st.Name, enemy = st.Enemy, swap = st.Road.SwapAfterGate, length = d.Length, start = d.Start,
            fights = d.Encounters.Select((e, i) => new
            {
                x = e.X, gate = e.Gate, left = d.ArenaLeft(i), waves = e.Waves, most = e.Arena.MostThings,
                ledges = e.Arena.Ledges.Select(l => new { id = l.Id, a = l.From, b = l.To, top = l.Top }),
                climbs = e.Arena.Climbs.Select(c => new { x = c.X, foot = c.Foot, onto = c.Onto.Id }),
                things = e.Arena.Things.Select(t => new { x = t.X, kinds = t.Kinds, on = t.On?.Id }),
            }),
        };
    }

    static void Main()
    {
        var roads = GameRules.Chapters.SelectMany(c => c.Stages).Where(s => s.Road != null && !s.ComingSoon).ToArray();
        var foes = roads.SelectMany(s => s.Road.Encounters.SelectMany(e => e.Waves).SelectMany(w => w).Select(f => (s.Chapter, f))).Distinct();
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.Write(JsonSerializer.Serialize(new
        {
            roads = roads.Select(Road),
            foes = foes.Select(p => new { id = p.f, hp = JsTables.Enemy(p.f)?.Hp ?? 0, def = JsTables.Enemy(p.f)?.Def ?? 0 }),
            weapons = GameRules.SecondPhaseWeapons, bought = Gear(true), bare = Gear(false),
        }));
    }
}
'''


def table():
    """The stage table as the game reads it."""
    with tempfile.TemporaryDirectory() as tmp:
        out = Path(tmp)
        kc.KEPT.mkdir(exist_ok=True)
        _, code, said = kc.build('Kage.Rules',kc.responses()['Kage.Rules'],out)
        if code:
            sys.exit('Kage.Rules does not compile:\n'+'\n'.join(l for l in said.splitlines() if 'error' in l))
        sdk = kc.DATA/'DotNetSdk'
        pack = sorted((sdk/'packs/Microsoft.NETCore.App.Ref').glob('*/ref/net*'))[-1]
        version = sorted((sdk/'shared/Microsoft.NETCore.App').iterdir())[-1].name
        (out/'P.cs').write_text(PROGRAM,encoding='utf-8')
        refs = [f'-r:{d}' for d in pack.glob('*.dll')]
        run = subprocess.run([sdk/'dotnet.exe',next(sdk.glob('sdk/*/Roslyn/bincore/csc.dll')),'/noconfig','-nologo','-nostdlib','-langversion:latest',f'-out:{out/"P.dll"}',f'-r:{out/"Kage.Rules.dll"}',
                              *refs,str(out/'P.cs')],capture_output=True,text=True,encoding='utf-8',errors='replace')
        if run.returncode:
            sys.exit(run.stdout+run.stderr)
        (out/'P.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net'+'.'.join(version.split('.')[:2]),'framework':{'name':'Microsoft.NETCore.App','version':version}}}))
        run = subprocess.run([sdk/'dotnet.exe',out/'P.dll'],capture_output=True,text=True,encoding='utf-8',errors='replace')
        if run.returncode:
            sys.exit('the table throws:\n'+run.stderr)
        return json.loads(run.stdout)


def source(name):
    return next(CODE.rglob(name)).read_text(encoding='utf-8-sig')


def number(text, name):
    return float(re.search(rf'\b{name}\s*=\s*([\d.]+)f?\b',text)[1])


class Game:
    """The numbers that stand in the game's sources."""
    def __init__(self):
        ways, floors, camera, session = source('ArenaWays.cs'), source('Fighter.Floors.cs'), source('CameraRig.cs'), source('StretchSession.cs')
        self.jumps, self.leaps, self.leaps_down, self.inset = (number(ways,n) for n in ('JumpsUp','LeapsOver','LeapsDown','Inset'))
        self.holds, self.leaves = number(floors,'TakesHoldAbove'), number(floors,'LeavesTopBelow')
        self.margin, self.back = number(session,'CameraMargin'), number(camera,'PullBack')
        roster, self.size = source('SpriteRoster.cs'), {}
        own = roster[roster.index('OwnSizeMiB = new()'):roster.index('NewWeaponMiB =')]
        names = {'KageCharacter.Id':'kage','KageBare':'kage_bare','KageClimb':'kage_climb'}
        for key,desk,mobile in re.findall(r'\[([^\]]+)\] = \((\d+), (\d+)\)',own):
            self.size[names.get(key,key.strip('"'))] = (int(desk),int(mobile))
        new = re.search(r'NewWeaponMiB = \((\d+), (\d+)\), NewWeaponLoanMiB = \((\d+), (\d+)\)',roster)
        self.weapon = (int(new[1])+int(new[3]),int(new[2])+int(new[4]))
        loan = re.search(r'\[KageBare\] = \((\d+), (\d+)\)',roster[roster.index('BorrowedFromKageMiB ='):])
        self.hands = tuple(self.size['kage_bare'][k]+int(loan[k+1]) for k in (0,1))
        budget = re.search(r'Constrained \? (\d+)L : (\d+)L',source('PlatformQuality.cs'))
        self.budget = (int(budget[2]),int(budget[1]))
        health = json.loads((ROOT/'Assets/Kage/Resources/Tuning/health.json').read_text(encoding='utf-8-sig'))
        self.scale, self.mul = health['healthScale'], {m['id']:m['mul'] for m in health['multipliers']}
        self.way, self.defence = {}, {}
        for file in (CODE/'Character/Roster').glob('Order*.cs'):
            text = file.read_text(encoding='utf-8-sig')
            if who := re.search(r'const string Id = "(\w+)"',text):
                way, less = re.search(r'ledgeWay = LedgeWay\.(\w+)',text), re.search(r'd\.defense = ([\d.]+)f',text)
                self.way[who[1]] = way[1] if way else 'Knocks'
                if less: self.defence[who[1]] = float(less[1])


# How high over the floor a Kage may stand for these to get at him from below, in metres: docs/act3-sprite-moves/order_halberdier.md and order_breaker.md.
HOOKS, CHOPS = 3.33, 4.19


def steps(g, f, jump):
    """The ways between an arena's floors, as ArenaWays.cs finds them: (from, to, kind). None is the road's floor."""
    ledges, found = f['ledges'], []
    top = lambda l: l['top'] if l else 0.0
    for to in ledges:
        for a in [None]+[l for l in ledges if l is not to]:
            up = top(to)-top(a)
            if up>jump: continue
            left, right = (to['a'],to['b']) if a is None else (max(a['a'],to['a']),min(a['b'],to['b']))
            if right>left:
                if up>=.1: found.append((a,to,'jump'))
            elif left-right<=g.leaps and up>=-g.leaps_down:
                found.append((a,to,'leap'))
    for c in f['climbs']:
        onto = next(l for l in ledges if l['id']==c['onto'])
        for a in [None]+[l for l in ledges if l is not onto and l['a']-.1<=c['x']<=l['b']+.1]:
            if c['foot']-g.holds<=top(a)<=onto['top']-g.leaves: found.append((a,onto,'climb'))
    return found


def reached(ways, climbs):
    """The ids of the ledges somebody gets to from the road's floor. Down is always a way: every ledge can be dropped through."""
    have, grown = {None}, True
    while grown:
        more = {to['id'] for a,to,kind in ways if (a['id'] if a else None) in have and (climbs or kind!='climb')}-have
        have, grown = have|more, bool(more)
    return have-{None}


def check_arena(g, f, who, name, bad, notes):
    left, gate, ledges = f['left'], f['gate'], f['ledges']
    kage, foe = steps(g,f,JUMP), steps(g,f,g.jumps)
    up, after, without = reached(kage,True), reached(foe,True), reached(foe,False)
    for l in ledges:
        at = f"{name} '{l['id']}'"
        if l['id'] not in up: bad.append(f'{at}: Kage finds no way up')
        if l['id'] not in after: bad.append(f'{at}: no foe ever gets up there')
        if l['a']<left or l['b']>gate: bad.append(f'{at}: is outside its gates')
        if gate-l['b']<100/PX-1e-6: bad.append(f'{at}: is over the gate')
        if l['b']-l['a']<2: bad.append(f'{at}: is too short for two')
        for other in ledges:
            if other is not l and 0<=other['top']-l['top']<1.2 and min(l['b'],other['b'])-max(l['a'],other['a'])>0: bad.append(f"{at}: lies too close under '{other['id']}'")
        for foe_id in sorted(who):
            way = g.way.get(ECHOES.get(foe_id,foe_id),'Knocks')
            direct = {'Climbs':l['id'] in after,'Hunts':l['id'] in after,'Leaps':l['id'] in without,'Throws':True,'Knocks':l['top']<=HOOKS,'Breaks':l['top']<=CHOPS}[way]
            if not direct: bad.append(f"{at}: {foe_id} ({way}) has no answer to a Kage up there until he comes up after six seconds")
    for c in f['climbs']:
        if not left<c['x']<gate: bad.append(f'{name}: a climb is outside the gates')
    for t in f['things']:
        if not left<t['x']<gate: bad.append(f'{name}: a thing lies outside the gates')
    if not f['climbs'] or not f['things']: bad.append(f'{name}: nothing to climb, or nothing to throw')
    # CameraRig.FrameArena on a 16:9 screen: the whole width, and the highest deck with somebody on it under the HUD
    high = max(l['top'] for l in ledges)+2.85
    size = .5*max((gate-left+2*g.margin)*g.back/(16/9),high/.73)
    if size>WIDEST: bad.append(f'{name}: the camera has to go back to {size:.2f}')
    ways = ', '.join(f"{l['id']} {round(l['top']*PX)} px by "+'/'.join(sorted({k+(' from '+a['id'] if a else '') for a,to,k in kage if to is l})) for l in ledges)
    notes.append(f"  {name}: {ways}; things {', '.join('|'.join(t['kinds']) for t in f['things'])}; picture {2*size:.1f} m high")


def outline(f):
    """Its ledges from the left end, and mirrored."""
    a = sorted((round((l['a']-f['left'])*PX),round((l['b']-f['left'])*PX),round(l['top']*PX)) for l in f['ledges'])
    return a, sorted((1500-r,1500-l,t) for l,r,t in a)


def check(g, data, chapter, shapes):
    bad, notes, rows, waves_out = [], [], [], []
    hollow = chapter=='act4'
    health = {f['id']:f['hp']*g.mul.get(f['id'],1)*g.scale/(1-g.defence.get(f['id'],f['def'])) for f in data['foes']}
    roads = [r for r in data['roads'] if r['id'].startswith(chapter+'.')]
    if len(roads)!=8: bad.append(f'{len(roads)} roads, not 8')
    gear, bare = ({s['stage']:s for s in data[k]} for k in ('bought','bare'))

    # what a point of damage a second is worth: Act I's measured roads, by what their waves can take
    rates = {}
    for r in data['roads']:
        if r['id'] in MEASURED:
            waves = [w for f in r['fights'] for w in f['waves']]
            rates[r['id']] = sum(health[x] for w in waves for x in w)/len(waves)/MEASURED[r['id']]/gear[r['id']]['mul']
    rate = sum(rates.values())/len(rates)
    if not hollow: print('Damage a second at x1, from Act I: '+', '.join(f'{v:.2f}' for v in rates.values())+f', mean {rate:.2f}')

    kinds_of_road = {}
    for n,r in enumerate(roads,1):
        at, fights = r['id'], r['fights']
        if at!=f'{chapter}.stretch{n}': bad.append(f'{at} out of order')
        expected = ['hollow_'+x for x in HOLLOW[n-1].split()] if hollow else ABOUT[:n]
        star = expected[0] if hollow else ABOUT[n-1]
        waves, foes = [w for f in fights for w in f['waves']], [x for f in fights for w in f['waves'] for x in w]
        small, most = [x for x in foes if (x in ECHOES if hollow else x!=GUARD)], max(map(len,waves))
        say = lambda text: bad.append(f'{at}: {text}')
        if len(fights)!=(4 if n>=5 else 3): say(f'{len(fights)} encounters')
        if not 8<=len(waves)<=10: say(f'{len(waves)} waves')
        if not 22<=len(foes)<=30: say(f'{len(foes)} foes')
        if most>4: say(f'{most} at once')
        if r['enemy']!=star: say(f"its card shows {r['enemy']}")
        arenas = [i for i,f in enumerate(fights) if f['ledges']]
        if hollow:
            if set(foes)!=set(expected): say('wrong roster: '+str(set(foes)^set(expected)))
            if len(waves)!=([8,9,9,9,10,10,10,10][n-1]): say('wrong wave count')
            if n%2 and arenas: say('not an open road')
            if n%2==0 and (not fights[-1]['ledges'] or len(arenas)!=(2 if n>=5 else 1)): say('wrong climbing layout')
            if star in ECHOES and waves[0]!=[star]: say(f'{star} must open alone')
            if len(waves[-1])!=4 or any(len(w)>=4 for w in waves[:-1]): say('the last wave must be the largest')
        else:
            if len(small)*2<len(foes): say('fewer than half are mini-bosses')
            if set(waves[0])!={star} or len(waves[0])!=(2 if star=='order_mute' else 1): say(f'{star} is not met alone first')
            for x in set(foes)-set(ABOUT[:n])-{GUARD}: say(f'{x} comes before its own road, or is none of the act')
            if n==1 and sorted(waves[1])!=sorted([star,GUARD]): say('the second wave is harder than one Mirror Guard and one Guard')
            if n==8 and set(ABOUT)-set(foes): say('not everybody is there')
            for i,w in enumerate(waves,1):
                own = [x for x in w if x!=GUARD]
                if not own: say(f'wave {i} has no mini-boss')
                if n<7 and len(set(own))>2: say(f'wave {i} has three different mini-bosses')
                if w.count('order_lamp')>1: say(f'wave {i} has two Lamp Casters')
                if w.count('order_powder')>1 and 'order_stalker' in w: say(f'wave {i} has two Powder Bearers and a Stalker')
                if w.count('order_mute') not in (0,2): say(f'wave {i}: the Twins come in twos')
            weight = lambda w: (len(w),sum(x!=GUARD for x in w))
            if any(weight(w)>=weight(waves[-1]) for w in waves[:-1]): say('the last wave is not the hardest')

            if len(arenas)!=(2 if n>=5 else 1): say(f'{len(arenas)} climbing arenas')
        for i,f in enumerate(fights):
            before = fights[i-1]['gate'] if i else r['start']
            if f['left']-before<(2.9 if i else 0): say(f'no breath of empty road before encounter {i+1}')
            if not f['left']+260/PX<=f['x']<f['gate']-2: say(f'encounter {i+1} begins too close to an end of its arena')
            if f['ledges']:
                check_arena(g,f,{x for w in f['waves'] for x in w},f'{at}.e{i+1}',bad,notes)
                shapes.append((f'{at}.e{i+1}',outline(f)))
        if r['length']-fights[-1]['gate']<3: say('no road after the last gate')
        share = sum(len(fights[i]['waves']) for i in arenas)/len(waves)
        kinds_of_road[n] = (len(foes)/len(waves),share,bool(fights[-1]['ledges']))

        def sets_of(group):
            return {ECHOES.get(x,x) for f in group for w in f['waves'] for x in w}
        sets = sets_of(fights)
        for one in sets:
            if one not in g.size: say(f'the set {one} has no size in SpriteRoster')
        swap = r['swap']
        if swap and not 0<swap<len(fights)-1: say('invalid gate for streaming')
        # Desktop keeps the whole road. Constrained builds swap after one gate, with the following encounter in both groups.
        groups = [sets_of(fights[:swap+1]),sets_of(fights[swap:])] if swap else [sets]
        real = [sum(g.size.get(s,(350,350))[0] for s in sets),max(sum(g.size.get(s,(350,350))[1] for s in group) for group in groups)]
        kage = [g.weapon[k]+(g.hands[k] if hollow else 0)+(g.size['kage_climb'][k] if arenas else 0) for k in (0,1)]
        for k,where in enumerate(('desktop','phone')):
            if real[k]+kage[k]>g.budget[k]: say(f'{real[k]+kage[k]} MiB on a {where}, more than {g.budget[k]}')
        seconds = [sum(health[x] for x in w)/rate/gear[r['id']]['mul'] for w in waves]
        mean, fists = sum(seconds)/len(seconds), sum(sum(health[x] for x in w) for w in waves)/len(waves)/rate/bare[r['id']]['mul']
        # SAN-358 cut fortress foe health after the original estimates. Its measured 54–71 s waves
        # correspond to 25–32 s of damage at the Act I rate (docs/act3-design.md). Check against that baseline.
        if not (35<=mean<=75 if hollow else 24<=mean<=35): say(f'a wave takes {mean:.0f} s')
        rows.append([at+' '+r['name'],len(fights),len(waves),len(foes),f'{100*len(small)/len(foes):.0f} %',most,len(set(foes)),f'{real[0]}+{kage[0]} / {real[1]}+{kage[1]}',
                     f"{mean:.0f} s ({min(seconds):.0f} to {max(seconds):.0f})",f"{gear[r['id']]['weapon']} x{gear[r['id']]['mul']:.2f}",f'{fists:.0f} s'])
        for i,f in enumerate(fights,1): waves_out += [f"  {at}.e{i}{' (arena)' if f['ledges'] else ''}: {' + '.join(x.partition("_")[2] for x in w)}  {sum(health[x] for x in w)/rate/gear[r['id']]['mul']:.0f} s" for w in f['waves']]
    for a,b in ([(1,2),(3,4),(5,6),(7,8)] if hollow else PAIRS):
        if a in kinds_of_road and b in kinds_of_road:
            (many,few_arenas,ends_up),(fewer,more_arenas,climbs) = kinds_of_road[a],kinds_of_road[b]
            if not (many>fewer and more_arenas>few_arenas and climbs and not ends_up): bad.append(f'stretch{a} and stretch{b} do not differ in kind')
    for (a,one),(b,two) in combinations(shapes,2):
        for shape in two:
            if len(one[0])==len(shape) and all(abs(x-y)<60 for p,q in zip(one[0],shape) for x,y in zip(p,q)): bad.append(f'{a} and {b} have the same layout'); break
    return bad, notes, rows, waves_out


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    game, data, shapes = Game(), table(), []
    bad, notes, rows, waves = check(game,data,'act3',shapes)
    for into, more in zip((bad,notes,rows,waves),check(game,data,'act4',shapes)): into.extend(more)
    head = ['road','enc.','waves','foes','mini-bosses','at once','sets','MiB desktop / phone (foes+Kage)','a wave','with','bare hands']
    for line in [head,['---']*len(head)]+rows: print('| '+' | '.join(map(str,line))+' |')
    print('\n'.join(['']+notes+(['']+waves if '--waves' in sys.argv else [])))
    print('\n'+('\n'.join(['WRONG:']+['  '+b for b in bad]) if bad else 'Nothing wrong.'))
    return bool(bad)


if __name__=='__main__':
    sys.exit(main())
