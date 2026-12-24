import type { RoomDef, RoomWaveDef, SpawnDef } from './types';

const sp = (enemy: string, side: 'left' | 'right', delay: number): SpawnDef => ({ enemy, side, delay });
const wave = (timeout: number, ...spawns: SpawnDef[]): RoomWaveDef => ({ spawns, timeout });

/**
 * 草原房間 v1（封測版）。一局 = 4 個戰鬥房（由 ROOM_POOL 以種子不重複抽出並隨機排序）+ Boss 房。
 * 每房 3 波；波次在前一波清完或 timeout 到時開始，所以最壞情況一房也有時間上限。
 * 房間編號越後面的槽位越難，數值放大見 RUN_RULES.roomScaling；房間本身不寫倍率。
 */
export const ROOMS: Record<string, RoomDef> = {
  meadow: {
    id: 'meadow', name: '草原小徑', scene: 'grassland', kind: 'combat', width: 1800, bg: 'bg_chapter1', bgGroundY: 528,
    waveSets: [
      [
        wave(12000, sp('jelly', 'right', 0), sp('jelly', 'right', 500), sp('jelly', 'left', 1200)),
        wave(14000, sp('jelly', 'right', 0), sp('bug', 'right', 600), sp('jelly', 'left', 1000), sp('jelly', 'left', 1600)),
        wave(16000, sp('bug', 'left', 0), sp('jelly', 'right', 400), sp('jelly', 'right', 800), sp('wolf', 'left', 2200)),
      ],
      [
        wave(12000, sp('jelly', 'left', 0), sp('jelly', 'left', 400), sp('bug', 'right', 1000)),
        wave(14000, sp('jelly', 'right', 0), sp('jelly', 'left', 300), sp('jelly', 'right', 900), sp('bug', 'left', 1800)),
        wave(16000, sp('wolf', 'right', 0), sp('jelly', 'left', 600), sp('jelly', 'left', 900), sp('bug', 'right', 2000)),
      ],
    ],
  },
  beetleNest: {
    id: 'beetleNest', name: '甲蟲巢', scene: 'grassland', kind: 'combat', width: 1700, bg: 'bg_chapter1', bgGroundY: 528, tint: 0xd8e8c0,
    waveSets: [
      [
        wave(14000, sp('bug', 'right', 0), sp('bug', 'left', 600), sp('jelly', 'right', 1400)),
        wave(16000, sp('bug', 'right', 0), sp('bug', 'right', 400), sp('bug', 'left', 1200), sp('jelly', 'left', 2000)),
        wave(18000, sp('bug', 'left', 0), sp('bug', 'right', 300), sp('fireJelly', 'right', 1500), sp('bug', 'left', 2400)),
      ],
      [
        wave(14000, sp('bug', 'left', 0), sp('jelly', 'right', 500), sp('bug', 'right', 1200)),
        wave(16000, sp('bug', 'right', 0), sp('bug', 'left', 200), sp('jelly', 'left', 1400), sp('jelly', 'right', 1800)),
        wave(18000, sp('bug', 'right', 0), sp('bug', 'left', 400), sp('bug', 'right', 1600), sp('wolf', 'left', 2600)),
      ],
    ],
  },
  wolfAmbush: {
    id: 'wolfAmbush', name: '狼群突襲', scene: 'grassland', kind: 'combat', width: 2000, bg: 'bg_chapter1', bgGroundY: 528, tint: 0xb8c4e8,
    waveSets: [
      [
        wave(12000, sp('wolf', 'right', 0), sp('wolf', 'left', 900)),
        wave(14000, sp('wolf', 'right', 0), sp('jelly', 'left', 400), sp('wolf', 'left', 1600)),
        wave(24000, sp('wolfKing', 'right', 0)),
      ],
      [
        wave(12000, sp('wolf', 'left', 0), sp('jelly', 'right', 600), sp('wolf', 'right', 1400)),
        wave(14000, sp('wolf', 'right', 0), sp('bug', 'left', 1200), sp('wolf', 'left', 1600)),
        wave(24000, sp('wolfKing', 'left', 0)),
      ],
    ],
  },
  emberField: {
    id: 'emberField', name: '餘燼草地', scene: 'grassland', kind: 'combat', width: 1800, bg: 'bg_chapter1', bgGroundY: 528, tint: 0xffb488,
    waveSets: [
      [
        wave(12000, sp('fireJelly', 'right', 0), sp('jelly', 'left', 500), sp('fireJelly', 'left', 1200)),
        wave(14000, sp('fireJelly', 'right', 0), sp('fireJelly', 'right', 400), sp('jelly', 'left', 1000), sp('bug', 'left', 1800)),
        wave(16000, sp('fireJelly', 'left', 0), sp('fireJelly', 'right', 300), sp('fireJelly', 'right', 600), sp('wolf', 'left', 2000), sp('jelly', 'right', 2600)),
      ],
      [
        wave(12000, sp('jelly', 'right', 0), sp('fireJelly', 'left', 400), sp('jelly', 'left', 1000), sp('fireJelly', 'right', 1600)),
        wave(14000, sp('fireJelly', 'left', 0), sp('bug', 'right', 500), sp('fireJelly', 'right', 1200), sp('fireJelly', 'left', 2200)),
        wave(16000, sp('fireJelly', 'right', 0), sp('fireJelly', 'left', 0), sp('nightWolf', 'right', 1500), sp('jelly', 'left', 2400)),
      ],
    ],
  },
  jellyThrone: {
    id: 'jellyThrone', name: '果凍王的王座', scene: 'grassland', kind: 'boss', width: 1600, bg: 'bg_chapter1', bgGroundY: 528, tint: 0xf0c8d8,
    waveSets: [
      [
        wave(0, sp('jellyKing', 'right', 600)),
        // Boss adds: start on a timer, not on clear (the boss is still alive).
        wave(0, sp('jelly', 'left', 15000), sp('jelly', 'left', 15400), sp('fireJelly', 'right', 30000), sp('fireJelly', 'left', 30400)),
      ],
    ],
  },

  // ---- 蘑菇森林（封測 2 第 2 章；敵人與美術已存在）----
  mistTrail: {
    id: 'mistTrail', name: '迷霧小徑', scene: 'mistForest', kind: 'combat', width: 1800, bg: 'bg_chapter2', bgGroundY: 546,
    waveSets: [
      [
        wave(12000, sp('bee', 'right', 0), sp('bee', 'right', 500), sp('jelly', 'left', 1200)),
        wave(14000, sp('bee', 'right', 0), sp('bee', 'left', 400), sp('flower', 'right', 1200), sp('bee', 'left', 2000)),
        wave(16000, sp('flower', 'left', 0), sp('bee', 'right', 500), sp('bee', 'right', 800), sp('mushroom', 'left', 2200)),
      ],
      [
        wave(12000, sp('bee', 'left', 0), sp('bee', 'right', 400), sp('bug', 'right', 1200)),
        wave(14000, sp('flower', 'right', 0), sp('bee', 'left', 600), sp('bee', 'left', 900), sp('bee', 'right', 1800)),
        wave(16000, sp('mushroom', 'right', 0), sp('bee', 'left', 400), sp('bee', 'left', 700), sp('flower', 'right', 2000)),
      ],
    ],
  },
  // 12/2：毒布丁（pudding_poison）放進孢子窪地，各換掉 1 隻蜜蜂，強度不變。
  sporeHollow: {
    id: 'sporeHollow', name: '孢子窪地', scene: 'mistForest', kind: 'combat', width: 1700, bg: 'bg_chapter2', bgGroundY: 546, tint: 0xbfe6d8,
    waveSets: [
      [
        wave(14000, sp('mushroom', 'right', 0), sp('poisonJelly', 'left', 600), sp('mushroom', 'left', 1600)),
        wave(16000, sp('mushroom', 'right', 0), sp('mushroom', 'left', 300), sp('bee', 'right', 1200), sp('poisonJelly', 'left', 1500)),
        wave(18000, sp('mushroom', 'right', 0), sp('flower', 'left', 400), sp('mushroom', 'left', 1600), sp('bee', 'right', 2400)),
      ],
      [
        wave(14000, sp('mushroom', 'left', 0), sp('mushroom', 'right', 400), sp('bee', 'right', 1200)),
        wave(16000, sp('flower', 'right', 0), sp('mushroom', 'left', 500), sp('mushroom', 'right', 1400), sp('bee', 'left', 2200)),
        wave(18000, sp('mushroom', 'right', 0), sp('mushroom', 'left', 0), sp('bee', 'right', 1200), sp('poisonJelly', 'left', 1500), sp('flower', 'right', 2600)),
      ],
    ],
  },
  thornGarden: {
    id: 'thornGarden', name: '荊棘花園', scene: 'mistForest', kind: 'combat', width: 2000, bg: 'bg_chapter2', bgGroundY: 546, tint: 0xd8c0e8,
    waveSets: [
      [
        wave(14000, sp('flower', 'right', 0), sp('flower', 'left', 0), sp('bee', 'right', 1000)),
        wave(16000, sp('flower', 'right', 0), sp('bee', 'left', 500), sp('bee', 'left', 800), sp('mushroom', 'right', 1800)),
        wave(18000, sp('flower', 'left', 0), sp('flower', 'right', 300), sp('bee', 'right', 1200), sp('bee', 'left', 1500), sp('nightWolf', 'right', 2600)),
      ],
      [
        wave(14000, sp('flower', 'left', 0), sp('bee', 'right', 400), sp('bee', 'right', 700)),
        wave(16000, sp('flower', 'right', 0), sp('flower', 'left', 400), sp('mushroom', 'left', 1400), sp('bee', 'right', 2000)),
        wave(18000, sp('flower', 'right', 0), sp('bee', 'left', 300), sp('bee', 'left', 600), sp('mushroom', 'right', 1600), sp('nightWolf', 'left', 2600)),
      ],
    ],
  },
  wolfDen: {
    id: 'wolfDen', name: '夜狼巢穴', scene: 'mistForest', kind: 'combat', width: 2000, bg: 'bg_chapter2', bgGroundY: 546, tint: 0x9aa8d0,
    waveSets: [
      [
        wave(12000, sp('nightWolf', 'right', 0), sp('bee', 'left', 600), sp('nightWolf', 'left', 1400)),
        wave(14000, sp('nightWolf', 'right', 0), sp('nightWolf', 'left', 300), sp('mushroom', 'right', 1500), sp('bee', 'left', 2200)),
        wave(16000, sp('nightWolf', 'right', 0), sp('nightWolf', 'right', 400), sp('nightWolf', 'left', 800), sp('flower', 'left', 2000)),
      ],
      [
        wave(12000, sp('nightWolf', 'left', 0), sp('nightWolf', 'right', 800), sp('bee', 'right', 1600)),
        wave(14000, sp('mushroom', 'right', 0), sp('nightWolf', 'left', 500), sp('nightWolf', 'right', 1300), sp('bee', 'left', 2000)),
        wave(16000, sp('nightWolf', 'right', 0), sp('nightWolf', 'left', 300), sp('bee', 'right', 1000), sp('bee', 'left', 1300), sp('nightWolf', 'right', 2400)),
      ],
    ],
  },
  heartOfTheWood: {
    id: 'heartOfTheWood', name: '古樹之心', scene: 'mistForest', kind: 'boss', width: 1600, bg: 'bg_chapter2', bgGroundY: 546, tint: 0xa8bcc8,
    waveSets: [
      [
        wave(0, sp('treant', 'right', 800)),
        wave(0, sp('bee', 'left', 15000), sp('bee', 'left', 15300), sp('flower', 'left', 30000), sp('bee', 'right', 45000), sp('bee', 'right', 45300)),
      ],
    ],
  },

  // ---- 沙漠遺跡（封測 2 第 3 章，11/1 凍結）----
  // 房間主題：沙丘教潛行竄出、仙人掌練走位與掩體、墓廳教「打碎繃帶堆」、蟹灘教繞背。
  sandDune: {
    id: 'sandDune', name: '流沙沙丘', scene: 'desertRuins', kind: 'combat', width: 1900, bg: 'bg_chapter3', bgGroundY: 420,
    waveSets: [
      [
        wave(13000, sp('sandworm', 'right', 0), sp('sandworm', 'left', 800), sp('bug', 'right', 1600)),
        wave(15000, sp('sandworm', 'right', 0), sp('sandworm', 'right', 400), sp('sandCrab', 'left', 1200)),
        wave(17000, sp('sandworm', 'left', 0), sp('sandworm', 'right', 300), sp('cactusTurret', 'right', 900), sp('sandworm', 'left', 2200)),
      ],
      [
        wave(13000, sp('sandworm', 'left', 0), sp('bug', 'right', 500), sp('sandworm', 'right', 1300)),
        wave(15000, sp('sandworm', 'right', 0), sp('sandworm', 'left', 300), sp('sandworm', 'left', 900), sp('mummy', 'right', 2000)),
        wave(17000, sp('sandCrab', 'right', 0), sp('sandworm', 'left', 600), sp('sandworm', 'right', 1200), sp('sandworm', 'left', 2400)),
      ],
    ],
  },
  cactusGrove: {
    id: 'cactusGrove', name: '仙人掌林', scene: 'desertRuins', kind: 'combat', width: 2000, bg: 'bg_chapter3', bgGroundY: 420, tint: 0xf0dca8,
    waveSets: [
      [
        wave(15000, sp('cactusTurret', 'right', 0), sp('cactusTurret', 'left', 0), sp('sandworm', 'right', 1200)),
        wave(17000, sp('cactusTurret', 'right', 0), sp('sandCrab', 'left', 600), sp('sandworm', 'right', 1500), sp('sandworm', 'left', 2200)),
        wave(19000, sp('cactusTurret', 'left', 0), sp('cactusTurret', 'right', 300), sp('mummy', 'right', 1200), sp('sandworm', 'left', 2000), sp('sandCrab', 'right', 2800)),
      ],
      [
        wave(15000, sp('cactusTurret', 'left', 0), sp('sandworm', 'right', 500), sp('sandworm', 'right', 900)),
        wave(17000, sp('cactusTurret', 'right', 0), sp('cactusTurret', 'left', 400), sp('mummy', 'left', 1400), sp('sandworm', 'right', 2200)),
        wave(19000, sp('cactusTurret', 'right', 0), sp('sandCrab', 'left', 400), sp('sandCrab', 'left', 800), sp('sandworm', 'right', 1800), sp('cactusTurret', 'left', 2600)),
      ],
    ],
  },
  tombHall: {
    id: 'tombHall', name: '陵墓長廊', scene: 'desertRuins', kind: 'combat', width: 1800, bg: 'bg_chapter3', bgGroundY: 420, tint: 0xc8b8d8,
    waveSets: [
      [
        wave(15000, sp('mummy', 'right', 0), sp('mummy', 'left', 700), sp('sandworm', 'right', 1600)),
        wave(17000, sp('mummy', 'right', 0), sp('mummy', 'right', 400), sp('cactusTurret', 'left', 1200), sp('sandworm', 'left', 2000)),
        wave(19000, sp('mummy', 'left', 0), sp('mummy', 'right', 300), sp('mummy', 'right', 600), sp('sandCrab', 'left', 2000), sp('nightWolf', 'right', 2800)),
      ],
      [
        wave(15000, sp('mummy', 'left', 0), sp('sandworm', 'right', 600), sp('mummy', 'right', 1400)),
        wave(17000, sp('mummy', 'right', 0), sp('mummy', 'left', 300), sp('sandCrab', 'right', 1500), sp('sandworm', 'left', 2200)),
        wave(19000, sp('mummy', 'right', 0), sp('mummy', 'left', 0), sp('cactusTurret', 'right', 1000), sp('mummy', 'left', 1800), sp('nightWolf', 'right', 2600)),
      ],
    ],
  },
  crabShore: {
    id: 'crabShore', name: '乾河蟹灘', scene: 'desertRuins', kind: 'combat', width: 2000, bg: 'bg_chapter3', bgGroundY: 420, tint: 0xf8c8a0,
    waveSets: [
      [
        wave(14000, sp('sandCrab', 'right', 0), sp('sandCrab', 'left', 800), sp('sandworm', 'right', 1600)),
        wave(16000, sp('sandCrab', 'right', 0), sp('sandCrab', 'right', 400), sp('cactusTurret', 'left', 1200), sp('sandworm', 'left', 2000)),
        wave(18000, sp('sandCrab', 'left', 0), sp('sandCrab', 'right', 300), sp('mummy', 'right', 1200), sp('sandCrab', 'left', 2000), sp('sandworm', 'right', 2600)),
      ],
      [
        wave(14000, sp('sandCrab', 'left', 0), sp('sandworm', 'right', 500), sp('sandCrab', 'right', 1300)),
        wave(16000, sp('sandCrab', 'right', 0), sp('sandCrab', 'left', 300), sp('mummy', 'left', 1400), sp('sandworm', 'right', 2200)),
        wave(18000, sp('sandCrab', 'right', 0), sp('sandCrab', 'left', 0), sp('cactusTurret', 'right', 1000), sp('sandworm', 'left', 1800), sp('sandCrab', 'right', 2600)),
      ],
    ],
  },
  guardianAltar: {
    id: 'guardianAltar', name: '守衛的祭壇', scene: 'desertRuins', kind: 'boss', width: 1600, bg: 'bg_chapter3_boss', bgGroundY: 420, tint: 0xe8d0a8,
    waveSets: [
      [
        wave(0, sp('ruinGuardian', 'right', 800)),
        // 定時加小怪；HP 50% 的石化階段另由 ENEMIES.ruinGuardian.phases 召 2 木乃伊。
        wave(0, sp('sandworm', 'left', 20000), sp('sandworm', 'left', 20400), sp('cactusTurret', 'left', 40000), sp('sandworm', 'right', 60000), sp('sandworm', 'right', 60400)),
      ],
    ],
  },

  // ---- 第 4 章 海岸船塢（design/09，12/2）----
  // 房間主題：棧道教縮殼與繞背、甲板教躲炸彈（看地上紅圈，只看 x）、潮池教「水面冒泡＝觸手」、沉船堆是中 Boss 巨鉗寄居蟹。
  // 水面區用 x 區間；觸手的 side 只決定從哪一側最近的水面冒出（程式部）。
  pierWalk: {
    id: 'pierWalk', name: '木棧道', scene: 'harborDock', kind: 'combat', width: 1900, bg: 'bg_chapter4', bgGroundY: 420,
    features: { water: [{ x0: 1300, x1: 1500 }] },
    waveSets: [
      [
        wave(14000, sp('hermitCrab', 'right', 0), sp('hermitCrab', 'left', 700), sp('pirateParrot', 'right', 1400)),
        wave(16000, sp('hermitCrab', 'right', 0), sp('pirateParrot', 'left', 400), sp('hermitCrab', 'right', 1200), sp('pirateParrot', 'left', 2000)),
        wave(18000, sp('hermitCrab', 'left', 0), sp('hermitCrab', 'right', 300), sp('pirateParrot', 'right', 1200), sp('pirateParrot', 'left', 1800), sp('tentacle', 'right', 2600)),
      ],
      [
        wave(14000, sp('pirateParrot', 'right', 0), sp('hermitCrab', 'left', 500), sp('hermitCrab', 'right', 1200)),
        wave(16000, sp('hermitCrab', 'right', 0), sp('hermitCrab', 'left', 300), sp('pirateParrot', 'right', 1400), sp('pirateParrot', 'left', 2000)),
        wave(18000, sp('pirateParrot', 'left', 0), sp('pirateParrot', 'right', 400), sp('hermitCrab', 'right', 1200), sp('hermitCrab', 'left', 1800), sp('tentacle', 'right', 2400)),
      ],
    ],
  },
  parrotDeck: {
    id: 'parrotDeck', name: '海盜甲板', scene: 'harborDock', kind: 'combat', width: 2000, bg: 'bg_chapter4', bgGroundY: 420, tint: 0xf0d8b8,
    waveSets: [
      [
        wave(14000, sp('pirateParrot', 'right', 0), sp('pirateParrot', 'left', 800), sp('hermitCrab', 'right', 1400)),
        wave(16000, sp('pirateParrot', 'right', 0), sp('pirateParrot', 'right', 400), sp('hermitCrab', 'left', 1200), sp('pirateParrot', 'left', 2000)),
        wave(18000, sp('pirateParrot', 'left', 0), sp('pirateParrot', 'right', 300), sp('hermitCrab', 'right', 1000), sp('pirateParrot', 'left', 1800), sp('hermitCrab', 'right', 2600)),
      ],
      [
        wave(14000, sp('pirateParrot', 'left', 0), sp('hermitCrab', 'right', 500), sp('pirateParrot', 'right', 1300)),
        wave(16000, sp('hermitCrab', 'right', 0), sp('pirateParrot', 'left', 300), sp('pirateParrot', 'right', 1400), sp('hermitCrab', 'left', 2200)),
        wave(18000, sp('pirateParrot', 'right', 0), sp('pirateParrot', 'left', 0), sp('hermitCrab', 'right', 1000), sp('pirateParrot', 'left', 1800), sp('hermitCrab', 'right', 2600)),
      ],
    ],
  },
  tidePool: {
    id: 'tidePool', name: '潮池', scene: 'harborDock', kind: 'combat', width: 2000, bg: 'bg_chapter4', bgGroundY: 420, tint: 0xc8e0f0,
    features: { water: [{ x0: 300, x1: 700 }, { x0: 1300, x1: 1700 }] },
    waveSets: [
      [
        wave(15000, sp('tentacle', 'right', 0), sp('hermitCrab', 'left', 600), sp('hermitCrab', 'right', 1400)),
        wave(17000, sp('tentacle', 'left', 0), sp('tentacle', 'right', 400), sp('pirateParrot', 'right', 1200), sp('hermitCrab', 'left', 2000)),
        wave(19000, sp('tentacle', 'right', 0), sp('hermitCrab', 'left', 300), sp('hermitCrab', 'right', 1000), sp('pirateParrot', 'left', 1800), sp('tentacle', 'left', 2400)),
      ],
      [
        wave(15000, sp('hermitCrab', 'right', 0), sp('tentacle', 'left', 500), sp('pirateParrot', 'right', 1300)),
        wave(17000, sp('tentacle', 'right', 0), sp('hermitCrab', 'left', 300), sp('hermitCrab', 'right', 1400), sp('tentacle', 'left', 2200)),
        wave(19000, sp('tentacle', 'left', 0), sp('tentacle', 'right', 0), sp('pirateParrot', 'right', 1000), sp('hermitCrab', 'left', 1800), sp('pirateParrot', 'right', 2600)),
      ],
    ],
  },
  // 第 3 波固定是中 Boss；房池 4 間每局都會抽到，所以每局必遇一次（槽位隨機）。
  wreckYard: {
    id: 'wreckYard', name: '沉船堆', scene: 'harborDock', kind: 'combat', width: 2000, bg: 'bg_chapter4', bgGroundY: 420, tint: 0xd8c8b8,
    features: { water: [{ x0: 1400, x1: 1800 }] },
    waveSets: [
      [
        wave(15000, sp('hermitCrab', 'right', 0), sp('pirateParrot', 'left', 600), sp('tentacle', 'right', 1400)),
        wave(17000, sp('hermitCrab', 'right', 0), sp('hermitCrab', 'left', 400), sp('pirateParrot', 'right', 1200), sp('pirateParrot', 'left', 2000)),
        wave(24000, sp('hermitKing', 'right', 0), sp('pirateParrot', 'left', 1500), sp('hermitCrab', 'left', 2800)),
      ],
      [
        wave(15000, sp('pirateParrot', 'right', 0), sp('hermitCrab', 'left', 500), sp('hermitCrab', 'right', 1200)),
        wave(17000, sp('tentacle', 'right', 0), sp('hermitCrab', 'left', 300), sp('pirateParrot', 'right', 1400), sp('hermitCrab', 'left', 2200)),
        wave(24000, sp('hermitKing', 'left', 0), sp('pirateParrot', 'right', 1500), sp('tentacle', 'right', 2800)),
      ],
    ],
  },
  octopusPier: {
    id: 'octopusPier', name: '章魚棧橋', scene: 'harborDock', kind: 'boss', width: 1600, bg: 'bg_chapter4', bgGroundY: 420, tint: 0xb8c8e0,
    features: { water: [{ x0: 1150, x1: 1600 }, { x0: 0, x1: 250 }] },
    waveSets: [
      [
        wave(0, sp('dockOctopus', 'right', 800)),
        // 定時加小怪；HP 50% 潛水階段另由 ENEMIES.dockOctopus.phases 叫 2 條觸手。
        wave(0, sp('pirateParrot', 'left', 20000), sp('hermitCrab', 'left', 40000), sp('pirateParrot', 'left', 60000), sp('pirateParrot', 'right', 60400)),
      ],
    ],
  },

  // ---- 第 5 章 雪山水晶冰洞（design/09，12/2）----
  // 房間主題：迴廊熱身（冰布丁、蝙蝠）、骨窟教「打碎骨堆」（黑暗房）、冰湖教滑冰面＋冰霧減速、地道綜合（黑暗＋滑冰）。
  crystalGallery: {
    id: 'crystalGallery', name: '水晶迴廊', scene: 'iceCave', kind: 'combat', width: 1900, bg: 'bg_chapter5', bgGroundY: 420,
    waveSets: [
      [
        wave(14000, sp('iceJelly', 'right', 0), sp('iceJelly', 'left', 400), sp('iceBat', 'right', 1200)),
        wave(16000, sp('iceBat', 'right', 0), sp('iceJelly', 'left', 300), sp('skeletonSoldier', 'right', 1200), sp('iceJelly', 'left', 2000)),
        wave(18000, sp('iceBat', 'left', 0), sp('iceBat', 'right', 300), sp('skeletonSoldier', 'right', 1000), sp('iceJelly', 'left', 1800), sp('iceJelly', 'right', 2400)),
      ],
      [
        wave(14000, sp('iceBat', 'right', 0), sp('iceJelly', 'left', 500), sp('iceJelly', 'right', 1000)),
        wave(16000, sp('skeletonSoldier', 'right', 0), sp('iceJelly', 'left', 300), sp('iceBat', 'right', 1300), sp('iceJelly', 'left', 2000)),
        wave(18000, sp('iceBat', 'left', 0), sp('iceBat', 'right', 0), sp('skeletonSoldier', 'left', 1000), sp('iceJelly', 'right', 1800), sp('iceSpirit', 'right', 2600)),
      ],
    ],
  },
  boneCrypt: {
    id: 'boneCrypt', name: '地下骨窟', scene: 'iceCave', kind: 'combat', width: 1800, bg: 'bg_chapter5', bgGroundY: 420, tint: 0xc0c8e0,
    features: { dark: { vision: 0.55 } },
    waveSets: [
      [
        wave(15000, sp('skeletonSoldier', 'right', 0), sp('skeletonSoldier', 'left', 700), sp('iceBat', 'right', 1500)),
        wave(17000, sp('skeletonSoldier', 'right', 0), sp('skeletonSoldier', 'right', 400), sp('iceJelly', 'left', 1200), sp('iceBat', 'left', 2000)),
        wave(19000, sp('skeletonSoldier', 'left', 0), sp('skeletonSoldier', 'right', 300), sp('iceJelly', 'right', 700), sp('iceBat', 'left', 2000), sp('iceBat', 'right', 2800)),
      ],
      [
        wave(15000, sp('skeletonSoldier', 'left', 0), sp('iceJelly', 'right', 500), sp('skeletonSoldier', 'right', 1300)),
        wave(17000, sp('skeletonSoldier', 'right', 0), sp('skeletonSoldier', 'left', 300), sp('iceBat', 'right', 1400), sp('iceJelly', 'left', 2200)),
        wave(19000, sp('skeletonSoldier', 'right', 0), sp('skeletonSoldier', 'left', 0), sp('iceBat', 'right', 1000), sp('iceJelly', 'left', 1800), sp('iceBat', 'right', 2600)),
      ],
    ],
  },
  frostLake: {
    id: 'frostLake', name: '冰湖', scene: 'iceCave', kind: 'combat', width: 2000, bg: 'bg_chapter5', bgGroundY: 420, tint: 0xd0e8f8,
    features: { ice: [{ x0: 500, x1: 1500 }] },
    waveSets: [
      [
        wave(14000, sp('iceSpirit', 'right', 0), sp('iceBat', 'left', 600), sp('iceJelly', 'right', 1200)),
        wave(16000, sp('iceSpirit', 'left', 0), sp('iceBat', 'right', 400), sp('iceBat', 'left', 1200), sp('iceJelly', 'right', 2000)),
        wave(18000, sp('iceSpirit', 'right', 0), sp('iceSpirit', 'left', 300), sp('skeletonSoldier', 'right', 1000), sp('iceBat', 'left', 1800), sp('iceBat', 'right', 2600)),
      ],
      [
        wave(14000, sp('iceBat', 'right', 0), sp('iceSpirit', 'left', 500), sp('iceJelly', 'right', 1300)),
        wave(16000, sp('iceSpirit', 'right', 0), sp('iceJelly', 'left', 300), sp('iceBat', 'right', 1400), sp('skeletonSoldier', 'left', 2200)),
        wave(18000, sp('iceSpirit', 'left', 0), sp('iceBat', 'right', 0), sp('iceBat', 'left', 1000), sp('skeletonSoldier', 'right', 1800), sp('iceSpirit', 'right', 2600)),
      ],
    ],
  },
  kingsTunnel: {
    id: 'kingsTunnel', name: '舊王都地道', scene: 'iceCave', kind: 'combat', width: 2000, bg: 'bg_chapter5', bgGroundY: 420, tint: 0xb0b8d8,
    features: { dark: { vision: 0.58 }, ice: [{ x0: 1200, x1: 1600 }] },
    waveSets: [
      [
        wave(15000, sp('skeletonSoldier', 'right', 0), sp('iceSpirit', 'left', 600), sp('iceBat', 'right', 1400)),
        wave(17000, sp('skeletonSoldier', 'right', 0), sp('iceBat', 'left', 300), sp('iceBat', 'right', 1200), sp('iceJelly', 'left', 2000)),
        wave(19000, sp('skeletonSoldier', 'left', 0), sp('skeletonSoldier', 'right', 300), sp('iceSpirit', 'right', 1000), sp('iceBat', 'left', 1800), sp('iceJelly', 'right', 2600)),
      ],
      [
        wave(15000, sp('iceBat', 'left', 0), sp('skeletonSoldier', 'right', 500), sp('iceJelly', 'right', 1200)),
        wave(17000, sp('skeletonSoldier', 'right', 0), sp('iceSpirit', 'left', 300), sp('skeletonSoldier', 'left', 1400), sp('iceBat', 'right', 2200)),
        wave(19000, sp('skeletonSoldier', 'right', 0), sp('skeletonSoldier', 'left', 0), sp('iceBat', 'right', 1000), sp('iceSpirit', 'left', 1800), sp('iceBat', 'right', 2600)),
      ],
    ],
  },
  knightGate: {
    id: 'knightGate', name: '騎士之門', scene: 'iceCave', kind: 'boss', width: 1600, bg: 'bg_chapter5', bgGroundY: 420, tint: 0xc8d0e8,
    waveSets: [
      [
        wave(0, sp('skeletonKnight', 'right', 800)),
        // 定時加小怪；HP 50% 怒吼另由 ENEMIES.skeletonKnight.phases 叫 2 隻骷髏兵並轉黑暗房。
        wave(0, sp('iceBat', 'left', 20000), sp('iceBat', 'left', 20400), sp('iceSpirit', 'left', 40000), sp('iceBat', 'right', 60000), sp('iceBat', 'right', 60400)),
      ],
    ],
  },

  // ---- chapter 6: iron factory（design/11 §2，12/24）。地形只看 x；輸送帶離入口 ≥ 300、離兩端 ≥ 250，蒸汽閥不與輸送帶重疊。----
  assemblyLine: {
    id: 'assemblyLine', name: '裝配線', scene: 'ironFactory', kind: 'combat', width: 1900, bg: 'bg_chapter6', bgGroundY: 420,
    features: { conveyor: [{ x0: 700, x1: 1300, dir: 1, speed: 70 }] },
    waveSets: [
      [
        wave(14000, sp('clockworkSoldier', 'right', 0), sp('oilJelly', 'left', 500), sp('oilJelly', 'right', 1200)),
        wave(16000, sp('clockworkSoldier', 'right', 0), sp('clockworkSoldier', 'left', 400), sp('oilJelly', 'right', 1200), sp('bombRat', 'left', 2000)),
        wave(18000, sp('clockworkSoldier', 'left', 0), sp('oilJelly', 'right', 300), sp('bombRat', 'right', 1000), sp('clockworkSoldier', 'right', 1800), sp('oilJelly', 'left', 2400)),
      ],
      [
        wave(14000, sp('oilJelly', 'right', 0), sp('clockworkSoldier', 'left', 500), sp('oilJelly', 'right', 1000)),
        wave(16000, sp('clockworkSoldier', 'right', 0), sp('oilJelly', 'left', 300), sp('clockworkSoldier', 'left', 1300), sp('oilJelly', 'right', 2000)),
        wave(18000, sp('bombRat', 'left', 0), sp('clockworkSoldier', 'right', 300), sp('oilJelly', 'left', 1000), sp('clockworkSoldier', 'right', 1800), sp('bombRat', 'right', 2600)),
      ],
    ],
  },
  boilerRoom: {
    id: 'boilerRoom', name: '鍋爐房', scene: 'ironFactory', kind: 'combat', width: 1800, bg: 'bg_chapter6', bgGroundY: 420,
    features: { vents: [{ x: 1000, offMs: 2500, warnMs: 600, onMs: 500, width: 70, power: 1.0, enemyMult: 4 }] },
    waveSets: [
      [
        wave(15000, sp('gearSentry', 'right', 0), sp('clockworkSoldier', 'left', 600), sp('oilJelly', 'right', 1400)),
        wave(17000, sp('clockworkSoldier', 'right', 0), sp('clockworkSoldier', 'left', 400), sp('gearSentry', 'right', 1200), sp('oilJelly', 'left', 2000)),
        wave(19000, sp('gearSentry', 'left', 0), sp('clockworkSoldier', 'right', 300), sp('bombRat', 'right', 1000), sp('clockworkSoldier', 'left', 1800), sp('oilJelly', 'right', 2600)),
      ],
      [
        wave(15000, sp('clockworkSoldier', 'left', 0), sp('gearSentry', 'right', 500), sp('oilJelly', 'left', 1200)),
        wave(17000, sp('gearSentry', 'left', 0), sp('clockworkSoldier', 'right', 300), sp('bombRat', 'right', 1400), sp('oilJelly', 'left', 2200)),
        wave(19000, sp('clockworkSoldier', 'right', 0), sp('gearSentry', 'right', 300), sp('clockworkSoldier', 'left', 1000), sp('oilJelly', 'left', 1800), sp('bombRat', 'right', 2600)),
      ],
    ],
  },
  scrapYard: {
    id: 'scrapYard', name: '廢鐵場', scene: 'ironFactory', kind: 'combat', width: 2000, bg: 'bg_chapter6', bgGroundY: 420,
    waveSets: [
      [
        wave(15000, sp('bombRat', 'right', 0), sp('oilJelly', 'left', 500), sp('clockworkSoldier', 'right', 1200)),
        wave(17000, sp('clockworkSoldier', 'right', 0), sp('bombRat', 'left', 400), sp('oilJelly', 'right', 1200), sp('clockworkSoldier', 'left', 2000)),
        wave(24000, sp('clockworkCaptain', 'right', 0), sp('oilJelly', 'left', 1500)),
      ],
      [
        wave(15000, sp('bombRat', 'left', 0), sp('oilJelly', 'right', 500), sp('clockworkSoldier', 'left', 1200)),
        wave(17000, sp('clockworkSoldier', 'left', 0), sp('bombRat', 'right', 400), sp('oilJelly', 'left', 1200), sp('clockworkSoldier', 'right', 2000)),
        wave(24000, sp('clockworkCaptain', 'left', 0), sp('oilJelly', 'right', 1500)),
      ],
    ],
  },
  pressHall: {
    id: 'pressHall', name: '沖壓廳', scene: 'ironFactory', kind: 'combat', width: 2000, bg: 'bg_chapter6', bgGroundY: 420,
    features: { conveyor: [{ x0: 600, x1: 1000, dir: -1, speed: 70 }], vents: [{ x: 1400, offMs: 2500, warnMs: 600, onMs: 500, width: 70, power: 1.0, enemyMult: 4 }] },
    waveSets: [
      [
        wave(15000, sp('clockworkSoldier', 'right', 0), sp('bombRat', 'left', 600), sp('oilJelly', 'right', 1400)),
        wave(17000, sp('gearSentry', 'right', 0), sp('clockworkSoldier', 'left', 300), sp('oilJelly', 'right', 1200), sp('bombRat', 'left', 2000)),
        wave(19000, sp('clockworkSoldier', 'left', 0), sp('clockworkSoldier', 'right', 300), sp('gearSentry', 'right', 1000), sp('bombRat', 'left', 1800), sp('oilJelly', 'right', 2600)),
      ],
      [
        wave(15000, sp('clockworkSoldier', 'left', 0), sp('bombRat', 'right', 600), sp('oilJelly', 'left', 1400)),
        wave(17000, sp('gearSentry', 'left', 0), sp('clockworkSoldier', 'right', 300), sp('oilJelly', 'left', 1200), sp('bombRat', 'right', 2000)),
        wave(19000, sp('clockworkSoldier', 'right', 0), sp('clockworkSoldier', 'left', 300), sp('gearSentry', 'left', 1000), sp('bombRat', 'right', 1800), sp('oilJelly', 'left', 2600)),
      ],
    ],
  },
  coreChamber: {
    id: 'coreChamber', name: '總機核心室', scene: 'ironFactory', kind: 'boss', width: 1600, bg: 'bg_chapter6', bgGroundY: 420,
    // 輸送帶 Boss 半血才啟動（ENEMIES.factoryCore.phases 的 conveyor 旗標）。
    features: { conveyor: [{ x0: 500, x1: 1100, dir: 1, speed: 70, startsOff: true }] },
    waveSets: [
      [
        wave(0, sp('factoryCore', 'right', 800)),
        wave(0, sp('bombRat', 'left', 20000), sp('clockworkSoldier', 'left', 40000), sp('bombRat', 'left', 60000), sp('bombRat', 'right', 60400)),
      ],
    ],
  },
};

/** 第 1 章房池（封測 1 相容名）。 */
export const ROOM_POOL = ['meadow', 'beetleNest', 'wolfAmbush', 'emberField'];
export const BOSS_ROOM = 'jellyThrone';
