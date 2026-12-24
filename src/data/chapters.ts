import type { ChapterDef, RunStageDef } from './types';
import { BOSS_ROOM, ROOM_POOL } from './rooms';

/**
 * 章／關表（11/1 製作部凍結格式，見 design/07 §9）。封測 2 每章只有一關 `<chapter>-3`（4 房 + Boss）；
 * 正式版把 `-1`、`-2` 插到 stages 前面，關 id 與房間 id 不改，存檔沿用。
 * 解鎖：前一章 Boss 首殺（progress.bossFirstKills）。已解鎖的章可直接選擇開局（罐子 11/1）。
 */
export const CHAPTERS: Record<string, ChapterDef> = {
  grassland: { id: 'grassland', order: 1, name: '果凍草原', bg: 'bg_chapter1', stages: ['grassland-3'], bossTrack: 'boss_pudding', desc: '王都郊外，發狂的果凍怪與野狼。', music: 'field', ambience: 'amb_ch1_grassland' },
  mistForest: { id: 'mistForest', order: 2, name: '蘑菇森林', bg: 'bg_chapter2', stages: ['mistForest-3'], unlock: { bossKill: 'jellyKing' }, bossTrack: 'boss_treant', desc: '紫霧籠罩的林間，飛行的蜜蜂與毒蘑菇。', music: 'forest', ambience: 'amb_ch2_forest' },
  desertRuins: { id: 'desertRuins', order: 3, name: '沙漠遺跡', bg: 'bg_chapter3', stages: ['desertRuins-3'], unlock: { bossKill: 'treant' }, bossTrack: 'boss_guardian', desc: '百年前封印紫霧的古王國遺跡。', music: 'desert', ambience: 'amb_ch3_desert' },
  // 第 4、5 章（design/09，12/2）。音樂／環境音鍵先訂好，音效部交件後放進 Audio/。
  harborDock: { id: 'harborDock', order: 4, name: '海岸船塢', bg: 'bg_chapter4', stages: ['harborDock-3'], unlock: { bossKill: 'ruinGuardian' }, bossTrack: 'boss_octopus', desc: '船隻接連被拖進海裡的港口，水面下有東西。', music: 'harbor', ambience: 'amb_ch4_harbor',
    props: { chest: 'item_chest_pirate', barrel: 'item_fish_barrel', checkpoint: 'item_checkpoint_lighthouse', gem: 'item_sea_pearl' } },
  iceCave: { id: 'iceCave', order: 5, name: '雪山水晶冰洞', bg: 'bg_chapter5', stages: ['iceCave-3'], unlock: { bossKill: 'dockOctopus' }, bossTrack: 'boss_knight', desc: '雪山底下的冰洞連著舊王都的地道，黑暗裡有東西不肯倒下。', music: 'icecave', ambience: 'amb_ch5_icecave',
    props: { chest: 'item_chest_frozen', barrel: 'item_ice_barrel', checkpoint: 'item_checkpoint_crystal', gem: 'item_ice_shard' } },
  // 第 6 章（design/11，12/24）。
  ironFactory: { id: 'ironFactory', order: 6, name: '機關鐵工廠', bg: 'bg_chapter6', stages: ['ironFactory-3'], unlock: { bossKill: 'skeletonKnight' }, bossTrack: 'boss_core', desc: '公會從未提起的山谷工廠，總機自己運轉，吞吃紫霧。', music: 'factory', ambience: 'amb_ch6_factory',
    props: { chest: 'item_chest_iron', barrel: 'item_oil_barrel', checkpoint: 'item_checkpoint_gearlamp', gem: 'item_gear_core' } },
};
export const CHAPTER_ORDER = ['grassland', 'mistForest', 'desertRuins', 'harborDock', 'iceCave', 'ironFactory'];

/**
 * 倍率：第 1 章沿用封測 1 校正中的 RUN_RULES.roomScaling；第 2、3 章敵人基礎值已高一階，槽位倍率從 1.0 以下起跳。
 * 模擬（tools/sim_run.mjs --stage=…，Lv1 無天賦無卡片的保守玩家，600 局）：第 2 章 劍 100／法 92／俠 76%，
 * 第 3 章 劍 100／法 96／俠 77%；第 1 章同條件為 100／88／89%。遊俠在模擬裡的風箏模型偏弱，實機應高於此。待 runs.jsonl 校正。
 */
