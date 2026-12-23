using System;
using System.Collections.Generic;

namespace FlamingArrow.Domain;

public sealed class FireDotTracker
{
    private const float VanillaIsOnFireDps = 0.5f;

    private sealed class Entry
    {
        public double RemainingSeconds;
        public float TotalDps;
        public long? CauseEntityId;
    }

    private readonly Dictionary<long, Entry> _entries = new();

    public int ActiveCount => _entries.Count;

    public void ApplyOrRefresh(long entityId, double durationSeconds, float totalDps, long? causeEntityId)
    {
        if (durationSeconds <= 0.0)
        {
            return;
        }

        if (_entries.TryGetValue(entityId, out var existing))
        {
            existing.RemainingSeconds = Math.Max(existing.RemainingSeconds, durationSeconds);
            if (totalDps > existing.TotalDps)
            {
                existing.TotalDps = totalDps;
                existing.CauseEntityId = causeEntityId;
            }
            return;
        }

        _entries[entityId] = new Entry
        {
            RemainingSeconds = durationSeconds,
            TotalDps = Math.Max(0f, totalDps),
            CauseEntityId = causeEntityId
        };
    }

    public void Tick(
        float dtSeconds,
        Func<long, (bool alive, bool inWater)> stateProbe,
        Action<long, float, bool, bool, long?> applyTick)
    {
        if (_entries.Count == 0)
        {
            return;
        }

        var keys = new List<long>(_entries.Keys);
        foreach (long entityId in keys)
        {
            var entry = _entries[entityId];
            var (alive, inWater) = stateProbe(entityId);
            if (!alive || inWater)
            {
                _entries.Remove(entityId);
                applyTick(entityId, 0f, false, true, entry.CauseEntityId);
                continue;
            }

            bool useVanillaFire = entry.TotalDps >= VanillaIsOnFireDps;
            float bonusDps = useVanillaFire ? Math.Max(0f, entry.TotalDps - VanillaIsOnFireDps) : entry.TotalDps;
            float effectiveDt = (float)Math.Min(Math.Max(0f, dtSeconds), entry.RemainingSeconds);

            applyTick(entityId, bonusDps * effectiveDt, useVanillaFire, false, entry.CauseEntityId);

            entry.RemainingSeconds -= dtSeconds;
            if (entry.RemainingSeconds <= 0.0)
            {
                _entries.Remove(entityId);
                if (useVanillaFire)
                {
                    applyTick(entityId, 0f, false, true, entry.CauseEntityId);
                }
            }
        }
    }
}
