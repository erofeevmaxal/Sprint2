import json
from pathlib import Path

folder = Path(__file__).resolve().parents[3] / 'CodeWars2/Assets/Game/Programming/Blocks'
definitions = json.loads((folder / 'unit.json').read_text(encoding='utf-8-sig'))

def value(name, kind):
    return {'type': 'input_value', 'name': name, 'check': kind}

def block(kind, message, args, output=None, color=30):
    result = {'type': kind, 'message0': message, 'args0': args, 'colour': color}
    if output:
        result['output'] = output
    else:
        result.update(previousStatement=None, nextStatement=None)
    return result

added = [
    block('unit_action_succeeded', 'Последний запуск или подъезд успешен', [], 'Bool', 120),
    block('unit_map_object', 'Объект %1', [{'type': 'field_input', 'name': 'OBJECT', 'text': 'Выбрать на карте'}], 'Entity'),
    block('unit_nearest_painter', 'Ближайший свой или нейтральный кружок', [], 'Entity'),
    block('unit_object_near', 'Объект %1 не дальше %2 клеток', [value('ENTITY', 'Entity'), value('RADIUS', 'Int')], 'Bool', 120),
    block('unit_launch_object', 'Запустить кружок %1 угол %2 сила %3', [value('ENTITY', 'Entity'), value('ANGLE', 'Int'), value('FORCE', 'Int')]),
    block('unit_launch_nearest', 'Запустить ближайший доступный кружок: угол %1 сила %2', [value('ANGLE', 'Int'), value('FORCE', 'Int')]),
    block('unit_move_to_object', 'Ехать прямо к %1 до расстояния %2', [value('ENTITY', 'Entity'), value('DISTANCE', 'Int')], color=210),
    block('unit_navigate_to_object', 'Ехать к %1 объезжая препятствия, до расстояния %2', [value('ENTITY', 'Entity'), value('DISTANCE', 'Int')], color=210),
]
types = {item['type'] for item in added}
definitions = [item for item in definitions if item['type'] not in types] + added
(folder / 'unit.json').write_text(json.dumps(definitions, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
toolbox = json.loads((folder / 'toolbox.json').read_text(encoding='utf-8-sig'))
for category in toolbox['BlockCategoryList']:
    category['BlockList'] = [item for item in category['BlockList'] if item not in types]
    if category['CategoryName'] == 'unit':
        category['BlockList'] = ['unit_launch_object', 'unit_launch_nearest'] + category['BlockList'] + ['unit_move_to_object', 'unit_navigate_to_object']
    if category['CategoryName'] == 'entities':
        category['BlockList'] += ['unit_map_object', 'unit_nearest_painter', 'unit_object_near']
    if category['CategoryName'] == 'control':
        category['BlockList'] += ['unit_action_succeeded']
(folder / 'toolbox.json').write_text(json.dumps(toolbox, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
