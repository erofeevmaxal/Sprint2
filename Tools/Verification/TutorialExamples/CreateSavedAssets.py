"""Reproduce the saved tutorial UI without replacing existing scene/prefab IDs.

The normal authoring entry point is Sprint2/Prepare Tutorial in Unity.
This bootstrap was used when the editor was unavailable. It only edits the
tutorial's serialized assets and the two menu prefabs; it never runs the game.
"""
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "CodeWars2/Assets/Game"
HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
IMAGE = "fe87c0e1cc204ed48ad3b37840f39efc"
TEXT = "5f7201a12d95ffc409449d95f23cf332"
BUTTON = "4e29b1a8efbd4b44bb3f3716e73f07ff"
ROUND = "4005317c7f0fb9f40ac9314c5caec3d4"
COMMON = """  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
"""
INK = (0.91, 0.94, 0.90, 1)
MUTED = (0.63, 0.69, 0.64, 1)
PANEL = (0.094, 0.125, 0.106, 1)
ACCENT = (0.773, 0.953, 0.420, 1)


def ref(value):
    return "{fileID: " + str(value) + "}"


def vec(value):
    return "{x: " + str(value[0]) + ", y: " + str(value[1]) + "}"


def color(value):
    return "{" + ", ".join(f"{key}: {v}" for key, v in zip("rgba", value)) + "}"


def quote(value):
    return json.dumps(value, ensure_ascii=False)


def guid(path):
    return re.search(r"^guid: (\w+)", Path(str(path) + ".meta").read_text(), re.M)[1]


