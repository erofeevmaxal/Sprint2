/* Compatibility probe only. Nothing in this workspace executes game code. */
const workspace = Blockly.inject('workspace', {
  media: 'vendor/media/',
  toolbox: {
    kind: 'categoryToolbox',
    contents: [
      { kind: 'category', name: 'Условия', colour: '210', contents: [{ kind: 'block', type: 'controls_if' }, { kind: 'block', type: 'logic_compare' }] },
      { kind: 'category', name: 'Циклы', colour: '120', contents: [{ kind: 'block', type: 'controls_repeat_ext' }, { kind: 'block', type: 'controls_forEach' }] },
      { kind: 'category', name: 'Значения', colour: '230', contents: [{ kind: 'block', type: 'math_number' }, { kind: 'block', type: 'text' }, { kind: 'block', type: 'lists_create_with' }] },
      { kind: 'category', name: 'Переменные', colour: '330', custom: 'VARIABLE' }
    ]
  },
  grid: { spacing: 24, length: 2, colour: '#ccd6e4', snap: true },
  zoom: { controls: true, wheel: true, startScale: 1 },
  trashcan: true
});

function report(type, value) {
  document.getElementById('status').textContent = value;
  window.Unity.call(JSON.stringify({ type, value, version: Blockly.VERSION }));
}

window.probe = {
  check() {
    const saved = Blockly.serialization.workspaces.save(workspace);
    const scratch = new Blockly.Workspace();
    Blockly.serialization.workspaces.load(saved, scratch);
    const count = scratch.getAllBlocks(false).length;
    scratch.dispose();
    report('check', `Связь JS ↔ C# работает. Блоков: ${count}. Сохранение/загрузка: OK.`);
  },
  addSample() {
    const number = workspace.newBlock('math_number');
    number.setFieldValue(3, 'NUM');
    number.initSvg();
    number.render();
    number.moveBy(70, 70);
    this.check();
  }
};
document.getElementById('check').addEventListener('click', () => window.probe.check());
new ResizeObserver(() => Blockly.svgResize(workspace)).observe(document.getElementById('workspace'));
workspace.addChangeListener(event => {
  if (!event.isUiEvent && !workspace.isDragging()) report('changed', `Блоков: ${workspace.getAllBlocks(false).length}`);
});
report('ready', `Blockly ${Blockly.VERSION} загружен локально. Перетащи блок из левой панели.`);
