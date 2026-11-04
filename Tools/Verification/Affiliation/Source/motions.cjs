const lerp = (a,b,t) => a+(b-a)*t;
const ease = t => t*t*(3-2*t);

function curve(t, keys) {
  for (let i=1; i<keys.length; i++) {
    if (t <= keys[i][0]) {
      const [ta,a] = keys[i-1], [tb,b] = keys[i];
      return lerp(a,b,ease(Math.max(0,(t-ta)/(tb-ta))));
    }
  }
  return keys[keys.length-1][1];
}

const clips = [
  {name:'move', label:'Движение', fps:24, count:16, loop:true},
  {name:'blink', label:'Моргание', fps:30, count:12, loop:false},
  {name:'wall_bump', label:'Удар об стену', fps:30, count:21, loop:false},
  {name:'two_hand_push', label:'Толчок двумя руками', fps:30, count:24, loop:false},
];

function pose(name, t) {
  if (name === 'move') {
    const s = Math.sin(t*Math.PI*2), c = Math.cos(t*Math.PI*2);
    return {x:0.7*s, y:0.8*Math.cos(t*Math.PI*4), angle:1.0*s,
      left:{x:0.5*c,y:3.5*s}, right:{x:-0.5*c,y:-3.5*s}};
  }

  if (name === 'blink') {
    return {eye:curve(t,[[0,1],[0.18,1],[0.38,0],[0.53,0],[0.82,1],[1,1]])};
  }

  if (name === 'wall_bump') {
    const impact=0.12;
    const q = Math.max(0,(t-impact)/(1-impact));
    const shake = t < impact ? 0 : Math.sin(q*Math.PI*10)*Math.exp(-q*5)*(1-q);
    const squash=curve(t,[[0,0],[impact,1],[0.28,0],[1,0]]);
    return {
      x:shake*3.7,
      y:curve(t,[[0,0],[impact,5],[0.27,-9],[0.43,2],[0.60,-2],[0.8,0],[1,0]]),
      angle:shake*5.5, sx:1+squash*0.06, sy:1-squash*0.09,
      left:{x:-shake*1.5,y:shake*3}, right:{x:shake*1.5,y:-shake*3},
      eye:curve(t,[[0,1],[0.1,1],[0.17,0],[0.28,0],[0.46,1],[1,1]])
    };
  }

  const extension=curve(t,[[0,0],[0.24,-0.22],[0.40,1],[0.55,1],[0.78,0.18],[1,0]]);
  const inward=curve(t,[[0,0],[0.24,0],[0.40,1],[0.55,1],[1,0]]);
  return {
    y:curve(t,[[0,0],[0.24,-3],[0.43,3],[0.64,-1],[1,0]]),
    sx:1+0.018*extension, sy:1-0.018*extension,
    left:{x:12*inward,y:28*extension}, right:{x:-12*inward,y:28*extension}
  };
}

module.exports = {clips, pose};
