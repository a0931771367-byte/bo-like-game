import type { CardDef, CardSetDef } from './types';

/**
 * 史詩卡片 v1（封測 2，12 張，11/1 凍結）。
 * 規則（RUN_RULES.cards）：每隻 Boss 一個卡池 4 張；首殺必掉招牌卡（signature），之後每次擊殺掉該池 1 張隨機卡；
 * 重複卡轉碎片，3 碎片升 1 星（最高 3 星，升星放大數值不改效果）。全帳號共用、永久保留、起始 2 格裝備。
 * 效果直接重用 PerkEffect；★ 標記為「改玩法」。音效屬性見 design/07 §3.4。
 */
export const CARDS: CardDef[] = [
  // ---- 布丁巨像（jellyKing）----
  { id: 'jellyCrown', name: '果凍王冠', boss: 'jellyKing', rarity: 'epic', signature: true, starScale: 0.25,
    desc: '★ 連段第 3 擊命中時落下一團果凍，黏住敵人 1.2 秒',
    effects: [{ kind: 'onComboHitSpawn', hit: 3, what: 'stickyBlob', duration: 1200, radius: 70 }] },
  { id: 'bouncyShell', name: '彈力外殼', boss: 'jellyKing', rarity: 'epic', starScale: 0.2,
    desc: '受傷時 30% 機率把攻擊者彈開 150 px',
    effects: [{ kind: 'onHurtKnock', chance: 0.3, knock: 150 }] },
  // 封測 2 暫代版（程式部 11/1：summonAlly 需友軍 AI，封測不實作）。正式版換回「擊殺 25% 分出友方小果凍」。
  { id: 'splitCore', name: '分裂之核', boss: 'jellyKing', rarity: 'epic', starScale: 0.2,
    desc: '★ 擊殺的敵人分裂爆開，對周圍 120 px 造成 80% 攻擊力的傷害',
    effects: [{ kind: 'onKillAoe', power: 0.8, radius: 120 }] },
  { id: 'sugarRush', name: '糖分補給', boss: 'jellyKing', rarity: 'epic', starScale: 0.2,
    desc: '藥水回復量 +40%，每局開始多 1 瓶紅藥水',
    effects: [{ kind: 'mult', target: 'potionHeal', value: 1.4 }, { kind: 'startPotion', red: 1 }] },

  // ---- 樹精母體（treant）----
  { id: 'thornHeart', name: '荊棘之心', boss: 'treant', rarity: 'epic', signature: true, starScale: 0.25,
    desc: '★ 閃避落地處長出荊棘牆 2 秒，碰到的敵人受傷並減速',
    effects: [{ kind: 'dodgeOverride', landing: { what: 'thornWall', duration: 2000, power: 0.6, slow: 0.5, radius: 90 } }] },
  { id: 'sporeBreath', name: '孢子呼吸', boss: 'treant', rarity: 'epic', starScale: 0.25,
    desc: '站著不動 1 秒後，每秒回復 2% HP',
    effects: [{ kind: 'idleRegen', after: 1000, fraction: 0.02 }] },
  // 封測 2 暫代版（同上）。正式版換回「每房開始召 2 隻友方蜜蜂」。
  { id: 'beeGuard', name: '蜜蜂衛隊', boss: 'treant', rarity: 'epic', starScale: 0.25,
    desc: '蜂針：普攻 30% 機率使敵人中毒 3 秒，每秒 5 點傷害',
    effects: [{ kind: 'onHitStatus', status: 'poison', chance: 0.3, duration: 3000, value: 5 }] },
  { id: 'ancientRing', name: '古樹年輪', boss: 'treant', rarity: 'epic', starScale: 0,
    desc: '每間房第一次受到的攻擊不扣血',
    effects: [{ kind: 'firstHitImmune' }] },

  // ---- 遺跡守衛石像（ruinGuardian）----
  { id: 'guardianEye', name: '守衛之眼', boss: 'ruinGuardian', rarity: 'epic', signature: true, starScale: 0.25,
    desc: '★ 連段完整打完時射出一道雷射，貫穿直線上所有敵人',
    effects: [{ kind: 'onComboHitSpawn', hit: 0, what: 'beam', power: 1.2 }] },
  { id: 'stoneArmor', name: '石化護甲', boss: 'ruinGuardian', rarity: 'epic', starScale: 0.2,
    desc: '★ HP 低於 30% 時石化 2 秒：無敵但不能動，冷卻 25 秒',
    effects: [{ kind: 'lowHpShield', hpFraction: 0.3, duration: 2000, cooldown: 25000 }] },
  { id: 'quicksandStep', name: '流沙步伐', boss: 'ruinGuardian', rarity: 'epic', starScale: 0.2,
    desc: '閃避落地處留下流沙 2 秒，敵人移動速度 -50%',
    effects: [{ kind: 'dodgeOverride', landing: { what: 'quicksand', duration: 2000, slow: 0.5, radius: 110 } }] },
  { id: 'ruinTreasure', name: '遺跡秘寶', boss: 'ruinGuardian', rarity: 'epic', starScale: 0.3,
    desc: '每擊殺一名敵人 +1 星塵，每局最多 30',
    effects: [{ kind: 'killStardust', add: 1, max: 30 }] },

  // ---- 船塢大章魚（dockOctopus，design/09 12/2）。效果全用已實作的 kind，接上就能用 ----
  { id: 'inkCloud', name: '墨汁煙幕', boss: 'dockOctopus', rarity: 'epic', signature: true, starScale: 0.25,
    desc: '★ 閃避落地處留下一團墨汁替身 1.5 秒，敵人會轉去打它',
    effects: [{ kind: 'dodgeOverride', landing: { what: 'decoy', duration: 1500 } }] },
  { id: 'eightArms', name: '八爪連擊', boss: 'dockOctopus', rarity: 'epic', starScale: 0,
    desc: '★ 普攻連段多打 1 下',
    effects: [{ kind: 'comboExtraHit', add: 1 }] },
  { id: 'tideMirror', name: '潮汐之鏡', boss: 'dockOctopus', rarity: 'epic', starScale: 0,
    desc: '★ 閃避中碰到的飛行道具會反彈回去（鸚鵡的炸彈也算）',
    effects: [{ kind: 'reflectProjectile' }] },
  { id: 'deepPearl', name: '深海珍珠', boss: 'dockOctopus', rarity: 'epic', starScale: 0.25,
    desc: '清完一間房多回復 10% HP',
    effects: [{ kind: 'roomClearHeal', fraction: 0.1 }] },

  // ---- 骷髏騎士（skeletonKnight，design/09 12/2）----
  { id: 'knightOath', name: '騎士誓約', boss: 'skeletonKnight', rarity: 'epic', signature: true, starScale: 0.2,
    desc: '★ HP 低於 25% 時立起大劍 2.5 秒：無敵，周圍敵人每秒受 60% 攻擊力傷害，冷卻 30 秒',
    effects: [{ kind: 'lowHpShield', hpFraction: 0.25, duration: 2500, cooldown: 30000, auraPower: 0.6 }] },
  { id: 'frostSpikes', name: '冰刺步伐', boss: 'skeletonKnight', rarity: 'epic', starScale: 0.25,
    desc: '★ 閃避落地處冒出冰刺，周圍敵人受 50% 攻擊力傷害並凍結 0.8 秒',
    effects: [{ kind: 'dodgeOverride', landing: { what: 'iceBurst', duration: 800, power: 0.5, radius: 110 } }] },
  { id: 'undyingWill', name: '不死意志', boss: 'skeletonKnight', rarity: 'epic', starScale: 0.25,
    desc: '每局一次：倒下時以 40% HP 站起來，2 秒無敵',
    effects: [{ kind: 'revive', fraction: 0.4, invuln: 2000 }] },
  { id: 'chargeMomentum', name: '衝鋒之勢', boss: 'skeletonKnight', rarity: 'epic', starScale: 0.25,
    desc: '閃避結束後 2 秒內攻擊速度 +30%',
    effects: [{ kind: 'afterDodgeBuff', duration: 2000, aspdMult: 1.3 }] },

  // ---- 工廠總機（factoryCore，design/11 §4.4）----
  { id: 'overclockCore', name: '超載核心', boss: 'factoryCore', rarity: 'epic', signature: true, starScale: 0.2,
    desc: '★ 使用技能時 30% 機率冷卻立刻完成',
    effects: [{ kind: 'cooldownReset', chance: 0.3 }] },
  { id: 'steamCounter', name: '蒸汽反擊', boss: 'factoryCore', rarity: 'epic', starScale: 0.25,
    desc: '★ 防禦成功後 0.8 秒內的普攻傷害 ×2',
    effects: [{ kind: 'counter', window: 800, mult: 2.0 }] },
  { id: 'gearLube', name: '齒輪潤滑', boss: 'factoryCore', rarity: 'epic', starScale: 0.25,
    desc: '攻擊速度 +12%，移動速度 +8%',
    effects: [{ kind: 'mult', target: 'aspd', value: 1.12 }, { kind: 'mult', target: 'move', value: 1.08 }] },
  { id: 'boilerRecharge', name: '鍋爐回充', boss: 'factoryCore', rarity: 'epic', starScale: 0.25,
    desc: '每次擊殺回復 6% SP',
    effects: [{ kind: 'onKillSp', fraction: 0.06 }] },
];

