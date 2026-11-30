using System;
namespace MobileGameFramework.UI
{
    public enum RankingStatus { Loading, Ready, NoRecord, NotParticipating, Failed, RequiresAccount, Unconfigured }
    public sealed class RankingPresentation
    {
        public RankingStatus status;
        public string message;
        public string localPlayerId;
        public Action refresh;
        public RankingEntry[] entries = Array.Empty<RankingEntry>();
        public RankingEntry ownRecord;
    }
}
