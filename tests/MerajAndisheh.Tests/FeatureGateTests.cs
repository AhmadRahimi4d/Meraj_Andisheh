using MerajAndisheh.Core.Domain;
using MerajAndisheh.Core.Domain.Entities;
using MerajAndisheh.Infrastructure.Administration;
using Xunit;

namespace MerajAndisheh.Tests;

/// <summary>مرحله‌ی ۱۶: ماژول خاموش یا بدون ردیف یعنی خاموش (بخش ۵.۳).</summary>
public class FeatureGateTests
{
    [Fact]
    public async Task ModuleWithoutRowOrWithFlagOff_IsDisabled()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        db.FeatureFlags.Add(new FeatureFlag { Key = FeatureKeys.Films, IsEnabled = false });
        await db.SaveChangesAsync();

        var gate = new FeatureGate(db);

        Assert.False(await gate.IsEnabledAsync(FeatureKeys.Comments));
        Assert.False(await gate.IsEnabledAsync(FeatureKeys.Films));
        Assert.Empty(await gate.GetEnabledAsync());
    }

    [Fact]
    public async Task EnabledModules_AreReported()
    {
        using var database = new SqliteTestDatabase();
        await using var db = database.CreateContext();
        db.FeatureFlags.Add(new FeatureFlag { Key = FeatureKeys.Comments, IsEnabled = true });
        db.FeatureFlags.Add(new FeatureFlag { Key = FeatureKeys.Films, IsEnabled = false });
        await db.SaveChangesAsync();

        var gate = new FeatureGate(db);

        Assert.True(await gate.IsEnabledAsync(FeatureKeys.Comments));
        Assert.False(await gate.IsEnabledAsync(FeatureKeys.Films));
        Assert.Equal([FeatureKeys.Comments], (await gate.GetEnabledAsync()).ToArray());
    }
}
