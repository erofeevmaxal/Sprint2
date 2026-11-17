from pathlib import Path
import re
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[3] / 'CodeWars2/Assets/Game/Programming/UI'
for filename in ('ProgramExamples.cs', 'RobotShootingExample.cs'):
    path = root / filename
    text = path.read_text(encoding='utf-8-sig')
    match = re.search(r'@"(<xml>.*?</xml>)";', text, re.S)
    document = ET.fromstring(match[1].replace('""', '"'))
    for block in document.iter('block'):
        kind = block.attrib['type']
        if kind in ('unit_move_to_point', 'unit_move_seconds', 'unit_move_distance'):
            block.attrib['type'] = 'unit_navigate_to_object'
            old = block.find("field[@name='SECONDS']")
            if old is None:
                old = block.find("field[@name='DISTANCE']")
            if old is not None:
                block.remove(old)
                value = ET.SubElement(block, 'value', name='ENTITY')
                ET.SubElement(value, 'block', type='unit_request_point', id=block.attrib['id'] + '-point')
            else:
                block.find("value[@name='POSITION']").attrib['name'] = 'ENTITY'
        if kind == 'unit_start_shooting_target':
            block.attrib['type'] = 'unit_start_shooting'
        if kind == 'unit_wait_until':
            block.attrib['type'] = 'unit_wait'
            ET.SubElement(block, 'field', name='MODE').text = 'CONDITION'
        if kind == 'unit_wait':
            old = block.find("field[@name='SECONDS']")
            if old is not None:
                seconds = old.text
                block.remove(old)
                ET.SubElement(block, 'field', name='MODE').text = 'TIME'
                value = ET.SubElement(block, 'value', name='SECONDS_VALUE')
                number = ET.SubElement(value, 'block', type='unit_int', id=block.attrib['id'] + '-seconds')
                ET.SubElement(number, 'field', name='VALUE').text = seconds
        optional = []
        for name in ('AMOUNT', 'DISTANCE', 'TARGET', 'RANGE', 'PREDICATE'):
            if block.find(f"value[@name='{name}']") is not None and block.attrib['type'] in (
                'unit_take_paint', 'unit_navigate_to_object', 'unit_start_shooting', 'unit_wait'):
                optional.append(name)
        if optional:
            mutation = ET.Element('mutation', inputs=','.join(optional))
            block.insert(0, mutation)
    ET.indent(document, space='  ')
    xml = ET.tostring(document, encoding='unicode').replace('"', '""')
    text = text[:match.start(1)] + xml + text[match.end(1):]
    path.write_text(text, encoding='utf-8')
