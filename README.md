# They Come From Void / 深空来敌

With the Rise of  the DarkFog updated, They Come From Void has been transformed into a supplementary gameplay enhancement mod. The Relic system (now called the Meta Drive) and the Merit rank system were retained, as were the droplets, and the Star Cannon was transplanted into the MMS mod. Use these strange meta-drives to enhance your combat and production capabilities against enemies from the voi..... I mean.....  dark fog! You can also turn on the Void Invasion option to face more powerful enemies.

随着黑雾崛起的更新，深空来敌改头换面变成了一个辅助玩法强化的mod。遗物系统（现在叫元驱动）和功勋等级系统得以保留，水滴也还在，恒星炮则被移植到了巨构中。使用这些奇怪的元驱动强化你的战斗和生产能力，迎击深空来敌！你还可以开启虚空入侵选项来面对更强大的敌人。

## Installation / 安装方法

### With Mod Manager / 使用Mod管理器

Simply open the mod manager (if you don't have it install it [here](https://dsp.thunderstore.io/package/ebkr/r2modman/)), select **They Come From Void by ckcz**, then **Download**.

If prompted to download with dependencies, select `Yes`.

Then just click **Start modded**, and the game will run with the mod installed.

只需要简单的打开mod管理器（如果你还没安装可以[点此安装](https://dsp.thunderstore.io/package/ebkr/r2modman/)，选择**They Come From Void by ckcz**，下载即可）。

如果弹窗提示需要下载前置，点击确定即可。

### Install manually / 手动安装

Install [BepInEx](https://dsp.thunderstore.io/package/xiaoye97/BepInEx/), DSPCore and [MoreMegaStructure](https://dsp.thunderstore.io/package/jinxOAO/MoreMegaStructure/) using the versions listed in [manifest.json](manifest.json). Place `DSP_Battle.dll` and `dspbattletex` together in the same folder under `BepInEx/plugins`.

请按 [manifest.json](manifest.json) 列出的版本安装 BepInEx、DSPCore 和更多巨构，然后把 `DSP_Battle.dll` 和 `dspbattletex` 放在 `BepInEx/plugins` 下的同一个文件夹里。

Keep the matching `.moddsv` file next to your old save so DSPCore can import the mod data. You can rebind the event chain (backquote) and authorization panel (L) in the game's key settings.

读取旧存档时，请保留同目录下的同名 `.moddsv` 文件，DSPCore 会从中导入深空来敌的数据。默认按反引号键打开事件链，按 L 打开授权面板。你可以在游戏的按键设置里修改这两个快捷键。

### Settings / 游戏设置

Open **Settings → Mod Settings → DSP_Battle** to adjust battle music, volume, invasion frequency, New Year fireworks and the defaults for new games. Click **Apply** to hear audio changes immediately. The mod keeps your existing `.cfg` settings.

在**设置 → 模组设置 → DSP_Battle** 中可以调整战斗音乐、音量、虚空入侵频率和新年烟花，也可以设置新游戏是否默认开启快速开局和虚空入侵。点击“应用”后，音乐设置立即生效。原有 `.cfg` 配置会继续使用。

### Multiplayer / 联机

For multiplayer, everyone needs matching builds of DSPCore, MoreMegaStructure and They Come From Void, plus Nebula with the DSPCore bridge enabled. The host controls game start and invasion timing. Players share merit, authorization points, meta drives and event progress.

联机时，请所有玩家使用相同版本的 DSPCore、更多巨构和深空来敌，并在 Nebula 中启用 DSPCore 联机桥（内置桥或 `DSPCore.NebulaAdapter`）。开局选项和入侵频率以房主设置为准。所有玩家共享功勋、授权点、元驱动和事件进度。单机游玩无需安装 Nebula。

If you disconnect while the host is sending a reward or refund, rejoin the same save with the same username. DSPCore uses that name to deliver pending items.

如果房主发放奖励或退还物品时你掉线了，请用原来的用户名重新加入同一存档。DSPCore 会按用户名补发待领物品。

## Compatibility / 兼容性
This mod is compatible with GenesisBook now.    
这个mod目前和创世之书完成了兼容，两个mod可以同时游玩。  
Installing this mod will lock the Star cannon from MoreMegaStructure with a hidden tech. You need to unlock the Nicoll-Dyson Beam tech before you plan a star cannon.  
安装这个mod会使得恒星炮被一个隐藏科技锁定，你需要先解锁该科技，再规划并建造恒星炮。  


##  Meta Drivers / 元驱动一览

<details>
<summary><b>Click to expand / 点击展开</b></summary>



### Mensural 定律级

| Icon 图标 | Name 名称 | Description 描述 |
| :---: | :--- | :--- |
| <img src="https://i.ibb.co/pvvTLmsB/r0-0.png" width="44"> | Swallower<br>吞噬者 | Each time a certain number of dark fog units are killed, a random mega structure will be partially auto-constructed<br>每击杀一定数量的黑雾单位，略微推进随机星系的巨构的建造进度 |
| <img src="https://i.ibb.co/NdZQ3hvf/r0-1.png" width="44"> | Blue Buff<br>蓝buff | When assembling recipes with at least 2 different materials (except when assembling antimatter fuel rods) in assembling machine or Star Assembly, every time a product is produced, one material in the first slot will be returned.<br>制造厂和星际组装厂在制造原材料至少2种的配方时（反物质燃料棒的产线除外），每产出1个产物，会返还1个第1位置的原材料 |
| <img src="https://i.ibb.co/Qv7GGH5B/r0-2.png" width="44"> | Tear of the Goddess<br>女神之泪 | When the sorter picks products from smelter, assembling machines, chemical plants, or particle colliders, spray them with proliferator Mk.III for free<br>分拣器从熔炉、制造台、化工厂和粒子对撞机取出产物时，为他们免费喷涂三级增产剂 |
| <img src="https://i.ibb.co/nMtrvC3k/r0-3.png" width="44"> | The Eternal Ring<br>永恒之环 | When calculating the energy level, the giant structure is regarded as a higher star luminosity<br>巨构在计算能量水平时，视作拥有更高的恒星光度修正 |
| <img src="https://i.ibb.co/zWMVXj4b/r0-4.png" width="44"> | Widowmaker<br>黑百合 | The ray receiver does not need to consume the lens to achieve the maximum output efficiency, and it will no longer be blocked at night<br>射线接受器无需消耗透镜即可达到最大输出效率，且不再因背向恒星影响接收效率 |
| <img src="https://i.ibb.co/Ymh05BQ/r0-5.png" width="44"> | Thornmail<br>虚空荆棘 | Planetary shield and Icarus' Energy Shield gain 10% damage reduction, and they return all reduced or avoided damage to the attacker as *additional damage*<br>**Additional damage:** The type of additional damage is void damage.<br>行星护盾和伊卡洛斯的能量盾获得10%伤害减免，且它们会将所有被护盾减免或被护盾规避的伤害全额回敬给攻击者作为*额外伤害*<br>**额外伤害：** 该额外伤害的类型为虚空伤害。 |
| <img src="https://i.ibb.co/Jwf98vRc/r0-6.png" width="44"> | Stars Seal<br>星辰封印 | Each time a turret uses an ammo set to reload, do free reloading and prevent the ammo set consumption<br>**Quick Loading:** After obtaining this meta driver, clicking on any turret will automatically put ONE legal ammo set in hand or found at the front of the backpack.<br>所有防御设施的每次消耗弹药组装填时，进行免费装填而阻止消耗弹药组<br>**快捷装填：** 获取此元驱动后，点击炮台时会自动放入1个手持或背包中找到的最靠前的合法弹药。 |
| <img src="https://i.ibb.co/sv0mWsNJ/r0-7.png" width="44"> | Tearing Field<br>撕裂力场 | The star system with a megastructure will deal damage (considered as *additional damage*) to all activated dark fog space ships in the star system, higher energy the megastucture generates, higher the damage it deals<br>**Additional damage:** The type of additional damage is energy damage. If the megastructure is star cannon, then the additional damage increases 100%.<br>拥有巨构的星系在战斗时每秒会对星系中所有已激活的太空黑雾舰队造成伤害（视为*额外伤害*），伤害取决于巨构的能量水平<br>**额外伤害：** 该额外伤害的类型为能量伤害。如果巨构为恒星炮，该伤害增加100%。 |
| <img src="https://i.ibb.co/JRJ103kt/r0-8.png" width="44"> | Void Impact<br>虚空冲击 | When enemies are interfered by non-Icarus-throwing jamming capsules, they take *additional damage*. Jammer tower won't consume bullets after loaded.<br>**Additional damage:** Enemies take 20 EM damage. Take 30 if it is suppresing capsules.<br>非投掷的干扰胶囊造成电磁干扰时，对所有命中目标造成*额外伤害*。干扰塔在装弹后不再消耗弹药。<br>**额外伤害：** 敌人会受到20电磁伤害，压制胶囊则转而造成30电磁伤害。 |
| <img src="https://i.ibb.co/MkkBWWQp/r0-9.png" width="44"> | Holy \*\*\*\*?! Spatula!<br>我超！铲！ | It must do something...<br>它必须做点什么... |
| <img src="https://i.ibb.co/FLrbccqz/r0-10.png" width="44"> | Energy Siphon<br>能量虹吸 | Every time a droplet destroys an enemy, restores 2MJ power to the Mecha, and all droplets permanently obtain 10 *additional damage*.<br>**Upper Limit:** The upper limit is 200 at the begining. After reaching the upper limit, the mecha will automatically consume a droplet in inventory then increase the upper limit by 200. The upper limit growth is unlimited. The type of additional damage is consistent with the original damage type<br>水滴每击杀一个敌人，为机甲回复2MJ能量，且所有水滴永久获得+10的*额外伤害*。<br>**上限：** 加成上限初始为200，达到上限后，自动消耗背包中的一个水滴并再次提升200加成上限，提升上限的次数不受限制。额外伤害的类型与原有伤害的类型一致 |

### Framed 框架级
| Icon 图标 | Name 名称 | Description 描述 |
| :---: | :--- | :--- |
| <img src="https://i.ibb.co/7dhhXYTr/r1-0.png" width="44"> | Triumph<br>凯旋 | Every time you unlock or upgrade a technology, random mega structures will be partially auto-constructed based on the tech's hash point<br>每解锁或升级一个科技，依据其Hash点数消耗推进随机巨构的建造进度 |
| <img src="https://i.ibb.co/Q77XvhRg/r1-1.png" width="44"> | Energy Cycle<br>能量循环 | Turret supernova duration +200%<br>防御塔的超新星持续时间+200% |
| <img src="https://i.ibb.co/Rkz4gt4Q/r1-2.png" width="44"> | Power Surge<br>能量涌动 | When the planetary shield is broken, immediately restore full shield and prevent it from recharge for 10 minutes<br>**Cooldown:** This effect has a separate 10min cooldown for each planet<br>行星护盾被打破时，立刻回复全部的护盾，并阻止其继续充能10min<br>**冷却时间：** 这个效果对每个行星具有独立的10分钟的冷却时间 |
| <img src="https://i.ibb.co/TDQz8KkS/r1-3.png" width="44"> | Vigilance Space<br>敌对海域 | For every 1% of mega structure's energy stolen by dark fog, space dark fog units in that star system take 3% *additional damage*<br>**Additional damage:** The type of additional damage is consistent with the original damage type.<br>巨构能量每被窃取1%，该星系的太空黑雾单位受到3%的*额外伤害*<br>**额外伤害：** 额外伤害类型与原有的伤害的类型一致。 |
| <img src="https://i.ibb.co/m5cqpCxS/r1-4.png" width="44"> | 3<br>三体 | Unlock Boson control Technology immediately and give 3 droplet, droplets energy consumption -50%<br>立刻解锁水滴科技，并获得3个水滴，水滴能量消耗-50% |
| <img src="https://i.ibb.co/YFqwKp5s/r1-5.png" width="44"> | Echo II<br>回声 II | Each time a turret uses an ammo set to reload, there is 35% chance to restore 2 identical ammo sets<br>所有防御设施在装填一组弹药时，有35%概率回填两组完全相同的弹药 |
| <img src="https://i.ibb.co/0pCfv2dM/r1-6.png" width="44"> | Energy Burst<br>能量迸发 | When producing megastructure rockets, each output returns 2 deuteron fuel rods<br>生产巨构火箭时，每个产出返还2个氘核燃料棒 |
| <img src="https://i.ibb.co/BHvpMQN1/r1-7.png" width="44"> | Activated Carbon II<br>活性炭 II | Solar sail absorption speed increases 300%, ejecting speed increases 100%<br>巨构的太阳帆吸附速度提升300%，弹射器弹射太阳帆的速度提升100% |
| <img src="https://i.ibb.co/yFMDRsMr/r1-8.png" width="44"> | Banshee's Veil<br>女妖面纱 | When Icarus' Energy shield is broken, depleting the Mech's fuel chamber to instantly restore up to 100% energy shield<br>**Energy consumption:** It takes twice chamber fuel's energy to recharge the shield power. If this effect is triggered repeatedly within 1 minute, the energy consumption multiplier will rapidly increase to a maximum of 20 times<br>伊卡洛斯的能量盾被打破时，消耗机甲燃烧室储备立刻回复最多100%的能量盾<br>**能量消耗：** 需要消耗相当于回复护盾能量2倍的燃烧室燃料。如果在1分钟内反复触发此效果，能量消耗倍率会快速增长至最高20倍 |
| <img src="https://i.ibb.co/r2ZGjW2t/r1-9.png" width="44"> | Knight's Vow<br>骑士之誓 | When an ally fleet unit is about to take damage, if Icarus' shield is charged above 50%, Icarus will take the damage instead<br>我方舰队中的单位将要承受伤害时，如果伊卡洛斯的能量盾充能高于50%，则由其代为承担 |
| <img src="https://i.ibb.co/ZpyMsrF4/r1-10.png" width="44"> | True Damage<br>真实伤害 | Ally damage will permanently ignore the armor of the dark fog unit. Won't occupy the meta driver slot<br>友方伤害将永久无视黑雾单位的护甲，不占用元驱动槽位 |
| <img src="https://i.ibb.co/LDG24LLX/r1-11.png" width="44"> | Frozen Tomb<br>冰封陵墓 | Greatly enhanced jamming tower's effect<br>大幅强化干扰塔的效果 |
| <img src="https://i.ibb.co/gLF0vjFS/r1-12.png" width="44"> | Quiet Death<br>衰寂 | If Icarus is on the planet and hold still for more than 4 min, the void assimilation countdown will stop<br>**Hold still:** Once moved, the held still time will reset<br>伊卡洛斯在行星上保持静止超过4min后，虚空同化将停止计时<br>**保持静止：** 一旦移动，保持静止的计时时间将重置 |

### Packaged 封装级

| Icon 图标 | Name 名称 | Description 描述 |
| :---: | :--- | :--- |
| <img src="https://i.ibb.co/Z1SZcxSK/r2-0.png" width="44"> | Super Charger<br>超充能器 | Planetary Shields gain 50% additional charge energy<br>行星护盾获得50%额外的充能量 |
| <img src="https://i.ibb.co/MyWPdrw2/r2-1.png" width="44"> | Honorary Promotion<br>荣誉晋升 | Each time your merit rank is promoted, random mega structures will be partly auto-constructed<br>每次提升功勋阶级，显著推进各巨构的建造进度 |
| <img src="https://i.ibb.co/xtS6JL6j/r2-2.png" width="44"> | Not Lose<br>极限一换一 | Get merit points when allied buildings destroyed<br>建筑被摧毁时，获得功勋点数 |
| <img src="https://i.ibb.co/4ZCbYyCn/r2-3.png" width="44"> | Echo I<br>回声 I | Each time a turret uses an ammo set to reload, there is 40% chance to restore an identical ammo set<br>所有防御设施在装填时有40%概率回填一组弹药 |
| <img src="https://i.ibb.co/wrrWvKpK/r2-4.png" width="44"> | Hyyyydrogen!<br>听说有人缺氢 | When producing normal fuel rods, each output will returne 5 materials in the second slot<br>生产常规燃料棒时，每次产出会回填5个第2位置的原材料（氢、重氢） |
| <img src="https://i.ibb.co/8D5VMyFT/r2-5.png" width="44"> | Hyperactivity II<br>多动症 II | Every second, if Icarus is on the planet and have moved in the previous second, you have 8% chance to obtain a multi-functional integrated component<br>每过一秒，如果伊卡洛斯处于行星上并且在上一秒进行过移动，就有8%的概率获得一个多功能集成组件 |
| <img src="https://i.ibb.co/bghGRwVB/r2-6.png" width="44"> | Swift Seeker<br>高效索敌 | All your fleets energy consumption -40%<br>战斗无人机各项能量消耗-40% |
| <img src="https://i.ibb.co/XZFcp5fF/r2-7.png" width="44"> | Foe<br>仇敌 | Kinetic, energy and explosive damage +10%. Won't occupy the meta driver slot<br>动能武器伤害、爆破武器伤害、能量武器伤害+10%，不占用元驱动槽位 |
| <img src="https://i.ibb.co/6cwb9wFg/r2-8.png" width="44"> | Diraac Invrsooon<br>狄拉克辶辶变 | When decomposing critical photons, hydrogen is no longer produced, but the antimatter production increase 50%<br>分解临界光子时，不再产出氢，但产出的反物质增加50% |
| <img src="https://i.ibb.co/fVnVmkY8/r2-9.png" width="44"> | Light Saver II<br>聚能环 II | Star cannon's recharging speed +50%<br>恒星炮充能速度+50% |
| <img src="https://i.ibb.co/sJkCVWbN/r2-10.png" width="44"> | Matrix Charging<br>矩阵充能 | Turret supernova cooldown and charge time -50%<br>防御塔的超新星冷却和蓄能时间-50% |
| <img src="https://i.ibb.co/7xrynCJ3/r2-11.png" width="44"> | By-product Refining<br>副产物提炼 | Smelter have 30% chance to produce an additional product<br>熔炉每次产出，有30%的概率额外产出一个产物 |
| <img src="https://i.ibb.co/HLFSZhfz/r2-12.png" width="44"> | Last Breath<br>强攻 | You gain +10% chance of critical hit<br>**Critical hit:** Critical hit will deal 100% additional damage<br>你获得10%暴击几率<br>**暴击：** 暴击会对目标造成100%额外伤害 |
| <img src="https://i.ibb.co/dwnNsVby/r2-13.png" width="44"> | Infinity Edge<br>无尽之刃 | Double any *additional damage* (except the bonus from technology)<br>**Additional damage:** Any additional damage described in the meta drivers will be increased.<br>你对黑雾造成的任何*额外伤害翻倍*（来自科技的加成除外）<br>**额外伤害：** 任何来自元驱动中所描述的额外伤害都将被增幅。 |
| <img src="https://i.ibb.co/23z1LJMT/r2-14.png" width="44"> | Kleptomancy<br>行窃预兆 | Every time you destroy a space dark fog unit, you have chance to directly obtain an antimatter fuel rod or a space warper in the backpack<br>每次击毁太空黑雾单位，有概率在背包直接获取1个反物质燃料棒或翘曲器，无视科技解锁进度 |
| <img src="https://i.ibb.co/ynfyYLYY/r2-15.png" width="44"> | Void Burst<br>虚空爆发 | Explosive damage +10%. Won't occupy the meta driver slot<br>爆破武器伤害+40%，不占用元驱动槽位 |
| <img src="https://i.ibb.co/VcrjPrW5/r2-16.png" width="44"> | Hardened Shield<br>刚毅护盾 | Planetary Shield and Icarus Shield gain 20% damage reduction<br>**Damage reduction:** If a single damage exceeds 1% of the current shield amount, it will be reduced by 80% instead<br>行星护盾和伊卡洛斯的护盾获得20%伤害减免<br>**伤害减免：** 如果单次伤害超过了当前护盾量的1%，则转而减免80% |
| <img src="https://i.ibb.co/fVkF0q39/r2-17.png" width="44"> | Aegis of the Immortal<br>不朽之守护 | When Icarus is about to be destroyed, restore all health and energy shields instead, then gains invincible for 30 seconds<br>**Cooldown:** This effect can only be triggered once every 20 minutes<br>伊卡洛斯即将被摧毁时，转而立刻回复全部的生命值和能量盾，并获得30s的伤害免疫<br>**冷却时间：** 这个效果每20分钟只能触发一次 |

### Regular 常规级

| Icon 图标 | Name 名称 | Description 描述 |
| :---: | :--- | :--- |
| <img src="https://i.ibb.co/mFvTkD4k/r3-0.png" width="44"> | Inferior Processing<br>劣质加工 | Solar sail life -90%, but its production amount in assembling machine +50%<br>太阳帆寿命-90%，但每次产出太阳帆会额外产出1个太阳帆 |
| <img src="https://i.ibb.co/mVtVzNzj/r3-1.png" width="44"> | Spelltheif's Edge<br>窃法之刃 | When enemy drops dark fog matrices, there is 30% chance to double them<br>地面黑雾单位掉落黑雾矩阵时，有30%几率掉落双倍的黑雾矩阵 |
| <img src="https://i.ibb.co/zh7dXN61/r3-2.png" width="44"> | Ark Reactor<br>方舟反应堆 | Icarus will generate additional energy without consuming fuel, which is equivalent to 50% of the base power of the fuel generation reactor<br>伊卡洛斯会不消耗燃料地持续获得额外的能量回复，相当于反应堆基础功率的50% |
| <img src="https://i.ibb.co/vCdsq63L/r3-3.png" width="44"> | Shepherd of Souls<br>掘墓人 | Double the sand amount dropped by dark fog units<br>黑雾单位掉落的沙土加倍 |
| <img src="https://i.ibb.co/pvgkFxBT/r3-4.png" width="44"> | Ctrl 6<br>装 | Dark fog gain +100% extra experience<br>黑雾获得经验+100% |
| <img src="https://i.ibb.co/msYnJjv/r3-5.png" width="44"> | Resurrection Coin<br>复活币 | When Icarus is destroyed, give you options to use resurrection coins to redeploy or reassemble for free. Won't occupy the meta driver slot<br>伊卡洛斯被毁时，可以选择消耗复活币来无消耗地重新部署或原地重组，不占用元驱动槽位 |
| <img src="https://i.ibb.co/C5HFhgCB/r3-6.png" width="44"> | Upload<br>上传 | Gain some merit points based on your current rank level. Won't occupy the meta driver slot<br>获得基于当前阶级的少量功勋点数，不占用元驱动槽位 |
| <img src="https://i.ibb.co/3YLKh233/r3-7.png" width="44"> | Void Refraction<br>虚空折射 | Energy weapon damage +10%. Won't occupy the meta driver slot<br>能量武器伤害+10%，不占用元驱动槽位 |
| <img src="https://i.ibb.co/B2fSFGJ2/r3-8.png" width="44"> | Matrix Rain<br>矩阵雨 | Based on the unlocked matrix technology, immediately give a large number of normal matrix. Won't occupy the meta driver slot<br>基于已解锁的矩阵科技，立刻获得大量普通矩阵（黑雾矩阵和宇宙矩阵除外），不会占用元驱动槽位 |
| <img src="https://i.ibb.co/7xP4FJVY/r3-9.png" width="44"> | Tanking<br>开摆 | When a certain number of buildings are destroyed, random mega structure will be slightly auto-constructed<br>一定数量的建筑被毁时，微量推进随机星系的巨构的建造进度 |
| <img src="https://i.ibb.co/gZg0dX3s/r3-10.png" width="44"> | Hyperactivity I<br>多动症 I | Every second, if Icaros is on the planet and have moved in the previous second, you have 3% chance to obtain a multi-functional integrated component<br>每过一秒，如果伊卡洛斯处于行星上并且在上一秒进行过移动，就有3%的概率获得一个多功能集成组件 |
| <img src="https://i.ibb.co/7trwgqVh/r3-11.png" width="44"> | Activated Carbon I<br>活性炭 I | Solar sial adsorption speed increases 100%<br>巨构的太阳帆吸附速度提升100% |
| <img src="https://i.ibb.co/TMg07wHw/r3-12.png" width="44"> | Dynamic Giant<br>灵动巨物 | Planetary shield has a 15% chance to avoid the damage<br>行星护盾有15%的概率完全规避伤害 |
| <img src="https://i.ibb.co/6JvYTjCG/r3-13.png" width="44"> | Light Saver I<br>聚能环 I | Star cannon's recharging speed +25%<br>恒星炮充能速度提高25% |
| <img src="https://i.ibb.co/wFhszYHf/r3-14.png" width="44"> | Lovely motor<br>阳间马达 | When producing electric motors or electromagnetic turbines , every time a product is produced, one magnetic coil will be returned<br>生产电动机、电磁涡轮时，每生产一个产物，回填1个磁线圈作为原材料 |
| <img src="https://i.ibb.co/c56gG2D/r3-15.png" width="44"> | Super Mind<br>超级大脑 | The research speed of Icarus mecha +400%, and research energy consumption +400%<br>伊卡洛斯机甲的研究速度+400%，研究能耗同步增加 |
| <img src="https://i.ibb.co/gLFrHCj5/r3-16.png" width="44"> | Void Lens<br>虚空棱镜 | Star cannon deals 10% *additional damage*<br>**Additional damage:** The type of additional damage is consistent with the original damage type.<br>恒星炮造成10%*额外伤害*<br>**额外伤害：** 额外伤害类型与原有的伤害的类型一致。 |
| <img src="https://i.ibb.co/mC8Xw42d/r3-17.png" width="44"> | Level Up!<br>升级咯！ | You get 25% extra merit points<br>功勋点数获取+25% |
| <img src="https://i.ibb.co/mFcCmXjN/r3-18.png" width="44"> | Secondary Hardened Shield<br>次级刚毅护盾 | Planetary Shield gain 10% damage reduction<br>行星护盾获得10%伤害减免 |

<details>
<summary><b>Axiomatic 公理级</b></summary>

> **Editing Universal Axioms / 编辑宇宙公理**<br>
> Axiomatic meta drivers have different <u>negative effects</u>. Besides, for each axiomatic meta driver you have, dark fog units gain 50% extra experience, and 5% damage resistence. You can not remove an axiomatic meta driver once you enable it.<br>
> 公理级元驱动均具有各不相同的<u>负面效果</u>，且你每拥有一个公理级元驱动，所有黑雾单位获得50%经验获取加成，以及5%伤害抵抗。公理级元驱动无法被移除。

| Icon 图标 | Name 名称 | Description 描述 |
| :---: | :--- | :--- |
| <img src="https://i.ibb.co/8ZfzNy0/r4-0.png" width="44"> | The Weaver<br>编织者 | Unlock Science Nexus immediately. The mega structure in the star system with the max luminosity in the galaxy, will be constantly auto-constructing<br>⚠️ **Negative effect:** All other galaxies receive a negative luminosity correction<br>立即解锁科学枢纽，星区中光度最高的恒星系的巨构会不停地自动建造<br>⚠️ **负面效果：** 所有其他星系获得一个负的恒星光度修正 |
| <img src="https://i.ibb.co/nNqdKNQy/r4-1.png" width="44"> | Contract of Misfortune<br>厄运契约 | Every time you interpret a meta driver, at least one Mensural decoding track will be available before you reroll. Reroll cost is halved<br>⚠️ **Negative effect:** All meta drivers with probability, their probability is halved<br>每次解译完毕元驱动时，必然刷新一个定律级解码轨，重随消耗减半<br>⚠️ **负面效果：** 所有具有概率的效果，判定成功几率减半 |
| <img src="https://i.ibb.co/zHWNFnYG/r4-2.png" width="44"> | Crown of Rule<br>统治之冠 | Each droplet fleet configuration can have 3 droplets<br>⚠️ **Negative effect:** When Icarus is destroyed, downgrade your merit rank level by 1, and clear your merit points of current level<br>每个水滴的舰队配置可放置3个水滴<br>⚠️ **负面效果：** 死亡时，你降低一级功勋阶级并清空当前等级的功勋点数 |
| <img src="https://i.ibb.co/gZ1wSgFR/r4-3.png" width="44"> | Precision Echo<br>精密回响 | Comprehensively improve the extra products effect of proliferators<br>⚠️ **Negative effect:** Comprehensively reduce the production speedup effect of proliferators<br>全面提升增产剂的增产效果<br>⚠️ **负面效果：** 全面降低增产剂的加速效果 |
| <img src="https://i.ibb.co/Y45rSxHZ/r4-4.png" width="44"> | Enlightenment Echo<br>启迪回响 | Every an enemy is destoryed, slightly advance the research progress of the current non-darkfog matrix technology for free<br>⚠️ **Negative effect:** The amount of dark fog matrix drop is halved, and you won't obtain any dark fog matrix when you abort interpreting the decoding track (Hash gaining can be enhanced by the research speed technology)<br>每当击杀敌军单位时，无消耗地略微推进当前非黑雾矩阵科技的研究进度<br>⚠️ **负面效果：** 黑雾矩阵掉落减半，放弃解译元驱动的解码轨时不会获得黑雾矩阵（Hash点数获取量受研究速度科技加成） |
| <img src="https://i.ibb.co/Yzx2cvB/r4-5.png" width="44"> | Aftershock Echo<br>余震回响 | When killing a ground dark fog unit, there is 15% chance of causing a harmful electromagnetic interference from it's place<br>⚠️ **Negative effect:** You will get 90% less merit points by killing ground dark fog units<br>地面黑雾单位被击杀时，有15%概率在原地引发一次具有伤害的电磁干扰<br>⚠️ **负面效果：** 击杀地面黑雾单位获得的功勋点数-90% |
| <img src="https://i.ibb.co/JwkpkHwG/r4-6.png" width="44"> | Rune Book<br>符文之书 | When pick up this meta driver, permanently record the top three meta drivers that you already have, retaining their effects but no longer occupying the slot<br>⚠️ **Negative effect:** The required time to interpret a meta driver +10min. Cannot record meta drivers that can be interacted with by clicking<br>获取此元驱动时，将左侧栏位最顶端的三个元驱动永久保存在符文之书中，保留他们的效果但使其不再占用栏位<br>⚠️ **负面效果：** 解译元驱动的所需时间增加10分钟，无法记载可点击交互的元驱动 |
| <img src="https://i.ibb.co/21wnHybQ/r4-7.png" width="44"> | Void Echo<br>虚空回响 | Each time you click this meta driver, delay the assimilation progress of the void by 60s. Hold Ctrl and click to advance the progress instead.<br>⚠️ **Negative effect:** You can delay 20 minutes at most for each void invasion. The COSMO Technology Ethics Committee will dissatisfied with your behavior of taking the advantage of void power. The Void invasion wave which you used this meta driver's active effect can only earn you 2 authorization point rewards at most<br>每次点击此元驱动，立即使虚空的同化进度延缓一分钟。按住Ctrl点击则反而推进一分钟。<br>⚠️ **负面效果：** 每次虚空入侵最多被延缓20分钟。COSMO技术伦理委员会不满你利用虚空力量的行为，使用过此元驱动主动效果的那次虚空入侵在结束时最多只能收到2点授权点奖励 |

</details>

</details>


## Feedback and suggestions / 意见和反馈

The config numbers of TCFV may still need to be considered. It may still have bugs. If you have any feedback, please file a new issue via [github](https://github.com/jinxOAO/DSP_Battle), or contact us in Discord `ckcz123#3576` or `jinxOAO`.

Also welcome to anyone who'd like to contribute to the mod.

深空来敌的数值可能仍需要斟酌，并且可能存在一些bug。如果你有任何的问题，可以通过[github](https://github.com/jinxOAO/DSP_Battle)发起一个issue，或者加QQ群`694213906`或`141801294`找群主和管理员反馈。

欢迎任何向为此mod进行贡献的人。
