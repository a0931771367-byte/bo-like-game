/**
 * 封測版 UI 文案（繁中）。鍵名給 Unity 直接用；之後英文版加一份同鍵名的表。
 * 文案原則：短、口語、不用驚嘆號堆疊；教學提示一次只講一件事。
 */
export const STRINGS: Record<string, string> = {
  // ---- 標題與基地 ----
  'title.name': '口袋冒險團',
  'title.tap': '點擊開始',
  'title.beta': '封測版 · 感謝你一起試玩',
  'base.start': '出發',
  'base.unlocks': '解鎖',
  'base.settings': '設定',
  'base.stardust': '星塵',
  'base.feedback': '意見回饋',

  // ---- 選職業 ----
  'class.pick': '選一位冒險者',
  'class.locked': '尚未解鎖',
  'class.swordsman.blurb': '耐打、好上手。靠連段與裂甲斬正面硬碰。',
  'class.mage.blurb': '站遠一點。火球、冰矛、落雷，先手就是防守。',
  'class.archer.blurb': '邊退邊射。箭雨清小怪，擊退箭保距離。',

  // ---- 教學提示（房 1 依序出現，各顯示一次）----
  'hint.move': '左手搖桿左右移動，看到紅色預警就閃避',
  'hint.attack': '連按攻擊打出連段，第三下會擊飛',
  'hint.skill': '技能鈕放技能，看 SP 夠不夠',
  'hint.skillPoint': '升級了！點技能鈕旁的 + 分配技能點',
  'hint.dodge': '按閃避鈕迴避攻擊，閃避中無敵',
  'hint.potion': 'HP 低了就喝藥水，開局有 2 瓶',
  'hint.door': '清完這一房，門會打開',

  // ---- 升級與技能面板 ----
  'levelup.banner': 'LEVEL UP!',
  'levelup.point': '技能點 +{n}',
  'skill.panel.title': '技能',
  'skill.panel.points': '可用技能點 {n}',
  'skill.panel.hint': '點技能鈕旁的 + 或長按技能鈕打開',
  'skill.learn': '學習（1 點）',
  'skill.raise': '升級（1 點）',
  'skill.max': '已滿級',
  'skill.locked': '尚未學習',
  'skill.level': 'Lv {n}/{max}',
  'skill.next': '下一級',
  'skill.noPoints': '沒有技能點，升級後再來',
  'skill.type': '{type}・{element}屬性',
  'skill.cooldown': '冷卻 {s} 秒',
  'dodge.title': '閃避：{name}',

  // ---- 房間 ----
  'room.enter': '第 {n} 房',
  'room.boss': 'Boss',
  'room.clear': '清房！',
  'room.heal': 'HP 回復 {pct}%',
  'wave.next': '下一波',

  // ---- 三選一 ----
  'perk.pick': '選一個強化',
  'perk.rarity.common': '普通',
  'perk.rarity.rare': '稀有',
  'perk.rarity.epic': '史詩',
  'perk.stacks': '已拿 {n}/{max}',
  'perk.confirm': '就選這個',

  // ---- 結算 ----
  'result.clear': '通關！',
  'result.dead': '倒下了',
  'result.deadSub': '這一局拿到的星塵不會消失',
  'result.rooms': '清除房間 {n}/{total}',
  'result.time': '用時 {time}',
  'result.stardust': '獲得星塵 +{n}',
  'result.firstClear': '首次通關獎勵 +{n}',
  'result.nextUnlock': '再 {n} 星塵解鎖：{name}',
  'result.again': '再開一局',
  'result.base': '回基地',
  'result.seed': '種子 {seed}',

  // ---- 解鎖 ----
  'unlock.title': '用星塵解鎖',
  'unlock.buy': '解鎖（{cost} 星塵）',
  'unlock.owned': '已解鎖',
  'unlock.notEnough': '星塵不夠，再打一局吧',

  // ---- 設定 ----
  'settings.bgm': '音樂',
  'settings.sfx': '音效',
  'settings.vibration': '震動',
  'settings.resetSave': '清除存檔',
  'settings.resetConfirm': '星塵與解鎖都會消失，確定？',
  'settings.devUnlockAll': '開發者：全部解鎖（封測用）',

  // ---- 章節選擇（封測 2）----
  'chapter.pick': '選擇目的地',
  'chapter.locked': '打倒 {boss} 後開放',
  'gem.item_sea_pearl': '海珍珠',
  'gem.item_ice_shard': '冰晶碎片',
  'gem.item_gear_core': '齒輪核心',
  'gem.fullShard': '集滿 3 顆！「{card}」碎片 +1',
  'gem.fullStar': '集滿 3 顆！「{card}」升星 ★',
  'gem.fullDust': '集滿 3 顆！額外 ✦ +{n}',
  'loot.potion': '紅藥水 +1',
  'chapter.cleared': '已通關 {n} 次',
  'chapter.firstClear': '尚未通關',
  'chapter.resume': '繼續上一局（第 {n} 房）',
  'chapter.resumeDiscard': '放棄上一局',
  'chapter.soon': '即將開放',
  'story.skip': '跳過',
  'story.replay': '重看劇情',
  'chapter.resumed': '從上次離開的房間繼續',
  'chapter.done': '已通關',
  'chapter.unlocked': '解鎖新場景：{name}',
  'chapter.start': '第 {n} 章',

  // ---- 史詩卡片 ----
  'card.title': '卡冊',
  'card.slots': '裝備 {n}/{max}',
  'card.equip': '裝備',
  'card.unequip': '卸下',
  'card.locked': '尚未取得',
  'card.source': '來自：{boss}',
  'card.signature': '首殺必得',
  'card.stars': '{n} 星',
  'card.shards': '碎片 {n}/{need}',
  'card.starUp': '升星！',
  'card.drop': '獲得史詩卡！',
  'card.soon': '效果即將推出',
  'card.dropDup': '重複卡片 → 碎片 +{n}',
  'card.set': '套裝：{name}',
  'card.setHint': '同一位 Boss 的 2 張卡一起裝備時生效',
  'card.slotsFull': '卡片格已滿，先卸下一張',
  'card.owned': '已取得',
  'card.equipped': '裝備中',
  'card.maxStars': '已滿星',

  // ---- 天賦 ----
  'talent.title': '天賦',
  'talent.buy': '學習（{cost} 星塵）',
  'talent.owned': '已學會',
  'talent.needPrev': '先學會前一格',
  'talent.reset': '重置天賦',
  'talent.resetConfirm': '退回全部 {n} 星塵，天賦全部清空，確定？',
  'talent.keystone': '改變玩法',
  'talent.progress': '{n}/10',

  // ---- 房間詞綴與精英 ----
  'affix.enter': '詞綴：{name}',
  'elite.appear': '精英出現！',
  'elite.shield': '護盾',
  'elite.haste': '加速',
  'elite.volatile': '爆裂',
  'elite.stardust': '精英擊殺 +{n} 星塵',

  // ---- 第 3 章教學提示 ----
  'hint.wolfKing': '狼王壓低身體時，往牠身後閃！',
  'hint.burrow': '沙堆在動，沙蟲要竄出來了，先退開',
  'hint.revive': '打碎繃帶堆，不然木乃伊會再站起來',
  'hint.crab': '沙蟹正面有硬殼，繞到背後打',
  'hint.guardianBeam': '紅線是雷射預告，用閃避穿過去',
  'hint.guardianQuake': '石像要砸地了，跳起來或往後退躲開震波',
  'hint.hermit': '寄居蟹縮進殼裡了，繞到背後打，或用擊飛技能破殼',
  'hint.parrotBomb': '地上的紅圈是炸彈落點，離開紅圈',
  'hint.tentacle': '水面冒泡，觸手要伸出來了，先離開水邊；橫掃時跳起來或閃避',
  'hint.water': '水裡走得慢，盡量在木板上打',
  'hint.octopusSlam': '紅區是觸手拍地的位置，走出紅區；震波可以跳起來躲',
  'hint.octopusInk': '噴墨會讓畫面變暗，用閃避穿過去',
  'hint.skeleton': '骷髏兵散架後會再站起來，打碎骨堆',
  'hint.iceSpirit': '碰到冰霧會變慢，先閃開',
  'hint.ice': '冰面會滑，提早放開方向',
  'hint.dark': '好暗，注意敵人身上的紅色預警',
  'hint.knightCharge': '紅線是騎士的衝鋒路線，用閃避穿過去；撞牆後是攻擊時機',
  // ---- 第 6 章 ----
  'hint.conveyor': '輸送帶會把你往一邊推，反方向走就走得出去',
  'hint.vent': '閥門發紅就要噴蒸汽了，離開、跳過或閃避穿過',
  'hint.clockwork': '發條兵停下來上發條時，狠狠打！',
  'hint.bombRat': '炸彈鼠點引信了，趁牠脆弱打倒牠，或走出紅圈',
  'hint.sentry': '齒輪彈可以跳過或用防禦擋下',
  'hint.captain': '隊長撲過來時往牠身後閃',
  'hint.coreSlam': '活塞要落在紅區，離開紅區，來不及就閃避',
  'hint.coreJam': '活塞卡住了，核心露出來，快打！',
  'hint.coreSteam': '蒸汽噴過來用閃避穿過去',

  // ---- 通用 ----
  'common.ok': '好',
  'common.cancel': '取消',
  'common.back': '返回',
  'common.pause': '暫停',
  'common.resume': '繼續',
  'common.quitRun': '放棄這一局',
  'common.quitConfirm': '已清房間的星塵照拿，確定放棄？',
};

/** Boss 登場與死亡台詞。正經奇幻調性：布丁巨像無語，只有擬聲由旁白描述。 */
export const BOSS_LINES: Record<string, { enter: string; die: string }> = {
  jellyKing: { enter: '……', die: '……' },
  wolfLord: { enter: '嗷嗚——！', die: '嗚……' },
  treant: { enter: '誰……在吵……我的……睡眠……', die: '……霧……散了……' },
  ruinGuardian: { enter: '……闖入者……退下……', die: '……封印……已破……' },
  dockOctopus: { enter: '（海水翻湧，八條觸手拍上棧橋）', die: '（大章魚吐出一塊刻字的船板，沉回海裡）' },
  skeletonKnight: { enter: '……王都……不許……通過……', die: '……我……想起來了……' },
  factoryCore: { enter: '…啟動。收集程序，繼續。', die: '程序……中斷……' },
};
