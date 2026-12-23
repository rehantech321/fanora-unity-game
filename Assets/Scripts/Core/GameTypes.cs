namespace PenaltyShootout
{
    public enum GameState
    {
        MainMenu,
        HowToPlay,
        Settings,
        Aiming,
        Shooting,
        Result,
        FinalResults,
        Paused
    }

    public enum Difficulty
    {
        Easy,
        Medium,
        Hard,
        Professional
    }

    public enum GraphicsQuality
    {
        Low,
        Medium,
        High
    }

    public enum TargetArea
    {
        TopLeft,
        TopCenter,
        TopRight,
        MiddleLeft,
        MiddleCenter,
        MiddleRight,
        BottomLeft,
        BottomCenter,
        BottomRight
    }

    public enum ShotResult
    {
        Goal,
        Saved,
        Miss
    }

    public enum ReplayCameraAngle
    {
        BehindPlayer,
        Side,
        Goalkeeper
    }

    public enum CameraPhase
    {
        MainMenu,
        MainGameplay,
        Goalkeeper,
        BallFollow,
        GoalReaction,
        Replay
    }
}
