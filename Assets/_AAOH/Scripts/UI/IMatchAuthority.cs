using AAOH.Data;

namespace AAOH.UI
{
    public interface IMatchAuthority
    {
        bool SubmitLocalCast(SpellSO spell);
        void RequestRematch();
        void LeaveMatch();
    }
}
