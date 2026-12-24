using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace BoLike.Data
{
    // Mirrors src/data/types.ts. Field names match the exported JSON (tools/export_unity_data.mjs).
    // Distances are pixels and times are milliseconds, as in the Phaser build; convert with Core.Units.

    public enum Element { Neutral, Fire, Water, Wind, Earth, Holy, Dark, Poison }
    public enum StatKey { Str, Agi, Vit, Int, Dex, Luk }
    public enum SkillType { Melee, Aoe, Projectile, Buff, Debuff, Wall, Strikes, Heal, Dash, Passive }
    public enum Weapon { Sword, Staff, Axe, Mace, Dagger, Bow }
    /// <summary>Burrower/Reviver/Crab/BossGuardian are the desert ruins behaviours (design doc 08 §2.5); until each is
    /// implemented the enemy AI treats it as Melee so the data loads and the rooms stay playable.</summary>
    public enum EnemyBehavior { Hopper, Melee, Lunger, BossSlime, Flyer, Turret, BossTreant, Burrower, Reviver, Crab, BossGuardian }
    public enum Passive { DoubleAttack, GoldFind }
    public enum Side { Left, Right }

    /// <summary>[value at Lv1, increase per extra level], stored as a two-number array in JSON.</summary>
    public struct Scaling
    {
        public float Base;
        public float PerLevel;

        public Scaling(float b, float perLevel) { Base = b; PerLevel = perLevel; }

        public float At(int level) => Base + PerLevel * (level - 1);
    }

    public class Stats
    {
        public int str, agi, vit, @int, dex, luk;

        public Stats Clone() => (Stats)MemberwiseClone();

        public int this[StatKey k]
        {
            get => k switch
            {
                StatKey.Str => str, StatKey.Agi => agi, StatKey.Vit => vit,
                StatKey.Int => @int, StatKey.Dex => dex, _ => luk,
            };
            set
            {
                switch (k)
                {
                    case StatKey.Str: str = value; break;
                    case StatKey.Agi: agi = value; break;
                    case StatKey.Vit: vit = value; break;
                    case StatKey.Int: @int = value; break;
                    case StatKey.Dex: dex = value; break;
                    default: luk = value; break;
                }
            }
        }
    }

    public class ComboHit
    {
        public float power, range, startup, active, recovery, knock, launch, stun;
    }

    /// <summary>Temporary stat changes granted by buff skills.</summary>
    public class BuffEffect
    {
        public float? atkMult, matkMult, allStats, moveMult, aspdMult;
        public bool endure, hidden;
        public int? shieldHits;
    }

    public class SkillDef
    {
        public string id, name, @short, desc;
        /// <summary>"ult": this skill plays the ultimate frames (design doc 10 §10.7).</summary>
        public string castAnim;
        public SkillType type;
        public int maxLv;
        public Scaling sp;
        public float cooldown, cast;
        public Scaling power;
        public Element element;
        public bool magic;
        public int color;
        public float? range, radius, knock, launch, stun, speed;
        public Scaling? stunChance, freezeChance, count, duration, defDown, goldCost, poison, heal, passiveValue, dashDistance;
        public Passive? passive;
        /// <summary>Buff per skill level; index 0 is Lv1. Null for non-buff skills.</summary>
        public List<BuffEffect> buffByLevel;

        public BuffEffect BuffAt(int level) =>
            buffByLevel == null || buffByLevel.Count == 0 ? null : buffByLevel[Math.Clamp(level, 1, buffByLevel.Count) - 1];
    }

    public enum DodgeKind { ShieldDash, Blink, Roll, JetDash, GraceStep, ShadowStep }

    /// <summary>Per-class dodge (design doc 06). Distances px, times ms; invulnerable for <see cref="invuln"/> ms from the press.</summary>
    public class DodgeDef
    {
        public DodgeDef Clone() => (DodgeDef)MemberwiseClone();
        public DodgeKind kind;
        public string name, desc;
        public float distance, duration, invuln, cooldown;
        public bool passThrough;
        /// <summary>Enemies touched during the dash are pushed back this far (no damage).</summary>
        public float knock;
        /// <summary>Fraction of max HP restored when an attack is avoided by the invulnerability.</summary>
        public float onAvoidHeal;
        /// <summary>Attacks and skills may start this many ms before <see cref="duration"/> ends.</summary>
        public float cancelWindow;

        public static readonly DodgeDef Default = new() { kind = DodgeKind.Roll, name = "閃避", desc = "", distance = 166, duration = 260, invuln = 260, cooldown = 0 };
    }

    public class ClassDef
    {
        public string id, name, role;
        public int color, accent;
        public Weapon weapon;
        public bool playable, ranged;
        public float hpBase, hpPerLv, spBase, spPerLv, weaponAtk;
        public Stats baseStats;
        public List<ComboHit> combo;
        public ComboHit air;
        public DodgeDef dodge;
        public List<SkillDef> skills;

        public DodgeDef Dodge => dodge ?? DodgeDef.Default;
    }

    /// <summary>Skill panel rows exported from src/data/skillUi.ts: which Scaling fields to show and how.</summary>
    public class SkillUiTable
    {
        public List<SkillStatRow> statRows = new();
        public List<BuffStatRow> buffRows = new();
        public Dictionary<string, string> typeLabel = new();
        public Dictionary<string, string> elementLabel = new();

        public class SkillStatRow { public string field, label, format; public List<string> onlyTypes; }
        public class BuffStatRow { public string field, label, format; }
    }

    public class EnemyDef
    {
        public string id, name, sprite;
        public float hp, atk, def, mdef;
        public Element element;
        public int exp, gold;
        public float speed, w, h;
        public int color;
        public int? tint;
        public EnemyBehavior behavior;
        public float attackRange, windup, attackCd, spriteH;
        public bool boss;
        // Desert ruins behaviours (design doc 08 §2.5); null/0 on every other enemy.
        public BurrowDef burrow;
        public ReviveDef revive;
        public FacingDef facingDef;
        /// <summary>Turret: needles per attack (1 = the old single shot), 120 ms apart.</summary>
        public int volley;
        public List<PhaseDef> phases;
        /// <summary>Chapter 4/5 behaviour and its numbers (design doc 09 §6, EnemyAiSpec in src/data/types.ts); null on older enemies.</summary>
        public AiDef ai;
        public string AiKind => ai?.kind;
        /// <summary>Boss bar and super armour: chapter bosses and mid-bosses (巨鉗寄居蟹).</summary>
        public bool BigBar => boss || (ai != null && ai.miniBoss);

        public string SpriteId => string.IsNullOrEmpty(sprite) ? id : sprite;
    }

    /// <summary>沙蟲: hides as a sand pile until the player is within triggerRange, bursts out emergeDelay ms later, hides again after rest ms without a target.</summary>
    public class BurrowDef { public float triggerRange = 220, emergeDelay = 1200, rest = 4000; }
    /// <summary>木乃伊: dies into a bandage pile of pileHp that revives once with fraction HP after delay ms unless broken.</summary>
    public class ReviveDef { public float delay = 3000, pileHp = 60, fraction = 0.5f; }
    /// <summary>沙蟹: damage multiplier by where the hit comes from.</summary>
    public class FacingDef { public float front = 0.5f, back = 1.6f; }
    /// <summary>Boss phase at an HP fraction: petrify (duration ms, invulnerable, spawns) or enrage (ATK × mult).</summary>
    public class PhaseDef { public float at; public string action; public float duration, mult; public List<string> spawn; /** summon: the room goes dark afterwards */ public bool dark; }

    /// <summary>All EnemyAiSpec variants flattened: each kind reads only its own fields.</summary>
    public class AiDef
    {
        public string kind;
        // hermit
        public int hideAfterHits = 4; public float hideMs = 1500, hideFrontMult = 0.2f, brokenStunMs = 1200, brokenMult = 1.5f, cooldown = 5000;
        public bool breakOnLaunch = true, miniBoss;
        // bomber / frostCaster
        public float[] keepDist; public float throwRange = 340, flightMs = 600, fuseMs = 500, radius = 90, power = 1;
        public float puffSpeed = 200, range = 260, slow = 0.6f, slowMs = 2000;
        // tentacle
        public float bubbleMs = 600, emergeMs = 320, reach = 240, retreatMs = 1500; public bool jumpable = true;
        // skeleton
        public float blockChance, blockMs = 600, blockFrontMult = 0.1f; public bool holyNoRevive;
        // hopperStatus
        public string status; public float ms = 2000, dpsAtk = 0.2f, mult = 0.7f;
        // alphaWolf (銀牙狼王, design doc 10 §12): howl on entering and when calling wolves; fixed stardust on the kill
        public float howlMs = 900, summonHowlMs = 700; public int stardust;
        // bosses
        public AiMove slam, ink, charge;
    }
    public class AiMove
    {
        public float windup = 700, power = 1, zoneWidth = 520, shockRadius = 320, sprayMs = 600, range = 640, darkMs = 2000, visionRadius = 0.35f;
        public float distance = 600, speedMult = 3, wallStaggerMs = 1500, reach = 300;
    }

    public class SpawnDef
    {
        public string enemy;
        public Side side;
        public float delay;
    }

    public class WaveDef
    {
        public float triggerX;
        public List<SpawnDef> spawns;
    }

    public class StageDef
    {
        public string id, name, chapter, desc, bg;
        public float width, bgGroundY;
        public int? tint;
        public List<WaveDef> waves;
    }

    public class StoryLine
    {
        public string who, name, portrait, text;
    }

    public class StageStory
    {
        public string stageId;
        public List<StoryLine> before, after;
    }

    public class AnimSet
    {
        public string classId;
        public int idle, walk, attack;
    }

    /// <summary>Reads and writes <see cref="Scaling"/> (and Scaling?) as a two-number JSON array.</summary>
    public class ScalingConverter : JsonConverter
    {
        public override bool CanConvert(Type t) => t == typeof(Scaling) || t == typeof(Scaling?);

        public override object ReadJson(JsonReader reader, Type objectType, object existing, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            var a = serializer.Deserialize<float[]>(reader);
            return new Scaling(a[0], a.Length > 1 ? a[1] : 0f);
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            var s = (Scaling)value;
            serializer.Serialize(writer, new[] { s.Base, s.PerLevel });
        }
    }
}
