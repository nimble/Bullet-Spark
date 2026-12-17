using System;
using BulletSpark;

// Dependency-free checks of the same simulation class used by the Unity scene.
static class RunStateTests
{
    static void Check(bool condition, string rule)
    {
        if (!condition) throw new InvalidOperationException(rule);
    }

    static RunState Start()
    {
        var state = new RunState();
        state.Reset();
        Check(!state.Over && state.Remaining == 90 && state.Progress == 0, "90-second round");
        return state;
    }

    static void Clock()
    {
        var s = Start();
        s.Step(0);
        s.Step(-1);
        Check(s.Remaining == 90, "no progress on zero or negative steps");
        s.Step(45);
        Check(s.Progress == .5f && s.Pulse(), "midpoint pulse");
        s.Step(60);
        Check(s.Over && s.Remaining == 0 && s.Progress == 1, "clamp timer on overshoot");
        Check(s.Hit(true) == 0 && !s.Pulse() && !s.Disrupt(), "reject actions after timeout");
    }

    static void Energy()
    {
        var s = Start();
        Check(s.Pulse() && !s.Pulse() && s.Charge == 92, "pulse cooldown");
        for (int i = 1; i < 12; i++)
        {
            s.Step(.13f);
            Check(s.Pulse(), "valid pulse " + (i + 1));
        }
        Check(s.Depleted && s.Shots == 12 && s.Charge == 4, "depletion");
        s.Step(.5f);
        Check(s.Charge == 4 && !s.Pulse(), "recharge delay");
        s.Step(.5f);
        Check(s.Charge > 8 && s.Charge < 64 && !s.Pulse(), "depletion lockout");
        s.Step(.8f);
        Check(!s.Depleted && s.Pulse(), "resume above recovery threshold");
        s.Step(3);
        Check(s.Charge == 100, "cap charge");
    }

    static void Scoring()
    {
        var s = Start();
        Check(s.Hit(true) == 0 && s.Hits == 0, "no score without pulse");
        Check(s.Pulse() && s.Hit(false) == 0 && s.Hits == 1, "non-breaking contact");
        for (int i = 1; i <= 6; i++)
        {
            s.Step(.2f);
            Check(s.Pulse() && s.Hit(true) == 100 * Math.Min(i, 5), "chain gain " + i);
            Check(s.Hit(true) == 0, "no surplus hit");
        }
        Check(s.Chain == 5 && s.Score == 2000 && s.Breaks == 6, "chain and score cap");
        s.Step(4);
        Check(s.Chain == 0 && s.ChainTime == 0, "expire after four seconds");
        Check(s.Pulse() && s.Hit(true) == 100, "restart chain");
    }

    static void ShieldAndReplay()
    {
        var s = Start();
        Check(s.Disrupt() && !s.Disrupt() && s.Shield == 80, "disruption grace period");
        s.Step(4);
        Check(s.Shield == 80, "shield delay");
        s.Step(1);
        Check(s.Shield == 88, "shield recovery");
        s.Step(4);
        Check(s.Shield == 100, "cap shield");
        for (int i = 0; i < 5; i++)
        {
            s.Step(.75f);
            Check(s.Disrupt(), "disruption " + (i + 1));
        }
        var remaining = s.Remaining;
        s.Step(10);
        Check(s.Over && s.Shield == 0 && s.Remaining == remaining && !s.Pulse(), "shield failure");
        s.Reset();
        Check(s.Pulse() && s.Hit(true) == 100 && s.Disrupt(), "fresh round accepts actions");
        s.Reset();
        Check(s.Charge == 100 && s.Shield == 100 && !s.Depleted && !s.Over, "clear damage");
        Check(s.Shots == 0 && s.Hits == 0 && s.Breaks == 0 && s.Score == 0 && s.Chain == 0, "clear stats");
        Check(s.Pulse() && s.Disrupt(), "clear cooldowns");
    }

    public static void Main()
    {
        Clock();
        Energy();
        Scoring();
        ShieldAndReplay();
        Console.WriteLine("Bullet Spark: clock, energy, scoring, shield and replay checks passed.");
    }
}
