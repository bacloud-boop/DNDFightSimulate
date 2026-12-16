"""Print registration drafts from the local PHB2024 catalog. Never enable a spell."""
import argparse
import json
import re
from spell_catalog import PENDING, RUNTIME, inventory, read


def quote(text):
    return json.dumps(text, ensure_ascii=False)


def draft(spell, instant=False, point=False):
    name, title = spell['name'], spell['chineseName']
    if spell['implementation'] != PENDING:
        raise ValueError(f'{name} already has status {spell["implementation"]}')
    distance = re.sub(r'\s+', '', spell['range'])
    feet = {'自身': 0, '触碰': 5, '接触': 5}.get(distance)
    if re.fullmatch(r'[0-9]+尺', distance):
        feet = int(distance[:-1])
    timing = spell['castingTime']
    if feet is None or timing not in ('动作', '附赠动作'):
        raise ValueError(f'{name}: {timing} / {distance} requires a custom casting flow')
    identifier = ''.join(word[0].upper() + word[1:] for word in re.findall('[A-Za-z0-9]+', name))
    if not identifier or identifier[0].isdigit():
        raise ValueError(f'{name}: choose an explicit C# identifier')
    description = ' · '.join([timing, distance, '、'.join(spell['components'])]) + '。TODO_EFFECT'
    bonus = ', bonus:true' if timing == '附赠动作' else ''
    focus = ', startFocus:true' if spell['concentration'] else ''
    method = 'Instant' if instant else 'Coroutine'
    action = 'Apply' if instant else 'Resolve'
    capture = 'SelectedSpellPoint, (q, point)' if point else 'q'
    target = ', point' if point else ''
    return (f'// {title} | {name} | {", ".join(spell["classes"])}\n'
            f'new DirectSpell({quote(name)}, {quote(title)}, {quote(description)}, '
            f'{spell["level"]}, {feet}, 0{bonus}, duration:{quote(spell["duration"])}),\n'
            f'routes.{method}({quote(name)}, Draw{identifier}Choices, q => {identifier}Error(q),\n'
            f'    {capture} => {action}{identifier}(q{target}){focus});')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('spells', nargs='+', help='English key or Chinese catalog name')
    parser.add_argument('--instant', action='store_true', help='resolve synchronously')
    parser.add_argument('--point', action='store_true', help='capture a chosen map cell')
    args = parser.parse_args()
    data = json.loads(read(RUNTIME))
    inventory(data)
    drafts = []
    for key in args.spells:
        matches = [s for s in data['spells'] if key.casefold() in (s['name'].casefold(), s['chineseName'])]
        if len(matches) != 1:
            parser.error(f'Expected an unambiguous spell name: {key}')
        try:
            drafts.append(draft(matches[0], args.instant, args.point))
        except ValueError as error:
            parser.error(str(error))
    print('\n\n'.join(drafts))


if __name__ == '__main__':
    main()
