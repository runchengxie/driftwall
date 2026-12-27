// A deterministic illustration. No images, telemetry or network requests.
const canvas = document.querySelector("canvas");
const scene = document.createElement("canvas");
scene.width = canvas.width + 400;
scene.height = canvas.height;
const ctx = scene.getContext("2d");
let seed = 617;
function random() {
  seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
  return seed / 4294967296;
}
const field = Float32Array.from({length: 65536}, random);
function noise(x,y) {
  const i = Math.floor(x), j = Math.floor(y);
  const a = x-i, b = y-j;
  const u = a*a*(3-2*a), v = b*b*(3-2*b);
  const k = (i + j*256) & 65535;
  return (1-v)*((1-u)*field[k]+u*field[(k+1)&65535])
       + v*((1-u)*field[(k+256)&65535]+u*field[(k+257)&65535]);
}
function clouds(x,y) {
  let value = 0;
  for (let amp = .52; amp > .006; amp *= .53) {
    value += amp*noise(x,y);
    x = x*2.06+15;
    y = y*2.06+35;
  }
  return value;
}
const pixels = ctx.createImageData(scene.width,scene.height);
for (let y=0; y<scene.height; y++) {
  for (let x=0; x<scene.width; x++) {
    const a = x/255, b = y/255;
    const haze = clouds(a,b);
    const ridges = clouds(a+1.65*haze,b+1.95*haze);
    const edge = (y-770+.38*x)/260 + 2.5*(ridges-.5);
    const hot = Math.exp(-Math.abs(edge)*3.4)*(.32+1.2*haze);
    const mist = Math.pow(ridges,2)*Math.exp(-Math.abs(edge+.6));
    const light = Math.exp(-(((x-1065)**2+(y-275)**2)/52000));
    const k = (x+y*scene.width)*4;
    pixels.data[k] = 5+hot*234+mist*70+light*109;
    pixels.data[k+1] = 12+hot*119+mist*193+light*61;
    pixels.data[k+2] = 29+hot*57+mist*288+light*48;
    pixels.data[k+3] = 255;
  }
}
ctx.putImageData(pixels,0,0);
ctx.globalCompositeOperation = "lighter";
for (let n=0; n<3400; n++) {
  const x = n ? random()*scene.width : 1065;
  const y = n ? random()*scene.height : 275;
  const r = n ? .35 + random()**7*1.7 : 7;
  ctx.fillStyle = "rgba(251,240,216,"+(.2+.75*random())+")";
  ctx.beginPath();
  ctx.arc(x,y,r,0,2*Math.PI);
  ctx.fill();
  if (r<1.96) continue;
  const glow = ctx.createRadialGradient(x,y,0,x,y,r*10);
  glow.addColorStop(0,"#ffe3ba");
  glow.addColorStop(.18,"#ffbc8344");
  glow.addColorStop(1,"#ffbc8300");
  ctx.fillStyle = glow;
  ctx.fillRect(x-r*10,y-r*10,r*20,r*20);
  ctx.save();
  ctx.translate(x,y);
  for (let ray=0;ray<6;ray++) {
    ctx.rotate(Math.PI/3);
    ctx.beginPath();
    ctx.moveTo(-r*.22,0);
    ctx.lineTo(0,r*12);
    ctx.lineTo(r*.22,0);
    ctx.fill();
  }
  ctx.restore();
}
const slider = document.querySelector("input");
function frame() {
  canvas.getContext("2d").drawImage(scene,-200+2*Number(slider.value),0);
}
slider.addEventListener("input",frame);
frame();
