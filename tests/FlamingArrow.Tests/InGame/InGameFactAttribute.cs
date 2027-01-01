using System;
using Xunit;

namespace FlamingArrow.Tests.InGame;

public sealed class InGameFactAttribute : FactAttribute
{
    public const string EnableEnvVar = "VSMOD_RUN_INGAME_TESTS";

    public InGameFactAttribute()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable(EnableEnvVar), "1", StringComparison.Ordinal))
        {
            Skip = $"Set {EnableEnvVar}=1 to run live Vintage Story in-game tests.";
        }
    }
}
