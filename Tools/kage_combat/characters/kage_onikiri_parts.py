"""Onikiri, the oni cleaver, in Kage's hands."""
from characters.kage_weapons_parts import KageWeaponCostume
from parts import cleaver


class Onikiri(KageWeaponCostume):
    HANDS = 'both'
    METAL = dict(guard=(107,98,88), steel=(163,168,176), grip=(90,42,38), edgelit=(242,240,236), redline=(255,106,60),
                 steeldark=(96,92,94), lit=(196,200,206))
    UNLIT = ('redline',)
