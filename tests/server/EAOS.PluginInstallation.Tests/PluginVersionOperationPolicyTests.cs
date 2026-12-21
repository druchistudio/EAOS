using EAOS.PluginInstallation;

namespace EAOS.PluginInstallation.Tests;

public sealed class PluginVersionOperationPolicyTests
{
    [Fact]
    public void Upgrade_happy_path_requires_checkpoint_and_migrations_before_runtime_switch()
    {
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Requested, PluginVersionOperationStatus.PreflightPassed));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.PreflightPassed, PluginVersionOperationStatus.Staged));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Staged, PluginVersionOperationStatus.CheckpointCaptured));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.CheckpointCaptured, PluginVersionOperationStatus.MigrationsApplied));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.MigrationsApplied, PluginVersionOperationStatus.RuntimeSwitched));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.RuntimeSwitched, PluginVersionOperationStatus.Completed));
    }

    [Fact]
    public void Rollback_uses_validated_compensation_transition_and_never_enters_migration_states()
    {
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.PreflightPassed, PluginVersionOperationStatus.Compensating));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.RolledBack));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.NeedsIntervention));
        Assert.False(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.PreflightPassed, PluginVersionOperationStatus.RolledBack));
        Assert.False(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.MigrationsApplied));
        Assert.False(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.Completed));
    }

    [Fact]
    public void Runtime_switch_cannot_precede_migration_completion()
    {
        Assert.False(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.CheckpointCaptured, PluginVersionOperationStatus.RuntimeSwitched));
        Assert.False(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Staged, PluginVersionOperationStatus.RuntimeSwitched));
    }

    [Fact]
    public void Failed_compensation_requires_operator_intervention_when_not_recovered()
    {
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.RuntimeSwitched, PluginVersionOperationStatus.Compensating));
        Assert.True(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.Compensating, PluginVersionOperationStatus.NeedsIntervention));
        Assert.False(PluginVersionOperationPolicy.CanTransition(PluginVersionOperationStatus.NeedsIntervention, PluginVersionOperationStatus.Completed));
    }

    [Fact]
    public void Terminal_states_are_not_reopened_by_transition_policy()
    {
        foreach (var status in Enum.GetValues<PluginVersionOperationStatus>().Where(PluginVersionOperationPolicy.IsTerminal))
            Assert.False(Enum.GetValues<PluginVersionOperationStatus>().Any(next => PluginVersionOperationPolicy.CanTransition(status, next)));
    }
}
