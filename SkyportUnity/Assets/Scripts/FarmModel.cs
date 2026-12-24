using System;

public static class FarmCrop
{
    public const string Pumpkin = "pumpkin";
    public const string Wheat = "wheat";
    public const string Corn = "corn";
    public const string Radish = "radish";
    public const string Fruit = "fruit";
    public const string Pig = "pig";

    public static bool IsKnown(string id)
    {
        return id == Pumpkin || id == Wheat || id == Corn || id == Radish ||
               id == Fruit || id == Pig;
    }
}

public enum FarmStatus { Invalid, Idle, Growing, Mature }

public enum FarmError
{
    None, InvalidPlot, InvalidState, InvalidTime, InvalidCrop, InvalidDuration,
    CycleMismatch, CycleExhausted, Occupied, Empty, NotMature, AlreadyInitialized
}

// Harvest returns the harvested crop even though the plot has already been cleared.
public readonly struct FarmResult
{
    public readonly FarmError error;
    public readonly string cropId;
    public readonly long cycle;
    public readonly long readyAtMs;
    public bool Success => error == FarmError.None;

    internal FarmResult(FarmError error, FarmPlot plot = null)
    {
        this.error = error;
        cropId = plot == null ? null : plot.cropId;
        cycle = plot == null ? 0 : plot.cycle;
        readyAtMs = plot == null ? 0 : plot.readyAtMs;
    }
}

[Serializable]
public sealed class FarmPlot
{
    // Public fields for JsonUtility. Mutate only through FarmState.
    public string cropId = "";
    public bool tilled,dry;
    public long readyAtMs;
    public long cycle;

    public FarmStatus Status(long now)
    {
        if (now < 0 || cycle < 0) return FarmStatus.Invalid;
        if (readyAtMs == 0 && string.IsNullOrEmpty(cropId)) return FarmStatus.Idle;
        if (readyAtMs <= 0 || cycle == 0 || !FarmCrop.IsKnown(cropId))
            return FarmStatus.Invalid;
        return !dry && now >= readyAtMs ? FarmStatus.Mature : FarmStatus.Growing;
    }
}

[Serializable]
public sealed class FarmState
{
    public const int PlotCount = 9;
    private const long UnixEpochTicks = 621355968000000000L;
    private static readonly string[] LegacyCrops = { FarmCrop.Pumpkin, FarmCrop.Pig, FarmCrop.Fruit };

    public FarmPlot[] plots = CreatePlots();
    public bool initialized;

    private static FarmPlot[] CreatePlots()
    {
        var result = new FarmPlot[PlotCount];
        for (int i = 0; i < result.Length; i++) result[i] = new FarmPlot();
        return result;
    }

    // Import Pass.Life.ready (UTC DateTime ticks) once, before the first plant.
    // Round up sub-millisecond deadlines so migration never makes a crop ready early.
    public FarmError TryMigrateLegacy(long[] ready)
    {
        if (initialized) return FarmError.AlreadyInitialized;
        if (plots == null || plots.Length != PlotCount) return FarmError.InvalidState;
        foreach (FarmPlot plot in plots)
        {
            if (plot == null || plot.Status(0) != FarmStatus.Idle || plot.cycle != 0)
                return FarmError.InvalidState;
        }

        int count = Math.Min(ready == null ? 0 : ready.Length, LegacyCrops.Length);
        for (int i = 0; i < count; i++)
        {
            long ticks = ready[i];
            if (ticks != 0 && (ticks <= UnixEpochTicks || ticks > DateTime.MaxValue.Ticks))
                return FarmError.InvalidTime;
        }

        for (int i = 0; i < count; i++)
        {
            if (ready[i] == 0) continue;
            plots[i].cropId = LegacyCrops[i];
            plots[i].readyAtMs = 1 + (ready[i] - UnixEpochTicks - 1) / TimeSpan.TicksPerMillisecond;
            plots[i].cycle = 1;
        }
        initialized = true;
        return FarmError.None;
    }

    // All runtime timestamps are UTC Unix milliseconds. Use the cycle observed
    // when the command was issued, never a refreshed cycle on a retry.
    private FarmError Validate(int plotId, long now, long cycleExpected, out FarmPlot plot)
    {
        plot = null;
        if (plotId < 0 || plotId >= PlotCount) return FarmError.InvalidPlot;
        if (now < 0) return FarmError.InvalidTime;
        if (plots == null || plots.Length != PlotCount) return FarmError.InvalidState;
        plot = plots[plotId];
        if (plot == null || plot.Status(now) == FarmStatus.Invalid) return FarmError.InvalidState;
        return plot.cycle == cycleExpected ? FarmError.None : FarmError.CycleMismatch;
    }

    public FarmResult TryPlant(int plotId, string cropId, long now, long durationMs, long cycleExpected)
    {
        FarmError error = Validate(plotId, now, cycleExpected, out FarmPlot plot);
        if (error != FarmError.None) return new FarmResult(error, plot);
        if (!FarmCrop.IsKnown(cropId)) return new FarmResult(FarmError.InvalidCrop, plot);
        if (durationMs <= 0 || durationMs > long.MaxValue - now)
            return new FarmResult(FarmError.InvalidDuration, plot);
        if (plot.Status(now) != FarmStatus.Idle) return new FarmResult(FarmError.Occupied, plot);
        if (plot.cycle == long.MaxValue) return new FarmResult(FarmError.CycleExhausted, plot);

        plot.cycle++;
        plot.cropId = cropId;
        plot.readyAtMs = now + durationMs;
        initialized = true;
        return new FarmResult(FarmError.None, plot);
    }

    public FarmResult TryHarvest(int plotId, long now, long cycleExpected)
    {
        FarmError error = Validate(plotId, now, cycleExpected, out FarmPlot plot);
        if (error != FarmError.None) return new FarmResult(error, plot);
        FarmStatus status = plot.Status(now);
        if (status == FarmStatus.Idle) return new FarmResult(FarmError.Empty, plot);
        if (status == FarmStatus.Growing) return new FarmResult(FarmError.NotMature, plot);

        var harvest = new FarmResult(FarmError.None, plot);
        plot.cropId = "";
        plot.readyAtMs = 0;plot.tilled=plot.dry=false;
        // Retain the cycle so a stale command cannot target the next planting.
        return harvest;
    }
}