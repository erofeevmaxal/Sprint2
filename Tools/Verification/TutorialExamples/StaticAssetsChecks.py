"""Read-only checks for tutorial XML, Unity meta files and saved prefab links.

Uses only Python's standard library. This checks serialized structure, not Unity
import, C# compilation, rendering or game behaviour.
"""

import json
import re
from pathlib import Path
from xml.etree import ElementTree as ET


ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "CodeWars2/Assets"
GAME = ASSETS / "Game"
HEADER = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n", re.M)
REFERENCE = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: \d+)?\}")
GUID = re.compile(r"^guid: ([0-9a-f]{32})$", re.M)


def require(condition, message):
    if not condition:
        raise AssertionError(message)


def text(path):
    return Path(path).read_text(encoding="utf-8-sig")


def asset_guid(path):
    meta = Path(str(path) + ".meta")
    require(meta.is_file(), f"Missing meta: {meta.relative_to(ROOT)}")
    matches = GUID.findall(text(meta))
    require(len(matches) == 1, f"Invalid GUID in {meta.relative_to(ROOT)}")
    return matches[0]


def field(block, name):
    value = block.find(f"field[@name='{name}']")
    require(value is not None, f"Missing XML field {name}")
    return value.text


def chain(block):
    result = []
    while block is not None:
        result.append(block.attrib["type"])
        block = block.find("next/block")
    return result


def check_examples():
    programming = GAME / "Programming"
    definitions = {block["type"] for block in json.loads(text(programming / "Blocks/unit.json"))}
    palette = {kind for category in json.loads(text(programming / "Blocks/toolbox.json"))["BlockCategoryList"]
               for kind in category["BlockList"]}
    all_ids = set()
    for name in ("Shooter", "ShortRoute"):
        xml = ET.fromstring(text(programming / "Examples" / f"{name}.xml"))
        require(xml.tag == "xml", f"{name}: expected Blockly XML root")
        blocks = list(xml.iter("block"))
        ids = [block.get("id") for block in blocks]
        require(all(ids) and len(set(ids)) == len(ids) and not all_ids.intersection(ids),
                f"{name}: missing or duplicate source block IDs")
        all_ids.update(ids)
        require(all(block.attrib["type"] in definitions & palette for block in blocks),
                f"{name}: unknown/hidden block in example")
        require(not any(block.attrib["type"].startswith("unit_map_") for block in blocks),
                f"{name}: map references must not be stored in examples")
        states = {field(block, "NAME"): block for block in xml.findall("block")}
        require(len(xml.findall("block")) == 2 and set(states) == {"start", "update"},
                f"{name}: expected exactly start and update")
        for state_name, initial, default in (("start", "TRUE", "FALSE"), ("update", "FALSE", "TRUE")):
            state = states[state_name]
            require(state.attrib["type"] == "unit_state" and field(state, "INITIAL") == initial
                    and field(state, "DEFAULT") == default, f"{name}: wrong state markers")
        if name == "Shooter":
            require(states["start"].find("next") is None, "Shooter start must be empty")
            require(chain(states["update"].find("next/block")) == ["unit_shoot", "unit_wait"],
                    "Shooter must only attack and wait in update")
        else:
            repeat = states["start"].find("next/block")
            require(chain(repeat) == ["unit_repeat"] and field(repeat, "MODE") == "COUNT"
                    and field(repeat, "COUNT") == "4", "ShortRoute must repeat four times only in start")
            require(repeat.find("mutation").attrib == {"mode": "COUNT", "count": "4"},
                    "ShortRoute repeat mutation changed")
            move = repeat.find("statement[@name='BODY']/block")
            require(chain(move) == ["unit_move_forward", "unit_turn"] and field(move, "DISTANCE") == "1",
                    "ShortRoute must only move one cell then turn")
            turn = move.find("next/block")
            require(field(turn, "MODE") == "RELATIVE" and field(turn, "DEGREES") == "90"
                    and turn.find("mutation").get("mode") == "RELATIVE", "ShortRoute turn changed")
            require(chain(states["update"].find("next/block")) == ["unit_wait"],
                    "ShortRoute update must not restart movement")
        waits = [block for block in blocks if block.attrib["type"] == "unit_wait"]
        require(len(waits) == 1, f"{name}: expected one wait")
        wait = waits[0]
        seconds = wait.find("value[@name='SECONDS_VALUE']/block")
        require(field(wait, "MODE") == "TIME" and seconds is not None
                and seconds.attrib["type"] == "unit_int" and field(seconds, "VALUE") == "1",
                f"{name}: expected current one-second wait form")
        print(f"PASS {name}: exact XML tree, mutations, current palette, IDs and no map references")


