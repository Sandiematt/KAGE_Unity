using UnityEngine;
using static UnityEngine.Mathf;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("InkDuel.Tests")]

namespace InkDuel
{
    internal enum Move
    {
        Ready, Stride, Jump, Guard, Roll, Cut, ReturnCut, RisingCut, AirSpin,
        Rush, Hammer, Vault, Recoil, Down
    }

    internal struct Command
    {
        public float Axis;
        public bool Attack, Block, Dodge, Jump, Walk;
    }

    internal sealed class Fighter
    {
        public readonly bool Boss;
        public readonly int MaxLife;
        public int Life, Face;
        public float X, Y, Speed, Lift, Frame, Gait, Run, Flash, Flinch, Landing, DelayedLife;
        public readonly Skeleton Rig = new();
        public float Cycle => Boss ? 212 : Lerp(118,204,Run);
        public float Stance => Boss ? .56f : Lerp(.56f,.36f,Run);
        public Move Move;
        public bool Connected;
        public bool Airborne => Y > 0;
        public bool Phased => Move == Move.Roll && Frame >= 1 && Frame < 13;
        public bool Gone => Move == Move.Vault && Frame >= 101 && Frame < 162;
        public bool Free => Move == Move.Ready || Move == Move.Stride || Move == Move.Jump || Move == Move.Guard;
        public bool Cutting => Move >= Move.Cut && Move <= Move.AirSpin;

        public Fighter(bool boss)
        {
            Boss = boss;
            Face = boss ? -1 : 1;
            X = boss ? 225 : -235;
            Life = MaxLife = boss ? 380 : 100;
            DelayedLife = MaxLife;
        }

        public void Enter(Move move)
        {
            Move = move;
            Frame = 0;
            Connected = false;
        }

        public void Advance()
        {
            Frame += Duel.Step;
            Flash = Max(0, Flash - Duel.Step);
            Flinch = Max(0, Flinch - Duel.Step);
            Landing = Max(0, Landing - Duel.Step);
            if (Flash == 0) DelayedLife = MoveTowards(DelayedLife, Life, Duel.Step * MaxLife / 65);
        }
    }

    // Positions are in source pixels. All move timings count 30 fps exposure frames.
    internal sealed class Duel
    {
        public const float Step = .25f; // 120 Hz collision and input resolution
        public const float Limit = 625;
        public readonly Fighter Hero = new(false), Oni = new(true);
        public float Clock, Freeze, Shake, SparkAge = 100, SparkSize, Mark, ComboAge, EndAge;
        public readonly Vector3[] Coins = new Vector3[5];
        public Vector2 Contact;
        public int Combo, SparkFace;
        public bool Started, Defended, Perfect;
        public bool Over => Hero.Life <= 0 || Oni.Life <= 0;
        float attack, dodge, jump, rollWait, strikeWait = 30, rollFace, takeoffX;
        int pattern, stagger;
        bool staggered;

        public Duel() => PoseFighters();

        void PoseFighters()
        {
            Hero.Rig.Solve(Hero, Clock);
            Oni.Rig.Solve(Oni, Clock);
        }

        public void Buffer(Command c)
        {
            if (c.Dodge) dodge = 6;
            if (c.Jump) jump = 5;
            if (c.Attack) attack = 7;
            Started |= c.Dodge || c.Attack || c.Jump || c.Block || Abs(c.Axis) > .1f;
        }

        public void Tick(Command input)
        {
            if (Freeze > 0)
            {
                Freeze -= Step;
                Shake *= .95f;
                return;
            }
            Clock += Step;
            Shake *= .92f;
            SparkAge += Step;
            Hero.Advance();
            Oni.Advance();
            if (Over)
            {
                EndAge += Step;
                if (Oni.Move == Move.Down) Oni.Y = MoveTowards(Oni.Y, 0, 17 * Step);
                else if (Oni.Move != Move.Ready && Oni.Frame >= 12) Oni.Enter(Move.Ready);
                if (Hero.Move != Move.Down && Hero.Move != Move.Ready && Hero.Frame >= Duration(Hero.Move)) Hero.Enter(Move.Ready);
                Gravity(Hero);
                PoseFighters();
                return;
            }
            if (!Started) { PoseFighters(); return; }
            ComboAge += Step;
            if (ComboAge > 36) Combo = 0;

            Player(input);
            Opponent();
            Hero.X = Clamp(Hero.X, -Limit, Limit);
            Oni.X = Clamp(Oni.X, -Limit, Limit);
            Separate();
            PoseFighters();
            if (Hero.Cutting) BladeContact();
            if (!Over) BossContact();
            attack -= Step;
            dodge -= Step;
            jump -= Step;
            rollWait -= Step;
        }

        static void Face(Fighter a, Fighter b)
        {
            if (Abs(b.X - a.X) > 1) a.Face = b.X > a.X ? 1 : -1;
        }

