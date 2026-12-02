using System.Collections.Generic;

namespace Kage.Rules
{
    /// <summary>Percentage bonuses carried by one equipped helmet. A hairstyle has the default, all-zero value.</summary>
    public readonly struct HelmetBenefits
    {
        public readonly int Health, Damage, Speed, Rage;
        public readonly float RegenPerSecond, DecayPerSecond;
        public const int DecaySeconds = 4;

        public HelmetBenefits(int hp = 0, int damage = 0, int speed = 0, int rage = 0, float regen = 0, float decay = 0)
        {
            Health = hp;
            Damage = damage;
            Speed = speed;
            Rage = rage;
            RegenPerSecond = regen;
            DecayPerSecond = decay;
        }

        public void AddTo(Dictionary<string, double> perks)
        {
            void Add(string key, int percent)
            {
                if (percent == 0) return;
                perks.TryGetValue(key, out double armorBonus);
                perks[key] = armorBonus + percent / 100.0;
            }
            Add("dmg", Damage);
            Add("speed", Speed);
            Add("rage", Rage);
        }

        public string StatLine()
        {
            var stats = new List<string>();
            if (Health > 0) stats.Add($"+{Health}% max HP");
            if (Damage > 0) stats.Add($"+{Damage}% damage");
            if (Speed > 0) stats.Add($"+{Speed}% movement speed");
            if (Rage > 0) stats.Add($"+{Rage}% Rage gain");
            return string.Join("    /    ", stats);
        }
    }
}
