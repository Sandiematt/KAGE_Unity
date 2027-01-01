"""The pace of a heavy weapon, for the blows of a clip table that were written for a quick one (docs/act3-weapon-overhaul.md, "Pacing"): Ryujin's, and the sun's of Nisshoku."""


def hauled(spec, at, ground):
    """A blow of the table below at the pace of a great polearm: its exposures taken anew at the places `at` of its own list, .93 and 1 being the coil and the same coil a little further on. ground is given anew, because he stands
    while he draws back and steps in with the blow."""
    n = len(spec['frames'])

    def take(v):
        if isinstance(v,dict): return {k:take(x) for k,x in v.items()}
        if isinstance(v,tuple): return tuple(take(x) for x in v)
        if not isinstance(v,list) or len(v)!=n: return v
        if any(isinstance(x,(str,type(None))) for x in v): return [v[int(p)] for p in at]
        between = [round(v[int(p)]+(v[min(n-1,int(p)+1)]-v[int(p)])*(p-int(p)),2) for p in at]
        return [int(x) if x==int(x) else x for x in between]        # a clip begins and ends on a whole source frame
    own = {k:take(v) for k,v in spec.items() if k not in ('source','strikes','cancel','blend','moves','limb','ground')}
    near = lambda p: min(range(len(at)),key=lambda i:abs(at[i]-p))
    return {**spec,**own,'ground':ground,'strikes':[near(p) for p in spec['strikes']],'cancel':near(spec['cancel']),'blend':[i for i,p in enumerate(at[:-1]) if int(p) in spec.get('blend',())]}


# Of a blow with two exposures of windup and contact on the third: lifted, drawn back, held there, sent; in the foe, still in him, drawn out, home
SIX = [0,.5,.93,1,2,3,3.3,3.65,4,5]
SEVEN = [0,.5,.93,1,2,3,3.5,4,5,6]