/** 同 Boss 2 張 → 套裝效果（不另配音，沿用招牌卡音變奏）。 */
export const CARD_SETS: CardSetDef[] = [
  { boss: 'jellyKing', name: '布丁巨像套裝', desc: '被黏住的敵人受到的傷害 +30%', need: 2,
    effects: [{ kind: 'comboDebuff', defMult: 0.7, duration: 1200 }] },
  // 封測 2 暫代版：原「友方單位傷害 +50%」等 summonAlly 進正式版再換回。
  { boss: 'treant', name: '樹精母體套裝', desc: '中毒與燃燒中的敵人受到的傷害 +30%', need: 2,
    effects: [{ kind: 'comboDebuff', defMult: 0.7, duration: 3000 }] },
  { boss: 'ruinGuardian', name: '遺跡守衛套裝', desc: '石化期間周圍敵人每秒受到 50% ATK 的傷害', need: 2,
    effects: [{ kind: 'lowHpShield', hpFraction: 0.3, duration: 2000, cooldown: 25000, auraPower: 0.5 }] },
  { boss: 'dockOctopus', name: '船塢大章魚套裝', desc: '連段打完時，目標防禦 -25% 2 秒', need: 2,
    effects: [{ kind: 'comboDebuff', defMult: 0.75, duration: 2000 }] },
  { boss: 'skeletonKnight', name: '骷髏騎士套裝', desc: '每擊殺一名敵人攻擊力 +3%（最多 +30%，換房重置）', need: 2,
    effects: [{ kind: 'killStackAtk', perKill: 0.03, max: 0.3 }] },
  { boss: 'factoryCore', name: '工廠總機套裝', desc: '進房 5 秒內攻擊力 +20%', need: 2,
    effects: [{ kind: 'roomStartBuff', duration: 5000, mult: 1.2 }] },
];

export const getCard = (id: string) => {
  const c = CARDS.find((k) => k.id === id);
  if (!c) throw new Error(`unknown card ${id}`);
  return c;
};
