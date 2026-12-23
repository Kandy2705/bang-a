using Game.Features.Gameplay.Core;

namespace Game.Features.Gameplay
{
    // Lối vào cho kiểm thử tự động (Tests/PlayMode).
    public partial class GameplayController
    {
        public Views.BoardView Board => _board;
        public void DebugPick(int i) { if (Phase == EPhase.Aiming && State.Shooter == Me && !_firing && i != Rules.BlockedTarget(State)) OnlinePick(i); }
        public void DebugPressMe() { if (Phase != EPhase.Over) PressMe(); }
    }
}
