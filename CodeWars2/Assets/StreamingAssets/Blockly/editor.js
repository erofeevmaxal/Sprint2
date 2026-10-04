/* global Blockly, Unity */
'use strict';
Blockly.defineBlocksWithJsonArray([
  { type: 'unit_start', message0: 'Старт', nextStatement: null, colour: 160, deletable: false },
  { type: 'unit_forward', message0: 'Вперёд на клетку', previousStatement: null, nextStatement: null, colour: 210 },
  { type: 'unit_turn', message0: 'Повернуть %1', args0: [{ type: 'field_dropdown', name: 'SIDE', options: [['направо ↻', 'R'], ['налево ↺', 'L']] }], previousStatement: null, nextStatement: null, colour: 210 },
  { type: 'unit_wait', message0: 'Ждать 0,5 секунды', previousStatement: null, nextStatement: null, colour: 40 },
  { type: 'unit_repeat', message0: 'Повторить %1 раз %2 %3', args0: [{ type: 'field_number', name: 'COUNT', value: 4, min: 1, max: 64, precision: 1 }, { type: 'input_dummy' }, { type: 'input_statement', name: 'BODY' }], previousStatement: null, nextStatement: null, colour: 120 }
]);

const workspace = Blockly.inject('workspace', {
  toolbox: { kind: 'flyoutToolbox', contents: ['unit_forward', 'unit_turn', 'unit_wait', 'unit_repeat'].map(type => ({ kind: 'block', type })) },
  media: 'vendor/media/', trashcan: true, scrollbars: true, zoom: { controls: true, wheel: true },
  move: { scrollbars: true, drag: true, wheel: true }
});
let selected = 0;
let states = [null, null, null];
let restoring = false;
let timer;
const status = document.getElementById('status');
function send(message) { Unity.call(JSON.stringify(message)); }
function remember() { states[selected] = Blockly.serialization.workspaces.save(workspace); }
function show() {
  restoring = true;
  workspace.clear();
  if (states[selected]) Blockly.serialization.workspaces.load(states[selected], workspace);
  else { const start = workspace.newBlock('unit_start'); start.initSvg(); start.render(); start.moveBy(40, 40); }
  document.querySelectorAll('[data-unit]').forEach(button => button.classList.toggle('active', Number(button.dataset.unit) === selected));
  restoring = false;
  remember();
}
function compileChain(block) {
  let code = '';
  while (block) {
    switch (block.type) {
      case 'unit_forward': code += 'F'; break;
      case 'unit_turn': code += block.getFieldValue('SIDE'); break;
      case 'unit_wait': code += 'W'; break;
      case 'unit_repeat': code += compileChain(block.getInputTargetBlock('BODY')).repeat(Number(block.getFieldValue('COUNT'))); break;
      default: throw new Error('Неизвестный блок: ' + block.type);
    }
    if (code.length > 256) throw new Error('Максимум 256 команд на кубик. Уменьши число повторений.');
    block = block.getNextBlock();
  }
  return code;
}
function compile(state) {
  if (!state) return '';
  const scratch = new Blockly.Workspace();
  try {
    Blockly.serialization.workspaces.load(state, scratch);
    const roots = scratch.getTopBlocks(false);
    if (roots.length !== 1 || roots[0].type !== 'unit_start') throw new Error('Все блоки должны быть соединены с единственным блоком «Старт».');
    return compileChain(roots[0].getNextBlock());
  } finally { scratch.dispose(); }
}
window.gameEditor = {
  submit(ready = false) {
    clearTimeout(timer);
    remember();
    try {
      const codes = states.map(compile);
      document.getElementById('count').textContent = codes[selected].length + ' / 256 команд';
      send({ type: 'programs', code: codes.join('|'), json: JSON.stringify({ version: 1, states }), ready });
      status.textContent = ready ? 'Программы отправлены. Ожидаем готовности обоих игроков.' : 'Изменения отправлены. Нажми «Готов / запуск», когда закончишь.';
    } catch (error) {
      send({ type: 'programs', code: '||', json: JSON.stringify({ version: 1, states }), ready: false });
      status.textContent = error.message;
    }
  },
  restore(data) {
    if (data && data.version === 1 && Array.isArray(data.states) && data.states.length === 3) states = data.states;
    show();
    this.submit();
  },
  files(data) {
    const select = document.getElementById('files');
    select.replaceChildren(new Option('Сохранённые наборы', ''));
    data.names.forEach(name => select.add(new Option(name, name)));
  }
};
document.querySelectorAll('[data-unit]').forEach(button => button.onclick = () => { remember(); selected = Number(button.dataset.unit); show(); });
document.getElementById('save').onclick = () => {
  remember();
  send({ type: 'save', name: document.getElementById('name').value || 'Программа', json: JSON.stringify({ version: 1, states }) });
  status.textContent = 'Набор трёх программ сохранён.';
};
document.getElementById('load').onclick = () => {
  const name = document.getElementById('files').value;
  if (name) send({ type: 'load', name });
};
document.getElementById('new').onclick = () => { states[selected] = null; show(); window.gameEditor.submit(); };
document.getElementById('example').onclick = () => {
  restoring = true;
  workspace.clear();
  const create = type => { const block = workspace.newBlock(type); block.initSvg(); block.render(); return block; };
  const start = create('unit_start');
  const repeat = create('unit_repeat');
  const forward = create('unit_forward');
  const turn = create('unit_turn');
  start.nextConnection.connect(repeat.previousConnection);
  repeat.getInput('BODY').connection.connect(forward.previousConnection);
  forward.nextConnection.connect(turn.previousConnection);
  start.moveBy(40, 40);
  restoring = false;
  window.gameEditor.submit();
};
workspace.addChangeListener(event => {
  if (restoring || event.isUiEvent) return;
  clearTimeout(timer);
  timer = setTimeout(() => window.gameEditor.submit(), 350);
});
new ResizeObserver(() => Blockly.svgResize(workspace)).observe(document.getElementById('workspace'));
show();
send({ type: 'ready' });
