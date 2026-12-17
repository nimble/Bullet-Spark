using System;

namespace BulletSpark
{
    // All timings are simulation time: pausing, backgrounds and menus cannot drain the clock.
    public sealed class RunState
    {
        public const float Duration = 90f, ChainWindow = 4f;
        public const int MaxChain = 5;
        const float PulseCost = 8f;

        public float Remaining { get; private set; }
        public float Charge { get; private set; }
        public float Shield { get; private set; }
        public int Score { get; private set; }
        public int Chain { get; private set; }
        public int Breaks { get; private set; }
        public int Hits { get; private set; }
        public int Shots { get; private set; }
        public float ChainTime { get; private set; }
        public bool Depleted { get; private set; }
        public bool Over => Remaining <= 0 || Shield <= 0;
        public float Progress => 1f - Remaining / Duration;
        float recovery, cooldown, recharge, protection;

        public void Reset()
        {
            Remaining = Duration;
            Charge = Shield = 100;
            Score = Chain = Breaks = Hits = Shots = 0;
            recovery = cooldown = recharge = protection = ChainTime = 0;
            Depleted = false;
        }

        public void Step(float dt)
        {
            if (Over || dt <= 0) return;
            dt = Math.Min(Remaining, dt);
            Remaining = Math.Max(0, Remaining - dt);
            cooldown = Math.Max(0, cooldown - dt);
            protection = Math.Max(0, protection - dt);
            ChainTime = Math.Max(0, ChainTime - dt);
            if (ChainTime == 0) Chain = 0;
            Charge = Math.Min(100, Charge + 56f * Math.Max(0, dt - recharge));
            Shield = Math.Min(100, Shield + 8f * Math.Max(0, dt - recovery));
            recharge = Math.Max(0, recharge - dt);
            recovery = Math.Max(0, recovery - dt);
            if (Charge >= 64) Depleted = false;
        }

        public bool Pulse()
        {
            if (Over || cooldown > 0 || Depleted || Charge < PulseCost) return false;
            Charge -= PulseCost;
            Depleted = Charge < PulseCost;
            cooldown = .12f;
            recharge = Depleted ? .62f : .32f;
            Shots++;
            return true;
        }

        public int Hit(bool broken)
        {
            if (Over || Hits >= Shots) return 0;
            Hits++;
            if (!broken) return 0;
            Breaks++;
            ChainTime = ChainWindow;
            Chain = Math.Min(MaxChain, Chain + 1);
            int gained = 100 * Chain;
            Score += gained;
            return gained;
        }

        public bool Disrupt()
        {
            if (Over || protection > 0) return false;
            Shield = Math.Max(0, Shield - 20);
            recovery = 4;
            protection = .7f;
            return true;
        }
    }
}