        static void Gravity(Fighter f)
        {
            if (!f.Airborne && f.Lift <= 0) return;
            f.Lift -= 1.28f * Step;
            f.Y += f.Lift * Step;
            if (f.Y > 0) return;
            f.Y = f.Lift = 0;
            f.Landing = 5;
        }

        static float Duration(Move m) => m switch
        {
            Move.Cut => 13, Move.ReturnCut => 15, Move.RisingCut => 22, Move.AirSpin => 18,
            Move.Recoil => 14, Move.Roll => 16, _ => 0
        };

        void Player(Command c)
        {
            Fighter h = Hero;
            float t = h.Frame;
            if (!h.Free && t >= Duration(h.Move)) h.Enter(h.Airborne ? Move.Jump : Move.Ready);
            bool cancel = h.Cutting && t >= (h.Move == Move.RisingCut ? 10 : 7);
            if (h.Free && !Oni.Gone) Face(h, Oni);
            if ((h.Free || cancel) && dodge > 0 && rollWait <= 0 && !h.Airborne)
            {
                rollFace = Abs(c.Axis) > .1f ? Sign(c.Axis) : -h.Face;
                h.Face = (int)rollFace;
                h.Enter(Move.Roll);
                h.Speed = dodge = attack = 0;
                rollWait = 24;
            }
            else if (h.Free && jump > 0 && !h.Airborne)
            {
                jump = 0;
                h.Lift = 26;
                h.Enter(Move.Jump);
            }
            else if ((h.Free || cancel) && c.Block && !h.Airborne)
            {
                if (h.Move != Move.Guard) h.Enter(Move.Guard);
            }
            else if (attack > 0 && (h.Free || (cancel && t >= 8 && (h.Move == Move.Cut || h.Move == Move.ReturnCut))))
            {
                Face(h, Oni);
                Move cut = h.Airborne ? Move.AirSpin : h.Move == Move.Cut ? Move.ReturnCut :
                    h.Move == Move.ReturnCut ? Move.RisingCut : Move.Cut;
                h.Enter(cut);
                attack = h.Speed = 0;
            }
            else if (h.Free)
            {
                Move next = h.Airborne ? Move.Jump : Abs(c.Axis) > .1f ? Move.Stride : Move.Ready;
                if (next != h.Move) h.Enter(next);
            }

            t = h.Frame;
            if (h.Move == Move.Stride) h.Face = c.Axis < 0 ? -1 : 1;
            if (h.Move == Move.Roll)
                h.Speed = rollFace * (5 + 25 * Sin(PI * t / 16));
            else if (h.Cutting)
            {
                float launch = h.Move == Move.RisingCut ? 6 : 3;
                float drift = h.Move == Move.AirSpin ? 7 : 0;
                float drive = Sin(PI * Clamp01((t-launch+.5f)/4));
                h.Speed = h.Face * (drift + 14*drive);
                if (h.Move == Move.AirSpin && Abs(h.X - Oni.X) < 118) h.Speed = 0;
                if (h.Move == Move.AirSpin && t < 9) h.Lift = Max(h.Lift, .5f);
            }
            else if (h.Move == Move.Recoil)
                h.Speed = MoveTowards(h.Speed, 0, Step * 1.5f);
            else
                h.Speed = MoveTowards(h.Speed, h.Move == Move.Guard ? 0 : c.Axis * (c.Walk ? 4.4f : 13.8f), Step * 4.2f);
            h.X += h.Speed * Step;

            Gravity(h);
        }

        void Opponent()
        {
            Fighter b = Oni;
            float t = b.Frame;
            float gap = Abs(b.X - Hero.X);
            if (b.Free)
            {
                Face(b, Hero);
                strikeWait -= Step;
                bool vault = pattern % 4 == 2;
                bool closing = gap > (vault ? 430 : 242);
                if (strikeWait <= 0 && (gap < 265 || vault || (pattern % 2 == 0 && gap < 690) || strikeWait < -22))
                {
                    b.Enter(vault ? Move.Vault : gap > 265 || pattern % 4 == 0 ? Move.Rush : Move.Hammer);
                    takeoffX = b.X;
                    staggered = false;
                    pattern++;
                    return;
                }
                Move move = closing ? Move.Stride : Move.Ready;
                if (b.Move != move) b.Enter(move);
                if (closing)
                {
                    float step = Step * 5.7f;
                    b.X += b.Face * step;

                }
                return;
            }

            switch (b.Move)
            {
                case Move.Rush:
                    if (t >= 18 && t < 30)
                        b.X += b.Face * Step * (26 + 48 * Sin(PI * (t - 18) / 12));
                    if (t >= 48) Recover();
                    break;
                case Move.Hammer:
                    if (t < 11) Face(b, Hero);
                    if (t >= 19 && t < 24) b.X += Step * b.Face * 12;
                    if (t == 24) Shake = 7;
                    if (t >= 46) Recover();
                    break;
                case Move.Vault:
                    // Frame 739 is the low coil. Plant at 770, tuck at 800, re-entry at 901.
                    if (t < 52) b.X = takeoffX + 205 * b.Face * SmoothStep(0, 1, (t - 29) / 21);
                    if (t >= 37 && t < 90)
                        b.Y = 277 * SmoothStep(0, 1, (t - 37) / 24) + 4 * Sin(t * .29f);
                    if (t >= 90 && t < 162) b.Y = Min(900,277 + (t - 90) * 51);
                    if (t >= 108 && t < 120) Mark = Clamp(Hero.X, -Limit, Limit);
                    if (t >= 121 && t < 162) b.X = Mark;
                    if (t >= 162 && t < 172) b.Y = 630 * (172 - t) / 10;
                    if (t >= 172)
                    {
                        b.Y = 0;
                        if (t == 172) Shake = 14;
                        if (t >= 201) Recover();
                    }
                    break;
                case Move.Recoil:
                    b.X -= b.Face * Step * Max(0, 6 - t);
                    if (t >= 18) Recover();
                    break;
            }
        }

