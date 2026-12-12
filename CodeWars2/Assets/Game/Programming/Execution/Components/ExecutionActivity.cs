namespace Sprint2.Programming.Execution
{
    public enum ExecutionActivity : byte
    {
        Running,
        Moving,
        Turning,
        Navigating,
        WaitingTimer,
        WaitingCondition,
        WaitingCooldown,
        WaitingEnergy,
        Dashing,
        WaitingShot
    }
}
