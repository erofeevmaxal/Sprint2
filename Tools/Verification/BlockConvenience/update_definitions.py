import json
from pathlib import Path

root = Path(__file__).resolve().parents[3] / 'CodeWars2/Assets/Game/Programming/Blocks'
blocks = json.loads((root / 'unit.json').read_text(encoding='utf-8-sig'))
by_type = {b['type']: b for b in blocks}

def field(name, options):
    return dict(type='field_dropdown', name=name, options=options)

def value(name, check):
    return dict(type='input_value', name=name, check=check)

def define(name, message, args, output=None):
    block = dict(type=name, message0=message, args0=args, colour=210)
    if output:
        block['output'] = output
    else:
        block.update(previousStatement=None, nextStatement=None)
    if name in by_type:
        by_type[name].clear()
        by_type[name].update(block)
    else:
        blocks.append(block)
        by_type[name] = block
    return by_type[name]

target = ['Entity', 'Position']
plus_range = field('ADD', [['+', 'NONE'], ['Добавить дальность', 'RANGE']])
define('unit_move_to_object', 'Ехать в сторону %1', [value('ENTITY', target)])
define('unit_navigate_to_object', 'Найти путь до %1 %2', [value('ENTITY', target), field('ADD', [['+', 'NONE'], ['Добавить расстояние остановки', 'DISTANCE']])])['mutator'] = 'program_options'
define('unit_push_object', 'Толчок в сторону %1', [value('TARGET', target)])
define('unit_turn_to', 'Повернуться к %1', [value('POSITION', target)])
define('unit_turn', 'Повернуть %1 %2', [field('MODE', [['на угол', 'RELATIVE'], ['до направления', 'ABSOLUTE']]), dict(type='field_angle', name='DEGREES', angle=90, gap=0)])
define('unit_explore', 'Исследуя область %1 каждые %2 сек делать %3', [value('AREA', 'Area'), value('INTERVAL', 'Int'), dict(type='input_statement', name='BODY')])
define('unit_break', 'Выйти из цикла', [])
define('unit_take_paint', 'Забрать краску источника %1', [field('ADD', [['+', 'NONE'], ['Ограничить количество', 'AMOUNT']])])['mutator'] = 'program_options'
define('unit_shoot_target', 'Выстрелить в цель %1 %2', [value('TARGET', target), plus_range])['mutator'] = 'program_options'
define('unit_start_shooting', 'Начать стрелять вперёд непрерывно %1', [field('ADD', [['+', 'NONE'], ['Добавить дальность', 'RANGE'], ['Добавить цель: объект', 'TARGET_OBJECT'], ['Добавить цель: позиция', 'TARGET_POSITION']])])['mutator'] = 'program_options'
define('unit_nearest_object', 'Ближайший объект %1', [field('ADD', [['+', 'NONE'], ['Указать тип', 'KIND']])], 'Entity')['mutator'] = 'program_options'
define('unit_distance', 'Расстояние до %1', [value('TARGET', target)], 'Int')
define('unit_wait', 'Ждать %1 %2 %3', [field('MODE', [['время', 'TIME'], ['условие', 'CONDITION']]), dict(type='input_dummy', name='MODE_ROW'), value('SECONDS_VALUE', 'Int')])['mutator'] = 'program_wait'
define('unit_change_state', 'Перейти в состояние %1', [field('STATE', [['Нет состояний', '']])])
define('unit_create', 'Запомнить %1 = %2', [dict(type='field_input', name='NAME', text='переменная'), value('VALUE', None)])
by_type['unit_list_count']['message0'] = 'Размер списка %1'
by_type['unit_state']['message0'] = '%1 %2 нач. %3 по умолч. %4'
for option in by_type['unit_kind_value']['args0'][0]['options']:
    if option[1] in ('Ability', 'Upgrade'):
        option[:] = ['Апгрейд (подбираемый)', 'Upgrade']

procedures = json.loads((root.parents[2] / 'ThirdParty/UBlockly/Source/JsonBlocks/procedures.json').read_text(encoding='utf-8-sig'))
for procedure in procedures:
    if procedure['type'] not in ('procedures_defnoreturn', 'procedures_callnoreturn'):
        continue
    if procedure['type'] == 'procedures_defnoreturn':
        procedure['message0'] = 'Свой блок %1 %2'
        procedure['args0'][0]['text'] = 'Мой блок'
    if procedure['type'] not in by_type:
        blocks.append(procedure)

for b in blocks:
    if b.get('output') in ('Bool', 'Position', 'Entity'):
        b['colour'] = {'Bool': 0, 'Position': 215, 'Entity': 50}[b['output']]

categories = [
    ('unit', '#355B75', ['move_to_object', 'navigate_to_object', 'explore', 'turn', 'turn_to', 'push_object']),
    ('shooting', '#8B4C35', ['shoot', 'shoot_target', 'start_shooting', 'stop_shooting']),
    ('buildings', '#71512F', ['base', 'launch_cannon', 'building_available', 'building_percent']),
    ('map', '#355B75', ['map_point', 'map_area']),
    ('entities', '#71512F', ['nearest_object', 'nearest_matching', 'matching_objects', 'candidate', 'nearby', 'nearest_enemy']),
    ('values', '#494F7D', ['self', 'area_from_points', 'entity_position', 'entity_team', 'entity_type', 'team_value', 'kind_value', 'int', 'bool', 'building_kind', 'building_area']),
    ('calculation', '#46613D', ['distance', 'list_count', 'compare', 'logic', 'not', 'switch', 'case', 'action_succeeded']),
    ('paint', '#3D665F', ['take_paint', 'source_paint', 'source_connected', 'nearest_connected_point']),
    ('requests', '#556A34', ['request_point', 'request_object', 'request_ready']),
    ('variables', '#67425D', ['create', 'get']),
    ('control', '#46613D', ['state', 'change_state', 'if', 'repeat', 'wait', 'break']),
]
toolbox = dict(Style='Classic', BlockCategoryList=[dict(CategoryName=n, ColorHex=c, BlockList=['unit_' + t for t in ts]) for n, c, ts in categories])
toolbox['BlockCategoryList'].append(dict(CategoryName='PROCEDURE', ColorHex='#805898', BlockList=['procedures_defnoreturn', 'procedures_callnoreturn']))
toolbox['BlockCategoryList'].append(dict(CategoryName='context', ColorHex='#71512F', BlockList=[]))
labels = dict(unit='Перемещение', shooting='Стрельба', buildings='Строения', map='Указать на карте', entities='Поиск', values='Значения типа', calculation='Вычисление', paint='Краска', requests='Запросы', variables='Переменные', control='Логика', procedures='Свои блоки')
labels.update(context='Выбранный объект', PROCEDURES_NAME='Название', PROCEDURES_MUTATORCONTAINER_TITLE='Параметры', PROCEDURES_MUTATORARG_TITLE='Параметр')
labels['PROCEDURE'] = 'Свои блоки'
for name, data in [('unit.json', blocks), ('toolbox.json', toolbox), ('ru.json', labels)]:
    (root / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
