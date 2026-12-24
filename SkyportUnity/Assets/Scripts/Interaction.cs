using UnityEngine;

public static class FarmAim
{
    public const float DefaultRange = 1.85f;
    public const float DefaultFacingDot = .6427876f; // cos(50 degrees)

    // Returns the best horizontally reachable plot in front of the actor.
    // Stable index ordering breaks equal-score ties deterministically.
    public static bool TryFindPlot(Vector3 origin, Vector3 forward, Vector3[] plots,
        out int plotId, float maxRange = DefaultRange, float minFacingDot = DefaultFacingDot)
    {
        plotId = -1;
        if (plots == null || plots.Length == 0 || maxRange <= 0 || minFacingDot < -1 || minFacingDot > 1)
            return false;

        forward.y = 0;
        if (forward.sqrMagnitude < .0001f) return false;
        forward.Normalize();

        float best = float.PositiveInfinity;
        float rangeSqr = maxRange * maxRange;
        for (int i = 0; i < plots.Length; i++)
        {
            Vector3 delta = plots[i] - origin;
            delta.y = 0;
            float distanceSqr = delta.sqrMagnitude;
            if (distanceSqr < .0001f || distanceSqr > rangeSqr) continue;

            float distance = Mathf.Sqrt(distanceSqr);
            float facing = Vector3.Dot(forward, delta / distance);
            if (facing < minFacingDot) continue;

            float score = distance + (1 - facing) * 1.25f;
            if (score < best)
            {
                best = score;
                plotId = i;
            }
        }
        return plotId >= 0;
    }
}

public static class FarmAimTests
{
    public static void RunAll()
    {
        Vector3 origin = Vector3.zero;
        Vector3[] plots = { new Vector3(0, 0, 1), new Vector3(.5f, 3, 1), new Vector3(0, 0, -1), new Vector3(0, 0, 2.2f) };
        if (!FarmAim.TryFindPlot(origin, Vector3.forward, plots, out int target) || target != 0)
            throw new System.Exception("FarmAim front selection");
        if (FarmAim.TryFindPlot(origin, Vector3.back, new[] { new Vector3(0, 0, 1) }, out _))
            throw new System.Exception("FarmAim rejects rear target");
        if (FarmAim.TryFindPlot(origin, Vector3.right, new[] { new Vector3(0, 0, 1) }, out _))
            throw new System.Exception("FarmAim rejects side target");
        if (FarmAim.TryFindPlot(origin, Vector3.forward, new[] { new Vector3(0, 0, 2f) }, out _))
            throw new System.Exception("FarmAim rejects out of range target");
        if (!FarmAim.TryFindPlot(origin, Vector3.forward, new[] { new Vector3(0, 10, 1) }, out target) || target != 0)
            throw new System.Exception("FarmAim ignores vertical separation");
        if (FarmAim.TryFindPlot(origin, Vector3.zero, plots, out _))
            throw new System.Exception("FarmAim rejects zero facing");
    }
}
