const defs = `<defs>
  <linearGradient id="body" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#89acee"/><stop offset="1" stop-color="#7388e6"/></linearGradient>
  <linearGradient id="hands" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#88a9ed"/><stop offset="1" stop-color="#6f86dd"/></linearGradient>
</defs>`;

const body = `<rect x="-40" y="-40" width="80" height="80" rx="9" fill="url(#body)"/>
  <rect x="-38.5" y="-38.5" width="77" height="77" rx="7.5" fill="none" stroke="#b5cdf6" stroke-opacity="0.38" stroke-width="1.5"/>`;

function arm(side, offset = {x: 0, y: 0}) {
  const sign = side === 'left' ? -1 : 1;
  return `<path d="M${37*sign} 8 Q${48*sign+offset.x*0.5} ${8+offset.y*0.5} ${51*sign+offset.x} ${18+offset.y} L${54*sign+offset.x} ${26+offset.y}" fill="none" stroke="#6c80d5" stroke-width="12" stroke-linecap="round"/>`;
}

function hand(side, offset = {x: 0, y: 0}) {
  const sign = side === 'left' ? -1 : 1;
  const x = sign*53;
  return `<g transform="translate(${offset.x} ${offset.y})">
    <rect x="${x-11}" y="12" width="22" height="27" rx="9" fill="url(#hands)"/>
    <path d="M${x-6} 32 v3 M${x} 33 v3 M${x+6} 32 v3" fill="none" stroke="#a5c0f4" stroke-width="1.2" stroke-linecap="round" opacity="0.65"/>
  </g>`;
}

function eye(side, openness = 1) {
  const x = side === 'left' ? -16 : 16;
  if (openness < 0.06) return `<path d="M${x-6} 41.2 q6 1.4 12 0" fill="none" stroke="#34445d" stroke-width="1.5" stroke-linecap="round"/>`;
  return `<g transform="translate(0 40) scale(1 ${openness}) translate(0 -40)">
    <ellipse cx="${x}" cy="40" rx="8" ry="6.5" fill="#eaf2ff"/>
    <ellipse cx="${x}" cy="45" rx="3.8" ry="1.5" fill="#34445d"/>
  </g>`;
}

function character(pose = {}) {
  const p = {x:0, y:0, angle:0, sx:1, sy:1, eye:1, left:{x:0,y:0}, right:{x:0,y:0}, ...pose};
  const limbs = arm('left',p.left)+arm('right',p.right)+hand('left',p.left)+hand('right',p.right);
  return `<g transform="translate(${p.x} ${p.y}) rotate(${p.angle}) scale(${p.sx} ${p.sy})">${limbs}${eye('left',p.eye)}${eye('right',p.eye)}${body}</g>`;
}

function svg(content, width=256, height=256, viewBox='-80 -80 160 160') {
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="${viewBox}">${defs}${content}</svg>`;
}

module.exports = {defs, body, arm, hand, eye, character, svg};