def meta(path, folder=False):
    path = Path(path)
    target = Path(str(path) + ".meta")
    if target.exists():
        return guid(path)
    value = hashlib.md5(("Sprint2.Tutorial:" + str(path.relative_to(ASSETS))).encode()).hexdigest()
    extra = "folderAsset: yes\n" if folder else ""
    importer = "DefaultImporter" if folder else ("PrefabImporter" if path.suffix == ".prefab" else "MonoImporter")
    target.write_text(f"fileFormatVersion: 2\nguid: {value}\n{extra}{importer}:\n  externalObjects: {{}}\n"
                      + ("  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n" if importer == "MonoImporter" else "")
                      + "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    return value


class Node:
    def __init__(self, builder, name, parent=None, pos=(0, 0), size=(100, 30),
                 amin=(0.5, 0.5), amax=None, pivot=(0.5, 0.5), active=True):
        self.b = builder
        self.go, self.rect = builder.alloc(), builder.alloc()
        self.name, self.parent = name, parent
        self.pos, self.size, self.amin, self.amax, self.pivot = pos, size, amin, amax or amin, pivot
        self.active = active
        self.children = []
        self.components = [self.rect]
        self.docs = []
        builder.nodes.append(self)
        if isinstance(parent, Node):
            parent.children.append(self.rect)

    def mono(self, script, name, fields, identifier="UnityEngine.UI"):
        ident = self.b.alloc()
        self.components.append(ident)
        self.docs.append(f"--- !u!114 &{ident}\nMonoBehaviour:\n{COMMON}"
                         f"  m_GameObject: {ref(self.go)}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
                         f"  m_Script: {{fileID: 11500000, guid: {script}, type: 3}}\n"
                         f"  m_Name: \n  m_EditorClassIdentifier: {identifier}::{name}\n{fields}")
        return ident

    def renderer(self):
        ident = self.b.alloc()
        self.components.append(ident)
        self.docs.append(f"--- !u!222 &{ident}\nCanvasRenderer:\n{COMMON}"
                         f"  m_GameObject: {ref(self.go)}\n  m_CullTransparentMesh: 1\n")

    def graphic(self, tint, raycast=False):
        return f"""  m_Material: {{fileID: 0}}
  m_Color: {color(tint)}
  m_RaycastTarget: {int(raycast)}
  m_RaycastPadding: {{x: 0, y: 0, z: 0, w: 0}}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
"""

    def image(self, tint=PANEL, raycast=True, rounded=True):
        self.renderer()
        sprite = f"{{fileID: 21300000, guid: {ROUND}, type: 3}}" if rounded else ref(0)
        return self.mono(IMAGE, "UnityEngine.UI.Image", self.graphic(tint, raycast) + f"""  m_Sprite: {sprite}
  m_Type: {1 if rounded else 0}
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1
""")

    def text(self, value, font=15, tint=INK, align=0, overflow=0):
        self.renderer()
        return self.mono(TEXT, "UnityEngine.UI.Text", self.graphic(tint) + f"""  m_FontData:
    m_Font: {{fileID: 10102, guid: 0000000000000000e000000000000000, type: 0}}
    m_FontSize: {font}
    m_FontStyle: 0
    m_BestFit: 0
    m_MinSize: 10
    m_MaxSize: 40
    m_Alignment: {align}
    m_AlignByGeometry: 0
    m_RichText: 0
    m_HorizontalOverflow: 0
    m_VerticalOverflow: {overflow}
    m_LineSpacing: 1
  m_Text: {quote(value)}
""")

    def button(self, caption, font=13):
        target = self.image()
        ident = self.mono(BUTTON, "UnityEngine.UI.Button", f"""  m_Navigation:
    m_Mode: 0
    m_WrapAround: 0
    m_SelectOnUp: {{fileID: 0}}
    m_SelectOnDown: {{fileID: 0}}
    m_SelectOnLeft: {{fileID: 0}}
    m_SelectOnRight: {{fileID: 0}}
  m_Transition: 1
  m_Colors:
    m_NormalColor: {{r: 1, g: 1, b: 1, a: 1}}
    m_HighlightedColor: {{r: 0.86, g: 0.94, b: 0.86, a: 1}}
    m_PressedColor: {{r: 0.72, g: 0.82, b: 0.72, a: 1}}
    m_SelectedColor: {{r: 1, g: 1, b: 1, a: 1}}
    m_DisabledColor: {{r: 0.78, g: 0.78, b: 0.78, a: 0.5}}
    m_ColorMultiplier: 1
    m_FadeDuration: 0.1
  m_SpriteState:
    m_HighlightedSprite: {{fileID: 0}}
    m_PressedSprite: {{fileID: 0}}
    m_SelectedSprite: {{fileID: 0}}
    m_DisabledSprite: {{fileID: 0}}
  m_AnimationTriggers:
    m_NormalTrigger: Normal
    m_HighlightedTrigger: Highlighted
    m_PressedTrigger: Pressed
    m_SelectedTrigger: Selected
    m_DisabledTrigger: Disabled
  m_Interactable: 1
  m_TargetGraphic: {ref(target)}
  m_OnClick:
    m_PersistentCalls:
      m_Calls: []
""")
        Node(self.b, "Label", self, size=(-8, -4), amin=(0, 0), amax=(1, 1)).text(caption, font, align=4)
        return ident

    def serialize(self):
        components = "".join(f"  - component: {ref(c)}\n" for c in self.components)
        children = "\n" + "".join(f"  - {ref(c)}\n" for c in self.children) if self.children else " []\n"
        parent = self.parent.rect if isinstance(self.parent, Node) else (self.parent or 0)
        return (f"--- !u!1 &{self.go}\nGameObject:\n{COMMON}  serializedVersion: 6\n  m_Component:\n{components}"
                f"  m_Layer: 5\n  m_Name: {self.name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n"
                f"  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: {int(self.active)}\n"
                f"--- !u!224 &{self.rect}\nRectTransform:\n{COMMON}  m_GameObject: {ref(self.go)}\n"
                f"  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: 0, y: 0, z: 0}}\n"
                f"  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n"
                f"  m_Children:{children}  m_Father: {ref(parent)}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n"
                f"  m_AnchorMin: {vec(self.amin)}\n  m_AnchorMax: {vec(self.amax)}\n"
                f"  m_AnchoredPosition: {vec(self.pos)}\n  m_SizeDelta: {vec(self.size)}\n  m_Pivot: {vec(self.pivot)}\n"
                + "".join(self.docs))


class Builder:
    def __init__(self, start):
        self.next = start
        self.nodes = []

    def alloc(self):
        value = self.next
        self.next += 1
        return value

    def serialize(self):
        return "".join(n.serialize() for n in self.nodes)


def read_docs(path):
    return {int(re.search(r"&(\d+)", b)[1]): b for b in re.split(r"(?=^--- !u!)", path.read_text(), flags=re.M)[1:]}


def add_child(docs, parent, child):
    token = f"  - {ref(child)}"
    docs[parent] = docs[parent].replace(token + "\n", "")
    docs[parent] = re.sub(r"(  m_Children:\n(?:  - \{fileID: \d+\}\n)*)",
                          lambda m: m[1] + token + "\n", docs[parent], count=1)


def add_component(docs, go, component):
    token = f"  - component: {ref(component)}\n"
    docs[go] = docs[go].replace(token, "")
    docs[go] = re.sub(r"(  m_Component:\n(?:  - component: \{fileID: \d+\}\n)+)",
                      lambda m: m[1] + token, docs[go], count=1)


def clean(value):
    return "\n".join(line.rstrip() for line in value.splitlines()) + "\n"


def set_reference(docs, obj, field, value):
    line = f"  {field}: {ref(value)}\n"
    if re.search(r"^  " + field + ":", docs[obj], re.M):
        docs[obj] = re.sub(r"^  " + field + r":.*\n", line, docs[obj], flags=re.M)
    else:
        docs[obj] += line


def create_panel():
    folder = ASSETS / "Presentation/Tutorial/Prefabs"
    folder.mkdir(exist_ok=True)
    meta(folder, True)
    b = Builder(3800100)
    panel = Node(b, "TutorialPanel", pos=(0, -28), size=(330, -56),
                 amin=(1, 0), amax=(1, 1), pivot=(1, 0.5), active=False)
    panel.image(rounded=False)
    fields = {}
    fields["Progress"] = Node(b, "Progress", panel, pos=(16, -16), size=(260, 18),
                              amin=(0, 1), pivot=(0, 1)).text("Обучение · 1 / 6", 11, MUTED)
    fields["Title"] = Node(b, "Title", panel, pos=(16, -42), size=(280, 44),
                           amin=(0, 1), pivot=(0, 1)).text("Твоя цель", 20)
    fields["Status"] = Node(b, "Status", panel, pos=(16, 156), size=(298, 54),
                            amin=(0, 0), pivot=(0, 0)).text("Игра продолжается во время обучения.", 12, MUTED)
    viewport = Node(b, "BodyScroll", panel, pos=(0, 64), size=(-32, -312), amin=(0, 0), amax=(1, 1))
    viewport.image((0, 0, 0, 0), rounded=False)
    viewport.mono("3312d7739989d2b4e91e6319e9a96d76", "UnityEngine.UI.RectMask2D",
                  "  m_Padding: {x: 0, y: 0, z: 0, w: 0}\n  m_Softness: {x: 0, y: 0}\n")
    body = Node(b, "Body", viewport, size=(0, 200), amin=(0, 1), amax=(1, 1), pivot=(0.5, 1))
    fields["Body"] = body.text("", 15, overflow=1)
    body.mono("3245ec927659c4140ac4f8d17403cc18", "UnityEngine.UI.ContentSizeFitter",
              "  m_HorizontalFit: 0\n  m_VerticalFit: 2\n")
    fields["BodyScroll"] = viewport.mono("1aa08ab6e0800fa44ae55d278d1423e3", "UnityEngine.UI.ScrollRect", f"""  m_Content: {ref(body.rect)}
  m_Horizontal: 0
  m_Vertical: 1
  m_MovementType: 2
  m_Elasticity: 0.1
  m_Inertia: 1
  m_DecelerationRate: 0.135
  m_ScrollSensitivity: 24
  m_Viewport: {ref(viewport.rect)}
  m_HorizontalScrollbar: {{fileID: 0}}
  m_VerticalScrollbar: {{fileID: 0}}
  m_HorizontalScrollbarVisibility: 0
  m_VerticalScrollbarVisibility: 0
  m_HorizontalScrollbarSpacing: 0
  m_VerticalScrollbarSpacing: 0
  m_OnValueChanged:
    m_PersistentCalls:
      m_Calls: []
""")
    buttons = [
        ("Back", "Назад", (84, 28), (136, 34)),
        ("Next", "Далее", (246, 28), (136, 34)),
        ("Examples", "Примеры", (84, 70), (136, 34)),
        ("Restart", "Сначала", (246, 70), (136, 34)),
        ("Shooter", "Добавить «Стрелок»", (84, 114), (136, 38)),
        ("Route", "Добавить «Обход»", (246, 114), (136, 38)),
    ]
    for name, title, pos, size in buttons:
        fields[name] = Node(b, name, panel, pos=pos, size=size, amin=(0, 0)).button(title, 12)
    fields["Close"] = Node(b, "Close", panel, pos=(-24, -20), size=(28, 28), amin=(1, 1)).button("×", 20)
    component = panel.mono(guid(ASSETS / "Presentation/Tutorial/TutorialPanel.cs"),
                           "Sprint2.Presentation.Tutorial.TutorialPanel",
                           "".join(f"  {k}: {ref(v)}\n" for k, v in fields.items()), "Assembly-CSharp")
    path = folder / "TutorialPanel.prefab"
    path.write_text(HEADER + clean(b.serialize()))
    return meta(path), panel.rect, component


def update_shell(panel_guid, panel_rect, panel_component):
    path = ASSETS / "Prefabs/ProgrammingShell.prefab"
    docs = read_docs(path)
    # Only replace our deterministic IDs. Preserve all original IDs and overrides.
    docs = {i: d for i, d in docs.items() if not 3804000 <= i <= 3809999}
    b = Builder(3804000)
    help_node = Node(b, "Help", 5338604266360541586, pos=(136, -17), size=(96, 28), amin=(0, 1))
    help_button = help_node.button("Помощь", 12)
    add_child(docs, 5338604266360541586, help_node.rect)
    h = Builder(3806000)
    highlight = Node(h, "TutorialHighlight", 6576164327395995007, active=False)
    for name, amin, amax, size in [
        ("Top", (0, 1), (1, 1), (0, 3)), ("Bottom", (0, 0), (1, 0), (0, 3)),
        ("Left", (0, 0), (0, 1), (3, 0)), ("Right", (1, 0), (1, 1), (3, 0)),
    ]:
        Node(h, name, highlight, size=size, amin=amin, amax=amax).image(ACCENT, False, False)
    add_child(docs, 6576164327395995007, highlight.rect)
    base_highlight = Node(h, "TutorialBaseHighlight", 6576164327395995007, active=False)
    for name, amin, amax, size in [
        ("Top", (0, 1), (1, 1), (0, 3)), ("Bottom", (0, 0), (1, 0), (0, 3)),
        ("Left", (0, 0), (0, 1), (3, 0)), ("Right", (1, 0), (1, 1), (3, 0)),
    ]:
        Node(h, name, base_highlight, size=size, amin=amin, amax=amax).image(ACCENT, False, False)
    add_child(docs, 6576164327395995007, base_highlight.rect)
    add_child(docs, 6576164327395995007, 3808001)
    add_component(docs, 7069212103436050088, 3809000)
    docs[3808000] = f"""--- !u!1001 &3808000
PrefabInstance:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Modification:
    serializedVersion: 3
    m_TransformParent: {{fileID: 6576164327395995007}}
    m_Modifications: []
    m_RemovedComponents: []
    m_RemovedGameObjects: []
    m_AddedGameObjects: []
    m_AddedComponents: []
  m_SourcePrefab: {{fileID: 100100000, guid: {panel_guid}, type: 3}}
"""
    docs[3808001] = f"""--- !u!224 &3808001 stripped
RectTransform:
  m_CorrespondingSourceObject: {{fileID: {panel_rect}, guid: {panel_guid}, type: 3}}
  m_PrefabInstance: {{fileID: 3808000}}
  m_PrefabAsset: {{fileID: 0}}
"""
    docs[3808002] = f"""--- !u!114 &3808002 stripped
MonoBehaviour:
  m_CorrespondingSourceObject: {{fileID: {panel_component}, guid: {panel_guid}, type: 3}}
  m_PrefabInstance: {{fileID: 3808000}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid(ASSETS / 'Presentation/Tutorial/TutorialPanel.cs')}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::Sprint2.Presentation.Tutorial.TutorialPanel
"""
    docs[3809000] = f"""--- !u!114 &3809000
MonoBehaviour:
{COMMON}  m_GameObject: {{fileID: 7069212103436050088}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid(ASSETS / 'Presentation/Tutorial/TutorialController.cs')}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: Assembly-CSharp::Sprint2.Presentation.Tutorial.TutorialController
  Menu: {{fileID: 5238276621329115738}}
  Editor: {{fileID: 3218113376994766874}}
  Content: {{fileID: 6260848349262935773}}
  Panel: {{fileID: 3808002}}
  MatchControls: {{fileID: 8055443550765629085}}
  OpenButton: {ref(help_button)}
  Highlight: {ref(highlight.rect)}
  BaseHighlight: {ref(base_highlight.rect)}
  ShooterExample: {{fileID: 4900000, guid: {guid(ASSETS / 'Programming/Examples/Shooter.xml')}, type: 3}}
  RouteExample: {{fileID: 4900000, guid: {guid(ASSETS / 'Programming/Examples/ShortRoute.xml')}, type: 3}}
"""
    path.write_text(HEADER + "".join(clean(d) if 3804000 <= i <= 3809999 else d
                                    for i, d in docs.items()) + clean(b.serialize()) + clean(h.serialize()))


def update_menu():
    path = ASSETS / "Presentation/Menu/Prefabs/StartMenu.prefab"
    docs = {i: d for i, d in read_docs(path).items() if not 3810000 <= i <= 3810999}
    b = Builder(3810000)
    node = Node(b, "Tutorial", 725909662547797237, pos=(0, -160), size=(440, 44))
    button = node.button("Обучение", 15)
    add_child(docs, 725909662547797237, node.rect)
    set_reference(docs, 1636920846325167318, "TutorialButton", button)
    path.write_text(HEADER + "".join(docs.values()) + clean(b.serialize()))


if __name__ == "__main__":
    meta(ASSETS / "Editor/Tutorial", True)
    meta(ASSETS / "Editor/Tutorial/TutorialAssets.cs")
    update_shell(*create_panel())
    update_menu()
    print("Saved tutorial panel and both menu prefab connections.")
