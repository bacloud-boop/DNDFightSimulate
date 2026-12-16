# 法术接入

## 常规施法

在仓库根目录运行以下命令可从本地 2024 法术目录批量生成草稿。支持中文目录名或英文名，结果只输出到终端。

```powershell
python -X utf8 Tools/draft-spell.py Haste Slow
```

默认生成协程。立即生效且无需等待的效果可加 `--instant`，需要保存地图落点时加 `--point`。特殊施法时间、反应和非常规距离需要独立处理。

1. 在 [DirectSpell.cs](../Assets/Scripts/DirectSpell.cs) 的 `Available` 中录入定义。替换 `TODO_EFFECT`，补齐实际伤害骰、豁免、治疗等字段。英文键和环阶与 [Spells.json](../Assets/Resources/Rules2024/Spells.json) 一致。持续时间说明写在该条定义的 `duration` 中。
2. 在独立的法术文件中实现选择界面、合法性检查、实际效果和必要的状态逻辑。检查函数成功返回空字符串，失败返回中文原因，不扣资源、不投骰。选择界面负责特殊目标的距离、可见性和自愿确认，校验函数必须再次验证。
3. 在 [SpellRoutes.cs](../Assets/Scripts/SpellRoutes.cs) 的区域、目标或其他效果分组中登记一次。预览和确认共用校验函数。确认成功后只保存这一项的选择。列表、集合要复制，防止反应期间修改原选择。

下例来自放逐术。确认前复制目标列表，反制完成后才运行结算协程。

```csharp
routes.Coroutine("Banishment", DrawBanishmentChoices, q => BanishmentError(q.Slot),
    () => new List<int>(banishTargets),
    (q, choice) => ResolveBanishment(q.Caster, q.Slot, choice), startFocus: true);
```

- `q.Caster` 表示施法职业索引，`q.Slot` 表示施法环阶，`q.Self` 表示主要目标是否为玩家。庇护术可能改变最终主要目标，结算时读取当前参数。
- `startFocus: true` 在支付资源后、反制前结束原专注。新效果的建立、计时、专注中断清理和重置仍由各法术实现。持续施法与结果专注的时机可能不同。
- `aftermath: true` 允许战后使用相应的施法动作。法术位继续沿用项目的现有规则。
- [SpellLibrary.cs](../Assets/Scripts/SpellLibrary.cs) 保留通用的动作支付、种族资源、反制、庇护和施法后清理。已登记的效果无需再向这些分支逐一添加名字。普通伤害模板、独立施法面板、斩击触发、怪物施法策略及持续效果的回合钩子仍使用各自的入口。
- 仅供学习的法术使用 `LearningOnly`，反应法术使用 `ReactionSpells` 并实现对应触发流程。只生成草稿不会改变可用状态。

## 同步和检查

```powershell
python -X utf8 Tools/check-spell-status.py --sync
./Tools/Test-SpellRoutes.ps1
```

同步命令从运行时目录读取元数据，根据代码中的定义更新实现标记、文档清单、README 数量和功能说明分环索引。它不会检查战斗规则是否完整，应在效果接线完成后运行。不带 `--sync` 只检查，不改文件。重新抓取的中文网页由 `Tools/import-chinese-spells.py` 另行导入，普通接入无需下载网页。

测试脚本使用 Unity 2022.3.62f3c1 的编译器编译全项目脚本，在独立 Mono 进程中验证登记、重复键、校验、目标快照和协程，再检查目录。具体法术仍需补充规则测试。同步工具的隔离测试可用 `python -X utf8 Tools/Tests/test_spell_catalog.py` 运行。
