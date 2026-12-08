using System.Text;
using AAOH.Core;

namespace AAOH.Net
{
    public sealed class CountingRandom : IRandomProvider
    {
        private readonly SystemRandomProvider _inner;
        public int Draws { get; private set; }
        public CountingRandom(int seed) { _inner = new SystemRandomProvider(seed); }
        public float NextFloat01() { Draws++; return _inner.NextFloat01(); }
        public int NextInt(int min, int max) { Draws++; return _inner.NextInt(min, max); }
    }

    public static class NetChecksum
    {
        // Written host-first, so both phones get the same value.
        public static uint Compute(BattleState s, bool amHost, int draws)
        {
            var host = amHost ? s.Player : s.Opponent;
            var guest = amHost ? s.Opponent : s.Player;
            var sb = new StringBuilder();
            sb.Append(s.TurnNumber).Append('/').Append(s.RoundNumber).Append('/').Append(draws)
              .Append('/').Append(s.GetActiveCombatant() == host).Append('/').Append(s.IsMatchActive);
            foreach (var c in new[] { host, guest })
            {
                sb.Append('|').Append(c.CurrentHealth).Append(',').Append(c.CurrentEnergy).Append(',')
                  .Append(c.CurrentShield).Append(',').Append(c.PendingMoveSkip).Append(',').Append(c.ControlImmunityTurns);
                foreach (var st in c.ActiveStatuses)
                    sb.Append(';').Append(st.Definition.StatusId).Append(':').Append(st.Stacks).Append(':').Append(st.RemainingTurns);
                foreach (var sp in c.Loadout) sb.Append(',').Append(c.GetRemainingCooldown(sp));
            }
            uint h = 2166136261;
            foreach (char ch in sb.ToString()) { h ^= ch; h *= 16777619; }
            return h;
        }
    }
}
