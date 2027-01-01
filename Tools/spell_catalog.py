"""Shared, read-only C# catalog scan and deterministic spell inventory generation."""
from collections import Counter
from pathlib import Path
import json
import re

ROOT = Path(__file__).resolve().parents[1]
RUNTIME = ROOT / 'Assets/Resources/Rules2024/Spells.json'
MIRROR = ROOT / 'Docs/FreeSpellInventory.json'
GUIDE = ROOT / 'Docs/FeatureGuide.md'
README = ROOT / 'README.md'
SCRIPTS = ROOT / 'Assets/Scripts'
COMBAT, LEARNING, PENDING = 'combat_implemented', 'learning_only', 'not_implemented'
# Only the first four constructor arguments are needed. Descriptions can contain escaped quotes.
DIRECT = re.compile(r'^\s*new\s+DirectSpell\s*\(\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,'
                    r'\s*"(?:[^"\\]|\\.)*"\s*,\s*(\d+)\s*,', re.M)


def read(path):
    return path.read_text(encoding='utf-8-sig')


def unique(names, label):
    duplicates = [key for key, count in Counter(names).items() if count > 1]
    if duplicates:
        raise ValueError(f'Duplicate {label}: {duplicates}')


def runtime_catalog():
    source = read(SCRIPTS / 'DirectSpell.cs')
    panel = read(SCRIPTS / 'SpellLibrary.cs')
    if 'TODO_EFFECT' in source:
        raise ValueError('Incomplete spell draft in DirectSpell.cs')
    entries = DIRECT.findall(source)
    if not entries or len(entries) != len(re.findall(r'^\s*new\s+DirectSpell\s*\(', source, re.M)):
        raise ValueError('Unreadable DirectSpell definition. Use literal names, description and level.')
    unique([key for key, _, _ in entries], 'DirectSpell')
    direct = {key: (title, int(level)) for key, title, level in entries}

    def names(field):
        block = re.search(rf'\b{field}\s*=\s*new HashSet<string>[^{{]*{{([^}}]*)}};', panel)
        if not block:
            raise ValueError(f'Missing {field} in SpellLibrary')
        return re.findall(r'"([^"]+)"', block[1])

    combat = [*direct, 'Acid Splash', *names('ReactionSpells')]
    learning = names('LearningOnly')
    unique(combat + learning, 'spell registration')
    return direct, combat, learning


def inventory(data):
    direct, combat, learning = runtime_catalog()
    spells = data['spells']
    unique([s['name'] for s in spells], 'metadata')
    if len(spells) != data['count'] or len(spells) != 391:
        raise ValueError('Expected 391 PHB2024 records')
    by_name = {s['name']: s for s in spells}
    unknown = set(combat + learning) - by_name.keys()
    if unknown:
        raise ValueError(f'Unknown spell keys: {unknown}')
    for name, (_, level) in direct.items():
        if by_name[name]['level'] != level:
            raise ValueError(f'Wrong spell level: {name}')
    statuses = {name: COMBAT for name in combat}
    statuses.update({name: LEARNING for name in learning})
    for s in spells:
        if 'Artificer' in s['classes'] or set(s['components']) - {'声音', '姿势'} or '仪式' in s['castingTime']:
            raise ValueError('Excluded class, component or casting time: ' + s['name'])
        # The mirrored translation lists the older one-minute casting time.
        # 2024 Free Rules, spell-descriptions#DrawmijsInstantSummons.
        if s['name'] == 'Drawmij’s Instant Summons':
            s['castingTime'] = '动作'
        s['implementation'] = statuses.get(s['name'], PENDING)
    return direct, combat, learning


def replace_once(source, pattern, content):
    updated, count = re.subn(pattern, lambda _: content, source, flags=re.M)
    if count != 1:
        raise ValueError(f'Expected one document section, found {count}: {pattern}')
    return updated


def outputs(data):
    direct, combat, learning = inventory(data)
    by_name = {s['name']: s for s in data['spells']}
    total, done, study = len(by_name), len(combat), len(learning)
    pending = total - done - study
    counts = f'{study}项仅供学习、{pending}项待接入'
    readme = replace_once(read(README), r'^法术目录共 \*\*\d+项\*\*：\d+项已接入结算、\d+项仅供学习、\d+项待接入',
                          f'法术目录共 **{total}项**：{done}项已接入结算、{counts}')
    guide = replace_once(read(GUIDE), r'^\| 法术目录 \| .* \|$',
                         f'| 法术目录 | {total}项元数据：{done}项标记为已接入结算、{counts} |')
    rows = [f'以下{done}项按法术详情名称列出，具体已实现范围及限制以法术详情为准。', '',
            '| 环阶 | 法术 |', '| --- | --- |']
    for level in range(10):
        label = f'{level}环' if level else '戏法'
        titles = [direct[k][0] if k in direct else by_name[k]['chineseName']
                  for k in combat if by_name[k]['level'] == level]
        rows.append(f'| {label} | {"、".join(titles)} |')
    titles = '、'.join(by_name[k]['chineseName'] for k in learning)
    note = f'其余{pending}项保留元数据与简概，尚不能按完整效果使用。' if pending else '结算入口的覆盖范围请参阅各法术说明。'
    rows.extend(['', f'仅供学习的{study}项包括{titles}。{note}'])
    guide = replace_once(guide, r'^以下\d+项按[^\n]*\n\n\| 环阶 \| 法术 \|\n(?:\|[^\n]+\n){11}\n仅供学习的\d+项[^\n]*$',
                         '\n'.join(rows))
    encoded = json.dumps(data, ensure_ascii=False, indent=2) + '\n'
    return {RUNTIME: encoded, MIRROR: encoded, README: readme, GUIDE: guide}


def sync(data, write=False):
    # Finish parsing and validating all inputs before touching any generated files.
    expected = outputs(data)
    changed = [path for path, body in expected.items() if not path.exists() or read(path) != body]
    if changed and not write:
        raise ValueError('Stale spell data: ' + ', '.join(str(p.relative_to(ROOT)) for p in changed)
                         + '. Run python Tools/check-spell-status.py --sync')
    for path in changed:
        path.write_text(expected[path], encoding='utf-8')
        print('Updated', path.relative_to(ROOT))
    return Counter(s['implementation'] for s in data['spells'])
