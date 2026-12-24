using System;

public static class FarmModelTests
{
    private const long Now = 1700000000000L;

    private static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException("Farm QA failed: " + name);
    }

    // No Unity runtime, clock, disk, network or test framework required.
    public static void RunAll()
    {
        Migration();
        HarvestCycle();
        ParallelPlots();
        InvalidCommands();
    }

    private static void Migration()
    {
        long ticks = DateTimeOffset.FromUnixTimeMilliseconds(Now).UtcDateTime.Ticks;
        long[] ready = { ticks - 10000, ticks, ticks + 10001 };
        var farm = new FarmState();
        Check(farm.TryMigrateLegacy(ready) == FarmError.None, "legacy import");
        FarmPlot[] p = farm.plots;
        Check(p.Length == 9, "nine plots");
        Check(p[0].cropId == "pumpkin" && p[0].readyAtMs == Now - 1, "pumpkin deadline");
        Check(p[1].cropId == "pig" && p[1].readyAtMs == Now, "pig deadline");
        Check(p[2].cropId == "fruit" && p[2].readyAtMs == Now + 2, "fruit rounds up");
        Check(ready[2] == ticks + 10001, "source preserved");
        for (int i = 3; i < 9; i++)
            Check(p[i].Status(Now) == FarmStatus.Idle && p[i].cycle == 0, "unused plot " + i);
        Check(farm.TryHarvest(1, Now, 1).Success, "collect migrated pig");
        Check(farm.TryMigrateLegacy(ready) == FarmError.AlreadyInitialized &&
              p[1].Status(Now) == FarmStatus.Idle, "no resurrection");

        var partial = new FarmState();
        Check(partial.TryMigrateLegacy(new long[] { ticks, -1 }) == FarmError.InvalidTime &&
              partial.plots[0].cycle == 0, "atomic rejection");
        Check(partial.TryMigrateLegacy(new long[] { 0, ticks }) == FarmError.None &&
              partial.plots[0].cycle == 0 && partial.plots[1].cycle == 1 &&
              partial.plots[2].cycle == 0, "zero and missing deadlines");
    }

    private static void HarvestCycle()
    {
        var farm = new FarmState();
        FarmResult seed = farm.TryPlant(0, FarmCrop.Wheat, Now, 500, 0);
        Check(seed.Success && seed.cycle == 1 && seed.readyAtMs == Now + 500, "plant");
        Check(farm.TryHarvest(0, Now + 499, 1).error == FarmError.NotMature, "too early");
        Check(farm.plots[0].Status(Now + 500) == FarmStatus.Mature, "exact deadline");
        FarmResult harvest = farm.TryHarvest(0, Now + 500, 1);
        Check(harvest.Success && harvest.cropId == "wheat" && harvest.cycle == 1, "harvest");
        Check(farm.TryHarvest(0, Now + 500, 1).error == FarmError.Empty, "duplicate harvest");
        Check(farm.plots[0].Status(Now + 500) == FarmStatus.Idle &&
              farm.plots[0].cycle == 1, "no automatic replant");
        Check(farm.TryPlant(0, "wheat", Now, 500, 0).error == FarmError.CycleMismatch, "old seed");
        Check(farm.TryPlant(0, "radish", Now + 500, 10, 1).cycle == 2, "new crop");
        Check(farm.TryHarvest(0, Now + 510, 1).error == FarmError.CycleMismatch, "stale harvest");
        Check(farm.TryHarvest(0, Now + 510, 2).cropId == "radish", "new harvest");
    }

    private static void ParallelPlots()
    {
        var farm = new FarmState();
        Check(farm.TryPlant(3, "corn", Now, 100, 0).Success, "short crop");
        Check(farm.TryPlant(8, "pumpkin", Now, 300, 0).Success, "long crop");
        Check(farm.TryHarvest(3, Now + 100, 1).Success, "first ready");
        Check(farm.plots[8].Status(Now + 100) == FarmStatus.Growing &&
              farm.TryHarvest(8, Now + 100, 1).error == FarmError.NotMature, "second still growing");
        Check(farm.TryHarvest(8, Now + 300, 1).Success, "second ready");
    }

    private static void InvalidCommands()
    {
        var farm = new FarmState();
        Check(farm.TryHarvest(9, Now, 0).error == FarmError.InvalidPlot, "bounds");
        Check(farm.TryPlant(0, "unknown", Now, 1, 0).error == FarmError.InvalidCrop, "unknown crop");
        Check(farm.TryPlant(0, "pig", Now, long.MaxValue, 0).error == FarmError.InvalidDuration,
              "deadline overflow");
        Check(farm.TryPlant(0, "pig", Now, 1, 0).Success, "rejections preserve state");
        Check(farm.TryPlant(0, "fruit", Now, 1, 1).error == FarmError.Occupied, "occupied");
    }
}