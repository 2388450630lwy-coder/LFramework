namespace Game.Core
{
    public enum InputActionId
    {
        None = 0,

        Move = 1,
        Look = 2,

        Attack = 10,
        HeavyAttack = 11,
        Dodge = 12,
        Block = 13,
        Skill1 = 14,
        Skill2 = 15,
        Skill3 = 16,
        Skill4 = 17,
        Interact = 18,
        LockTarget = 19,
        Pause = 30,

        Navigate = 50,
        Submit = 51,
        Cancel = 52,
        Point = 53,
        Click = 54,

        DialogSubmit = 60,
        DialogCancel = 61,
        DialogSkip = 62,

        CutsceneSkip = 70,

        ToggleDebugger = 99,
    }
}
