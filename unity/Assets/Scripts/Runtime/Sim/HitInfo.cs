using BoLike.Data;

namespace BoLike.Sim
{
    public enum Team { Player, Enemy }

    public struct Poison
    {
        public float dps;
        public float duration;
    }

    /// <summary>One hit landing on a fighter. Distances px, times ms, dir ±1.</summary>
    public class HitInfo
    {
        public int damage;
        public bool crit;
        public double mult;
        public Element element;
        public int dir;
        public float knock, launch, stun;
        /// <summary>Freeze duration in ms, 0 for none.</summary>
        public float freeze;
        public Poison? poison;
        public Fighter source;
        /// <summary>What dealt it, for the pacing report only: "basic", a skill id, "perk".</summary>
        public string tag;
        /// <summary>An ordinary monster's close-range strike: ignored during the player's short post-hit protection (設計文件 10-D3).</summary>
        public bool melee;
        /// <summary>Delivered by a flying shot: an ordinary monster's shot is fully blocked by a frontal guard (設計文件 10 §9).</summary>
        public bool projectile;
        /// <summary>Statuses an enemy puts on the player: slow (move × slowMult for slowMs), poison (dps for poisonMs), ink (darkens the view).</summary>
        public float slowMult = 1f, slowMs, playerPoisonDps, playerPoisonMs, inkMs, inkVision;
    }
}
