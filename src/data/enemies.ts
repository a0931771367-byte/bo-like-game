import type { EnemyDef } from './types';

export const ENEMIES: Record<string, EnemyDef> = {
  jelly: { id: 'jelly', name: '果凍怪', hp: 48, atk: 11, def: 0, mdef: 0, element: 'neutral', exp: 9, gold: 6, speed: 95,
    w: 46, h: 40, color: 0xff8fb1, behavior: 'hopper', attackRange: 60, windup: 380, attackCd: 1500, spriteH: 72 },
  bug: { id: 'bug', name: '甲殼蟲', hp: 80, atk: 13, def: 4, mdef: 1, element: 'earth', exp: 14, gold: 9, speed: 70,
    w: 58, h: 38, color: 0x7aa84a, behavior: 'melee', attackRange: 75, windup: 520, attackCd: 1800, spriteH: 78 },
  // 12/2 單線：直線攻擊不能再上下閃，撲咬類前搖 +100 ms、砲台前搖 +150 ms、仙人掌一次 2 根針（design/10）。
  wolf: { id: 'wolf', name: '野狼', hp: 70, atk: 16, def: 2, mdef: 0, element: 'earth', exp: 18, gold: 11, speed: 170,
    w: 70, h: 44, color: 0x8a8f9c, behavior: 'lunger', attackRange: 240, windup: 560, attackCd: 2200, spriteH: 88 },
  jellyKing: { id: 'jellyKing', name: '巨大果凍王', hp: 1100, atk: 20, def: 3, mdef: 2, element: 'neutral', exp: 160, gold: 120, speed: 80,
    w: 150, h: 130, color: 0xff6f9c, behavior: 'bossSlime', attackRange: 120, windup: 650, attackCd: 1600, boss: true, spriteH: 210 },

  // ---- chapter 1 variants (recoloured) ----
  fireJelly: { id: 'fireJelly', sprite: 'jelly', tint: 0xff8a5a, name: '火焰果凍', hp: 70, atk: 15, def: 1, mdef: 2, element: 'fire', exp: 15, gold: 9, speed: 120,
    w: 46, h: 40, color: 0xff6a3a, behavior: 'hopper', attackRange: 60, windup: 320, attackCd: 1300, spriteH: 72 },
  ironBug: { id: 'ironBug', sprite: 'bug', tint: 0xb8c4d6, name: '鐵甲蟲', hp: 140, atk: 16, def: 10, mdef: 3, element: 'earth', exp: 24, gold: 14, speed: 60,
    w: 58, h: 38, color: 0x9aa4b4, behavior: 'melee', attackRange: 75, windup: 560, attackCd: 1900, spriteH: 82 },
  nightWolf: { id: 'nightWolf', sprite: 'wolf', tint: 0x8a7ccf, name: '夜狼', hp: 110, atk: 21, def: 3, mdef: 1, element: 'dark', exp: 28, gold: 16, speed: 195,
    w: 70, h: 44, color: 0x6c5fb0, behavior: 'lunger', attackRange: 260, windup: 500, attackCd: 2000, spriteH: 88 },
  // ---- chapter 2: misty forest ----
  // 毒布丁（美術 batch2 pudding_poison）：第 2 章的毒系填充怪，數值介於火焰果凍與蜜蜂之間。
  poisonJelly: { id: 'poisonJelly', name: '毒布丁', hp: 80, atk: 16, def: 1, mdef: 3, element: 'poison', exp: 18, gold: 10, speed: 105,
    w: 46, h: 40, color: 0x8fd14f, behavior: 'hopper', attackRange: 60, windup: 360, attackCd: 1400, spriteH: 72,
    ai: { kind: 'hopperStatus', status: 'poison', ms: 3000, dpsAtk: 0.2 } },
  bee: { id: 'bee', name: '大蜜蜂', hp: 85, atk: 17, def: 1, mdef: 2, element: 'wind', exp: 22, gold: 12, speed: 150,
    w: 56, h: 46, color: 0xf5c518, behavior: 'flyer', attackRange: 80, windup: 320, attackCd: 1500, spriteH: 82 },
  flower: { id: 'flower', name: '食人花', hp: 130, atk: 19, def: 3, mdef: 4, element: 'earth', exp: 28, gold: 15, speed: 0,
    w: 70, h: 110, color: 0xd93b3b, behavior: 'turret', attackRange: 520, windup: 750, attackCd: 2700, spriteH: 150 },
  mushroom: { id: 'mushroom', name: '毒蘑菇', hp: 170, atk: 21, def: 6, mdef: 6, element: 'poison', exp: 32, gold: 17, speed: 50,
    w: 80, h: 70, color: 0x9b59b6, behavior: 'melee', attackRange: 80, windup: 600, attackCd: 2000, spriteH: 104 },
  treant: { id: 'treant', name: '樹精母體', hp: 2600, atk: 30, def: 8, mdef: 6, element: 'earth', exp: 420, gold: 320, speed: 60,
    w: 160, h: 180, color: 0x6b8e3a, behavior: 'bossTreant', attackRange: 170, windup: 700, attackCd: 1800, boss: true, spriteH: 300 },

  wolfLord: { id: 'wolfLord', sprite: 'wolf', tint: 0xd8d8e8, name: '銀牙狼王', hp: 1700, atk: 26, def: 6, mdef: 3, element: 'earth', exp: 260, gold: 200, speed: 190,
    w: 120, h: 70, color: 0xdcdcf0, behavior: 'lunger', attackRange: 320, windup: 600, attackCd: 1900, boss: true, spriteH: 150 },

  // 第 1 章中 Boss（design/10 §12）。不設 boss:true，避免觸發掉卡／結算／Boss 音樂；圖用 wolfLord 資料夾。
  wolfKing: { id: 'wolfKing', sprite: 'wolfLord', name: '銀牙狼王', hp: 360, atk: 22, def: 4, mdef: 2, element: 'earth', exp: 64, gold: 50, speed: 190,
    w: 200, h: 120, color: 0xdcdcf0, behavior: 'lunger', attackRange: 350, windup: 600, attackCd: 1900, spriteH: 200,
    phases: [{ at: 0.5, action: 'summon', spawn: ['wolf', 'wolf'] }],
    ai: { kind: 'alphaWolf', miniBoss: true, howlMs: 900, summonHowlMs: 700, stardust: 10 } },

  // ---- chapter 3: desert ruins (封測 2，11/1 凍結；名稱待美術定稿後可微調，id 不改) ----
  // 基礎值比第 2 章高一階（蘑菇 170/21 → 木乃伊 170/25、沙蟹 210/23），章內再吃 RUN_STAGES 的倍率。
  sandworm: { id: 'sandworm', name: '沙蟲', hp: 110, atk: 24, def: 3, mdef: 2, element: 'earth', exp: 30, gold: 16, speed: 90,
    w: 64, h: 50, color: 0xd9b36b, behavior: 'burrower', attackRange: 90, windup: 420, attackCd: 1700, spriteH: 96,
    burrow: { triggerRange: 220, emergeDelay: 1200, rest: 4000 } },
  cactusTurret: { id: 'cactusTurret', name: '仙人掌哨', hp: 140, atk: 22, def: 6, mdef: 4, element: 'earth', exp: 30, gold: 16, speed: 0,
    w: 60, h: 110, color: 0x5fae5a, behavior: 'turret', attackRange: 560, windup: 650, attackCd: 2500, spriteH: 150, volley: 2 },
  mummy: { id: 'mummy', name: '小木乃伊', hp: 170, atk: 25, def: 5, mdef: 5, element: 'dark', exp: 36, gold: 18, speed: 75,
    w: 56, h: 80, color: 0xe8dcc0, behavior: 'reviver', attackRange: 80, windup: 560, attackCd: 1900, spriteH: 112,
    revive: { delay: 3000, pileHp: 60, fraction: 0.5 } },
  sandCrab: { id: 'sandCrab', name: '沙蟹', hp: 210, atk: 23, def: 8, mdef: 3, element: 'earth', exp: 38, gold: 20, speed: 110,
    w: 90, h: 50, color: 0xd98a5a, behavior: 'crab', attackRange: 85, windup: 480, attackCd: 1800, spriteH: 84,
    facingDef: { front: 0.7, back: 1.6 } },
  // Boss：砸地震波（跳躍可躲）、雷射掃射（前搖 700 ms 紅線預告、閃避穿過）、HP 50% 石化護甲 4 秒並召 2 木乃伊。
  ruinGuardian: { id: 'ruinGuardian', name: '遺跡守衛石像', hp: 3400, atk: 34, def: 10, mdef: 8, element: 'neutral', exp: 520, gold: 400, speed: 55,
    w: 170, h: 200, color: 0xb8a98a, behavior: 'bossGuardian', attackRange: 200, windup: 700, attackCd: 2000, boss: true, spriteH: 320,
    phases: [{ at: 0.5, action: 'petrify', duration: 4000, spawn: ['mummy', 'mummy'] }, { at: 0.2, action: 'enrage', mult: 1.3 }] },

  // ---- chapter 4: harbor dock（design/09，12/2）----
  // 基礎值約為第 3 章對應怪 ×1.25（策略會議 12/2）；章內槽位倍率比第 3 章低一點，實際強度每章 +12% 左右。
  // `behavior` 先用現有行為（降級版可直接玩），`ai` 是給程式部的目標行為。
  hermitCrab: { id: 'hermitCrab', name: '寄居蟹', hp: 260, atk: 28, def: 14, mdef: 4, element: 'water', exp: 46, gold: 24, speed: 100,
    w: 84, h: 56, color: 0xe07a4f, behavior: 'crab', attackRange: 90, windup: 540, attackCd: 2000, spriteH: 96,
    facingDef: { front: 0.6, back: 1.5 },
    ai: { kind: 'hermit', hideAfterHits: 4, hideMs: 1500, hideFrontMult: 0.2, breakOnLaunch: true, brokenStunMs: 1200, brokenMult: 1.5, cooldown: 5000 } },
  pirateParrot: { id: 'pirateParrot', name: '海盜鸚鵡', hp: 115, atk: 27, def: 2, mdef: 3, element: 'wind', exp: 40, gold: 22, speed: 150,
    w: 56, h: 48, color: 0x3fb37f, behavior: 'flyer', attackRange: 85, windup: 420, attackCd: 3200, spriteH: 96,
    ai: { kind: 'bomber', keepDist: [200, 320], throwRange: 340, flightMs: 600, fuseMs: 500, radius: 90, power: 1.2 } },
  tentacle: { id: 'tentacle', name: '觸手', hp: 200, atk: 30, def: 6, mdef: 4, element: 'water', exp: 40, gold: 20, speed: 0,
    w: 60, h: 120, color: 0x9b6bd1, behavior: 'turret', attackRange: 260, windup: 450, attackCd: 2600, spriteH: 160,
    ai: { kind: 'tentacle', bubbleMs: 600, emergeMs: 320, reach: 240, power: 1.2, jumpable: true, retreatMs: 1500 } },
  // 中 Boss：寄居蟹放大 1.6 倍＋深殼色（美術 batch9 備註，不需新圖）。不設 boss:true，避免觸發 Boss 掉卡／結算；
  // ai.miniBoss 請程式部顯示 Boss 血條與霸體。
  hermitKing: { id: 'hermitKing', sprite: 'hermitCrab', tint: 0x9a5a7a, name: '巨鉗寄居蟹', hp: 1100, atk: 34, def: 18, mdef: 6, element: 'water', exp: 160, gold: 90, speed: 85,
    w: 134, h: 90, color: 0x9a5a7a, behavior: 'crab', attackRange: 130, windup: 620, attackCd: 2000, spriteH: 154,
    facingDef: { front: 0.5, back: 1.5 },
    ai: { kind: 'hermit', hideAfterHits: 4, hideMs: 2000, hideFrontMult: 0.2, breakOnLaunch: true, brokenStunMs: 1500, brokenMult: 1.5, cooldown: 6000, miniBoss: true } },
  // Boss：拍地（紅區寬 520＋震波，跳躍可躲）、噴墨（直線，閃避穿過；中了畫面變暗 2 秒）。只設計美術有格的兩招；近身也用拍地。
  // HP 50% 潛水 3 秒（無敵）並從水面叫出 2 條觸手；HP 25% 狂怒 ATK ×1.25。降級版用 bossGuardian（震波≈拍地、雷射≈噴墨）。
  dockOctopus: { id: 'dockOctopus', name: '船塢大章魚', hp: 4100, atk: 34, def: 11, mdef: 9, element: 'water', exp: 640, gold: 500, speed: 30,
    w: 180, h: 190, color: 0xc0506e, behavior: 'bossGuardian', attackRange: 190, windup: 700, attackCd: 2100, boss: true, spriteH: 300,
    phases: [{ at: 0.5, action: 'submerge', duration: 3000, spawn: ['tentacle', 'tentacle'] }, { at: 0.25, action: 'enrage', mult: 1.25 }],
    ai: {
      kind: 'bossOctopus',
      slam: { windup: 800, zoneWidth: 520, power: 1.4, shockRadius: 320 },
      ink: { windup: 800, sprayMs: 600, range: 640, power: 0.6, darkMs: 2000, visionRadius: 0.35 },
    } },

  // ---- chapter 5: ice cave（design/09，12/2）----
  iceBat: { id: 'iceBat', name: '冰霜蝙蝠', hp: 130, atk: 30, def: 2, mdef: 4, element: 'water', exp: 44, gold: 24, speed: 175,
    w: 60, h: 46, color: 0x7fa8e8, behavior: 'flyer', attackRange: 85, windup: 450, attackCd: 1700, spriteH: 96 },
  skeletonSoldier: { id: 'skeletonSoldier', name: '骷髏兵', hp: 230, atk: 32, def: 6, mdef: 4, element: 'dark', exp: 48, gold: 26, speed: 80,
    w: 58, h: 84, color: 0xdedad0, behavior: 'reviver', attackRange: 85, windup: 450, attackCd: 1900, spriteH: 116,
    revive: { delay: 3000, pileHp: 90, fraction: 0.35 },
    ai: { kind: 'skeleton', blockChance: 0.2, blockMs: 600, blockFrontMult: 0.1, holyNoRevive: true } },
  iceSpirit: { id: 'iceSpirit', name: '冰靈', hp: 170, atk: 28, def: 3, mdef: 12, element: 'water', exp: 46, gold: 24, speed: 70,
    w: 56, h: 60, color: 0xa8e0f0, behavior: 'turret', attackRange: 420, windup: 500, attackCd: 2800, spriteH: 104,
    ai: { kind: 'frostCaster', keepDist: [200, 320], puffSpeed: 200, range: 260, radius: 70, power: 0.5, slow: 0.6, slowMs: 2000 } },
  // 冰布丁（美術 batch2 pudding_ice）：第 5 章的填充怪，命中減速。
  iceJelly: { id: 'iceJelly', name: '冰布丁', hp: 105, atk: 25, def: 2, mdef: 4, element: 'water', exp: 30, gold: 16, speed: 110,
    w: 46, h: 40, color: 0x8fd8f0, behavior: 'hopper', attackRange: 60, windup: 360, attackCd: 1400, spriteH: 76,
    ai: { kind: 'hopperStatus', status: 'slow', ms: 1500, mult: 0.7 } },
  // Boss：衝鋒（0.6 秒紅線，橫衝 600 px，閃避穿過；撞牆硬直 1.5 秒＝輸出時機）、砸地冰刺（前方 300 px，跳或退）。近身也用砸地。
  // HP 50% 怒吼：叫 2 隻骷髏兵＋房間轉黑暗；HP 20% 狂怒 ATK ×1.25。降級版用 boss lunger（同銀牙狼王，衝鋒可玩）。
  skeletonKnight: { id: 'skeletonKnight', name: '骷髏騎士', hp: 4600, atk: 36, def: 12, mdef: 10, element: 'dark', exp: 760, gold: 600, speed: 70,
    w: 150, h: 200, color: 0x5a6a9a, behavior: 'lunger', attackRange: 340, windup: 600, attackCd: 2000, boss: true, spriteH: 270,
    phases: [{ at: 0.5, action: 'summon', spawn: ['skeletonSoldier', 'skeletonSoldier'], dark: true }, { at: 0.2, action: 'enrage', mult: 1.25 }],
    ai: {
      kind: 'bossKnight',
      charge: { windup: 600, distance: 600, speedMult: 3, power: 1.5, wallStaggerMs: 1500 },
      slam: { windup: 640, reach: 300, power: 1.4 },
    } },

  // ---- chapter 6: iron factory（design/11，12/24）----
  // 全部 DEF ≤ 6（Boss 10）；`behavior` 是降級版（ai 沒實作時照它跑），`ai` 是完整行為。
  clockworkSoldier: { id: 'clockworkSoldier', name: '發條兵', hp: 250, atk: 34, def: 5, mdef: 6, element: 'neutral', exp: 52, gold: 28, speed: 85,
    w: 60, h: 86, color: 0xe0a243, behavior: 'melee', attackRange: 90, windup: 500, attackCd: 1900, spriteH: 118,
    ai: { kind: 'clockwork', attacksPerWind: 2, rewindMs: 1200, rewindMult: 1.3 } },
  bombRat: { id: 'bombRat', name: '炸彈鼠', hp: 70, atk: 30, def: 1, mdef: 2, element: 'fire', exp: 36, gold: 20, speed: 190,
    w: 54, h: 40, color: 0xff8a3b, behavior: 'melee', attackRange: 80, windup: 700, attackCd: 2000, spriteH: 72,
    ai: { kind: 'kamikaze', fuseMs: 700, radius: 100, power: 1.3, enemyMult: 3, fuseHurtMult: 2, armDist: 80 } },
  gearSentry: { id: 'gearSentry', name: '機關哨', hp: 160, atk: 30, def: 4, mdef: 8, element: 'neutral', exp: 46, gold: 24, speed: 0,
    w: 64, h: 110, color: 0x9fb0c6, behavior: 'turret', attackRange: 560, windup: 700, attackCd: 2600, spriteH: 150, volley: 1,
    ai: { kind: 'sentry', bulletSpeed: 420 } },
  // 油漬布丁：美術 batch16 是獨立一套圖（油膜已畫在圖裡），不加 tint。
  oilJelly: { id: 'oilJelly', name: '油漬布丁', hp: 120, atk: 27, def: 2, mdef: 4, element: 'neutral', exp: 32, gold: 18, speed: 110,
    w: 46, h: 40, color: 0x8a7aa8, behavior: 'hopper', attackRange: 60, windup: 360, attackCd: 1400, spriteH: 76,
    ai: { kind: 'hopperStatus', status: 'slow', ms: 1500, mult: 0.7 } },
  // 中 Boss：不設 boss:true（同狼王、巨鉗寄居蟹）。半血叫 2 隻炸彈鼠（血量不乘房間倍率）。
  clockworkCaptain: { id: 'clockworkCaptain', name: '發條隊長', hp: 900, atk: 36, def: 6, mdef: 8, element: 'neutral', exp: 180, gold: 100, speed: 120,
    w: 100, h: 140, color: 0xe0a243, behavior: 'lunger', attackRange: 320, windup: 620, attackCd: 2000, spriteH: 190,
    phases: [{ at: 0.5, action: 'summon', spawn: ['bombRat', 'bombRat'] }],
    ai: { kind: 'captain', miniBoss: true, stardust: 10, attacksPerWind: 3, rewindMs: 1000, rewindMult: 1.3 } },
  // Boss：活塞重擊（砸空卡住 1.5 秒、核心外露 ×1.5）＋蒸汽噴射；HP 50% 啟動輸送帶並叫 2 隻炸彈鼠，之後每砸一次反轉；HP 20% 狂怒。
  factoryCore: { id: 'factoryCore', name: '工廠總機', hp: 5200, atk: 38, def: 10, mdef: 12, element: 'neutral', exp: 900, gold: 700, speed: 40,
    w: 200, h: 220, color: 0x8a5fd0, behavior: 'bossGuardian', attackRange: 200, windup: 700, attackCd: 2100, boss: true, spriteH: 330,
    phases: [{ at: 0.5, action: 'summon', spawn: ['bombRat', 'bombRat'], conveyor: true }, { at: 0.2, action: 'enrage', mult: 1.25 }],
    ai: {
      kind: 'bossFactory',
      slam: { windup: 700, zoneWidth: 440, power: 1.5, shockRadius: 280, jamMs: 1500, jamMult: 1.5 },
      steam: { windup: 900, sprayMs: 500, range: 560, power: 0.7, slow: 0.6, slowMs: 1500, knockAfterActivate: 200 },
      reverseOnSlam: true,
    } },
};