export const RUN_STAGES: Record<string, RunStageDef> = {
  'grassland-3': {
    id: 'grassland-3', chapterId: 'grassland', index: 3, name: '布丁巨像之丘', desc: '果凍怪與野狼出沒的草原，盡頭是暴走的布丁巨像。',
    timeOfDay: 'day', combatRooms: 4, pool: ROOM_POOL, midBoss: { room: 'wolfAmbush', slot: 2 }, finale: { kind: 'boss', enemy: 'jellyKing', room: BOSS_ROOM },
    scaling: { hp: [1.5, 2.2, 3.0, 4.0], atk: [1.0, 1.25, 1.5, 1.8], boss: { hp: 2.5, atk: 1.4 } },
    affixes: ['fog', 'treasure', 'rush'], story: { before: '1-1', after: '1-1' },
  },
  'mistForest-3': {
    id: 'mistForest-3', chapterId: 'mistForest', index: 3, name: '古樹之心', desc: '紫霧籠罩的森林，蜜蜂、食人花與毒蘑菇埋伏其中。',
    timeOfDay: 'dusk', combatRooms: 4, pool: ['mistTrail', 'sporeHollow', 'thornGarden', 'wolfDen'], finale: { kind: 'boss', enemy: 'treant', room: 'heartOfTheWood' },
    scaling: { hp: [1.0, 1.4, 1.9, 2.5], atk: [0.9, 1.05, 1.2, 1.4], boss: { hp: 1.5, atk: 1.15 } },
    affixes: ['fog', 'poisonGround', 'treasure', 'elite', 'rush'], story: { before: '2-1', after: '2-3' },
  },
  'desertRuins-3': {
    id: 'desertRuins-3', chapterId: 'desertRuins', index: 3, name: '守衛的祭壇', desc: '流沙與陵墓之間，沉睡百年的守衛石像再度睜眼。',
    timeOfDay: 'day', combatRooms: 4, pool: ['sandDune', 'cactusGrove', 'tombHall', 'crabShore'], finale: { kind: 'boss', enemy: 'ruinGuardian', room: 'guardianAltar' },
    scaling: { hp: [0.70, 0.97, 1.32, 1.67], atk: [0.8, 0.9, 1.05, 1.2], boss: { hp: 1.15, atk: 1.0 } },
    affixes: ['fog', 'poisonGround', 'treasure', 'elite', 'rush'], story: { before: '3-1', after: '3-1' },
  },
  // 第 4、5 章：敵人基礎值約第 3 章 ×1.25，槽位倍率調低，實際房間總血量每章約 +12%、Boss 有效血量 +15%（design/09 §5）。
  'harborDock-3': {
    id: 'harborDock-3', chapterId: 'harborDock', index: 3, name: '大章魚的棧橋', desc: '海鳥、寄居蟹與水下的觸手，船塢盡頭的大章魚把船一艘艘拖進海裡。',
    timeOfDay: 'day', combatRooms: 4, pool: ['pierWalk', 'parrotDeck', 'tidePool', 'wreckYard'], finale: { kind: 'boss', enemy: 'dockOctopus', room: 'octopusPier' },
    scaling: { hp: [0.65, 0.9, 1.2, 1.55], atk: [0.85, 0.95, 1.1, 1.25], boss: { hp: 1.1, atk: 1.1 } },
    affixes: ['fog', 'treasure', 'elite', 'rush'], story: { before: '4-1', after: '4-1' },
  },
  'iceCave-3': {
    id: 'iceCave-3', chapterId: 'iceCave', index: 3, name: '騎士之門', desc: '冰霜蝙蝠、打不死的骷髏兵與冰靈，地道盡頭站著一名不肯倒下的騎士。',
    timeOfDay: 'night', combatRooms: 4, pool: ['crystalGallery', 'boneCrypt', 'frostLake', 'kingsTunnel'], finale: { kind: 'boss', enemy: 'skeletonKnight', room: 'knightGate' },
    scaling: { hp: [0.79, 1.10, 1.45, 1.85], atk: [0.7, 0.8, 0.9, 1.0], boss: { hp: 1.1, atk: 1.05 } },
    affixes: ['treasure', 'elite', 'rush'], story: { before: '5-1', after: '5-1' },
  },
  // 第 6 章：基礎值約第 5 章 ×1.08，槽位倍率同級；不放濃霧（會蓋住蒸汽閥紅光）與毒沼（已有蒸汽閥）。
  'ironFactory-3': {
    id: 'ironFactory-3', chapterId: 'ironFactory', index: 3, name: '總機核心室', desc: '輸送帶、蒸汽與發條兵之間，工廠盡頭的總機還在運轉。',
    timeOfDay: 'night', combatRooms: 4, pool: ['assemblyLine', 'boilerRoom', 'scrapYard', 'pressHall'], midBoss: { room: 'scrapYard', slot: 2 },
    finale: { kind: 'boss', enemy: 'factoryCore', room: 'coreChamber' },
    scaling: { hp: [0.80, 1.10, 1.45, 1.85], atk: [0.75, 0.85, 0.95, 1.05], boss: { hp: 1.0, atk: 1.05 } },
    affixes: ['treasure', 'elite', 'rush'], story: { before: '6-1', after: '6-1' },
  },
};