def check_metas():
    inventory = {}
    for meta in ASSETS.rglob("*.meta"):
        matches = GUID.findall(text(meta))
        if len(matches) == 1:
            inventory.setdefault(matches[0], []).append(Path(str(meta)[:-5]))
    roots = (GAME / "Programming/Examples", GAME / "Presentation/Tutorial", GAME / "Editor/Tutorial")
    targets = [GAME / "Programming/UI/NativeProgrammingEditor.Examples.cs",
               GAME / "Presentation/Simulation/MatchControlsView.Tutorial.cs"]
    for directory in roots:
        targets.append(directory)
        targets.extend(path for path in directory.rglob("*") if path.suffix != ".meta")
    for path in targets:
        guid = asset_guid(path)
        require(inventory.get(guid) == [path], f"New asset GUID is not unique: {path.relative_to(ROOT)}")
        meta = text(str(path) + ".meta")
        if path.is_dir():
            require("folderAsset: yes" in meta, f"Missing folder flag: {path}")
        if path.suffix == ".xml":
            require("TextScriptImporter:" in meta, f"XML is not configured as TextAsset: {path}")
        if path.suffix == ".prefab":
            require("PrefabImporter:" in meta, f"Prefab importer missing: {path}")
    print(f"PASS {len(targets)} new tutorial assets/folders: meta presence, GUID uniqueness and importers")
    return {guid: paths[0] for guid, paths in inventory.items() if len(paths) == 1}


class Prefab:
    def __init__(self, path):
        self.path = path
        content = text(path)
        sections = list(HEADER.finditer(content))
        self.objects = {}
        for index, match in enumerate(sections):
            ident = int(match[2])
            require(ident not in self.objects, f"{path.name}: duplicate fileID {ident}")
            end = sections[index + 1].start() if index + 1 < len(sections) else len(content)
            self.objects[ident] = (int(match[1]), bool(match[3]), content[match.end():end])
        require(self.objects, f"{path.name}: no serialized objects")

    def value(self, ident, name):
        match = re.search(r"^  " + re.escape(name) + r": (.*)$", self.objects[ident][2], re.M)
        require(match is not None, f"{self.path.name}:{ident}: missing {name}")
        return match[1]

    def reference(self, ident, name):
        match = REFERENCE.fullmatch(self.value(ident, name))
        require(match is not None, f"{self.path.name}:{ident}: invalid reference {name}")
        return int(match[1]), match[2]

    def local(self, ident, name):
        target, guid = self.reference(ident, name)
        require(guid is None and target in self.objects, f"{self.path.name}:{ident}: unbound {name}")
        return target

    def component(self, script_guid):
        matches = [ident for ident, (kind, _, body) in self.objects.items()
                   if kind == 114 and f"m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}" in body]
        require(len(matches) == 1, f"{self.path.name}: expected one component for {script_guid}")
        return matches[0]

    def expect_type(self, ident, name):
        require(self.value(ident, "m_EditorClassIdentifier").endswith("::" + name),
                f"{self.path.name}:{ident}: expected {name}")

    def check_references(self, inventory, cache):
        for ident, (kind, stripped, body) in self.objects.items():
            for match in REFERENCE.finditer(body):
                target, guid = int(match[1]), match[2]
                if target == 0:
                    continue
                if guid is None:
                    require(target in self.objects, f"{self.path.name}:{ident}: dangling fileID {target}")
                elif guid in inventory and inventory[guid].suffix == ".prefab" and target != 100100000:
                    external = inventory[guid]
                    if external not in cache:
                        cache[external] = Prefab(external)
                    require(target in cache[external].objects,
                            f"{self.path.name}:{ident}: missing external prefab fileID {target} in {external.name}")
            if stripped:
                continue
            if kind == 1:
                for target in map(int, re.findall(r"^  - component: \{fileID: (-?\d+)\}$", body, re.M)):
                    require(self.objects[target][0] != 1 and self.reference(target, "m_GameObject") == (ident, None),
                            f"{self.path.name}:{ident}: wrong component owner for {target}")
            if kind in (4, 224):
                children = re.search(r"^  m_Children:\n((?:  - .*\n)*)", body, re.M)
                if children:
                    for child in map(int, re.findall(r"fileID: (-?\d+)", children[1])):
                        require(self.objects[child][0] in (4, 224), f"{self.path.name}: child is not a transform")
                        if self.objects[child][1]:
                            instance = self.local(child, "m_PrefabInstance")
                            parent = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", self.objects[instance][2])
                            require(parent is not None and int(parent[1]) == ident,
                                    f"{self.path.name}: wrong nested prefab parent for {child}")
                        else:
                            require(self.reference(child, "m_Father") == (ident, None),
                                    f"{self.path.name}: inconsistent transform parent for {child}")
        print(f"PASS {self.path.name}: {len(self.objects)} local objects, component ownership and prefab references")