        void Recover()
        {
            Oni.Enter(Move.Ready);
            strikeWait = Oni.Life < Oni.MaxLife * .45f ? 11 : 22;
        }

        void Separate()
        {
            if (Hero.Move == Move.Roll || Hero.Airborne || Oni.Airborne || Oni.Gone ||
                (Oni.Move == Move.Rush && Oni.Frame >= 17 && Oni.Frame < 31)) return;
            float delta = Hero.X - Oni.X;
            if (Abs(delta) >= 103) return;
            float dir = Abs(delta) > 1 ? Sign(delta) : -Hero.Face;
            Hero.X = Clamp(Oni.X + 103 * dir, -Limit, Limit);
            Oni.X = Hero.X - 103 * dir;
        }

        void BladeContact()
        {
            Fighter h = Hero, b = Oni;
            bool heavy = h.Move == Move.RisingCut;
            bool spin = h.Move == Move.AirSpin;
            float start = heavy ? 7 : 4;
            float gap = (b.X - h.X) * h.Face;
            if (h.Connected || b.Gone || h.Frame < start || h.Frame > start + (spin ? 7 : 3)) return;
            if (!spin && gap < -35) return;
            if (!h.Rig.Touches(b.Rig, 55, out Vector2 point)) return;
            h.Connected = true;
            b.Life = Max(0, b.Life - (heavy ? 26 : spin ? 17 : 12));
            b.Flash = 4;
            b.Flinch = 8;
            Combo++;
            Coins[Combo % Coins.Length] = new Vector3(b.X, Max(b.Y+110,h.Y+99), Clock);
            ComboAge = 0;
            stagger += heavy ? 2 : 1;
            if (!staggered && stagger >= 4 && b.Free)
            {
                b.Enter(Move.Recoil);
                staggered = true;
                stagger = 0;
            }
            if (b.Life == 0) b.Enter(Move.Down);
            Impact(point,
                h.Face, heavy || spin, false, false);
        }

        void BossContact()
        {
            Fighter b = Oni, h = Hero;
            if (b.Connected || h.Phased) return;
            float t = b.Frame, d = (h.X - b.X) * b.Face;
            bool rush = b.Move == Move.Rush && t >= 18 && t < 30 && d > -60 && d < 162 && h.Y < 137;
            Vector2 point = new(h.X - b.Face * 28, h.Y + 94);
            bool hammer = b.Move == Move.Hammer && t >= 22 && t <= 26 && d > -35 &&
                b.Rig.Touches(h.Rig, 42, out point);
            bool slam = b.Move == Move.Vault && t >= 172 && t < 179 && Abs(d) < 207 && h.Y < 270;
            if (!rush && !hammer && !slam) return;
            b.Connected = true;
            bool guard = h.Move == Move.Guard;
            bool parry = guard && h.Frame <= 4;
            int dir = h.X >= b.X ? 1 : -1;
            if (parry)
            {
                b.Enter(Move.Recoil);
                staggered = true;
                b.Flinch = 10;
            }
            else
            {
                int damage = slam ? 29 : hammer ? 21 : 16;
                h.Life = Max(0, h.Life - (guard ? 3 : damage));
                h.Flinch = 7;
                h.Speed = dir * (guard ? 11 : 19);
                if (!guard)
                {
                    h.Flash = 4;
                    h.Lift = 6;
                    Combo = 0;
                    h.Enter(h.Life == 0 ? Move.Down : Move.Recoil);
                }
            }
            Impact(point, dir, !rush, guard, parry);
        }

        void Impact(Vector2 point, int face, bool heavy, bool guarded, bool parried)
        {
            Contact = point;
            SparkFace = face;
            SparkAge = 0;
            SparkSize = heavy ? 1.3f : 1;
            Defended = guarded;
            Perfect = parried;
            Freeze = heavy || parried ? 4.25f : 2.75f;
            Shake = heavy ? 9 : 5;
        }
    }
}