def check_prefabs(inventory):
    shell = Prefab(GAME / "Prefabs/ProgrammingShell.prefab")
    menu = Prefab(GAME / "Presentation/Menu/Prefabs/StartMenu.prefab")
    panel = Prefab(GAME / "Presentation/Tutorial/Prefabs/TutorialPanel.prefab")
    cache = {item.path: item for item in (shell, menu, panel)}
    for item in (shell, menu, panel):
        item.check_references(inventory, cache)

    panel_guid = asset_guid(GAME / "Presentation/Tutorial/TutorialPanel.cs")
    panel_component = panel.component(panel_guid)
    for field_name in ("Title", "Body", "Progress", "Status"):
        panel.expect_type(panel.local(panel_component, field_name), "UnityEngine.UI.Text")
    for field_name in ("Back", "Next", "Close", "Examples", "Shooter", "Route", "Restart"):
        panel.expect_type(panel.local(panel_component, field_name), "UnityEngine.UI.Button")
    scroll = panel.local(panel_component, "BodyScroll")
    panel.expect_type(scroll, "UnityEngine.UI.ScrollRect")
    body = panel.local(panel_component, "Body")
    require(panel.reference(panel.local(scroll, "m_Content"), "m_GameObject") == panel.reference(body, "m_GameObject"),
            "Tutorial scroll content must point to Body text's transform")
    require(panel.value(panel.local(panel_component, "m_GameObject"), "m_IsActive") == "0",
            "Tutorial panel must be saved inactive")

    controller = shell.component(asset_guid(GAME / "Presentation/Tutorial/TutorialController.cs"))
    for field_name, expected in (("Menu", "Sprint2.Programming.ProgrammingMenu"),
                                 ("Editor", "Sprint2.Programming.NativeProgrammingEditor"),
                                 ("Panel", "Sprint2.Presentation.Tutorial.TutorialPanel"),
                                 ("MatchControls", "Sprint2.Presentation.Simulation.MatchControlsView"),
                                 ("OpenButton", "UnityEngine.UI.Button")):
        shell.expect_type(shell.local(controller, field_name), expected)
    for field_name in ("Content", "Highlight"):
        require(shell.objects[shell.local(controller, field_name)][0] == 224, f"{field_name} must be a RectTransform")
    for field_name, filename in (("ShooterExample", "Shooter.xml"), ("RouteExample", "ShortRoute.xml")):
        require(shell.reference(controller, field_name) == (4900000, asset_guid(GAME / "Programming/Examples" / filename)),
                f"Wrong TextAsset binding: {field_name}")
    linked_panel = shell.local(controller, "Panel")
    require(shell.reference(linked_panel, "m_CorrespondingSourceObject") == (panel_component, asset_guid(panel.path)),
            "Shell does not reference the saved tutorial panel component")
    start_menu = menu.component(asset_guid(GAME / "Presentation/Menu/UI/StartMenuView.cs"))
    menu.expect_type(menu.local(start_menu, "TutorialButton"), "UnityEngine.UI.Button")
    print("PASS tutorial bindings: menu button, controller, panel controls, scroll content and both TextAssets")


if __name__ == "__main__":
    check_examples()
    check_prefabs(check_metas())
    print("PASS static asset checks. Unity import/compilation/runtime checks remain separate.")
