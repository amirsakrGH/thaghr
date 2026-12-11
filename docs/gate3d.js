// The Thaghr logo (eight-point star pierced by a fortress gate) in 3D. Geometry follows Logo.cs (256-unit box, centred).
const stage = document.querySelector('.stage');
const canvas = document.getElementById('gate3d');
const still = () => stage.classList.add('is-static');

try {
  const THREE = await import('three');
  const { RoomEnvironment } = await import('three/addons/environments/RoomEnvironment.js');
  start(THREE, RoomEnvironment);
} catch (e) {
  console.warn('3D unavailable, showing the flat logo', e);
  still();
}

function start(THREE, RoomEnvironment) {
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
  renderer.toneMapping = THREE.ACESFilmicToneMapping;
  renderer.toneMappingExposure = 1.05;

  const scene = new THREE.Scene();
  const pmrem = new THREE.PMREMGenerator(renderer);
  scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;

  const camera = new THREE.PerspectiveCamera(32, 1, 1, 2000);
  camera.position.set(0, 0, 560);

  // Star: two 148-unit squares, one turned 45°, so outer points sit at 74√2 and the notches at 74/cos 22.5°
  const R = 74 * Math.SQRT2, r = 74 / Math.cos(Math.PI / 8);
  const star = new THREE.Shape();
  for (let i = 0; i < 16; i++) {
    const a = Math.PI / 2 + i * Math.PI / 8, d = i % 2 ? r : R;
    const x = Math.cos(a) * d, y = Math.sin(a) * d;
    i ? star.lineTo(x, y) : star.moveTo(x, y);
  }
  const gate = new THREE.Path();
  gate.moveTo(28, -68);
  gate.lineTo(28, 4);
  gate.bezierCurveTo(28, 24, 16, 38, 0, 54);
  gate.bezierCurveTo(-16, 38, -28, 24, -28, 4);
  gate.lineTo(-28, -68);
  gate.lineTo(28, -68);
  star.holes.push(gate);

  const gold = new THREE.MeshStandardMaterial({ color: 0xD4B26A, metalness: 0.9, roughness: 0.3, envMapIntensity: 2 });
  const geo = new THREE.ExtrudeGeometry(star, { depth: 22, bevelEnabled: true, bevelThickness: 5, bevelSize: 4, bevelSegments: 4, curveSegments: 24 });
  geo.center();

  const logo = new THREE.Group();
  logo.add(new THREE.Mesh(geo, gold));

  // Lamp hanging inside the gate, and the olive threshold
  const lamp = new THREE.Mesh(new THREE.SphereGeometry(9, 32, 16),
    new THREE.MeshStandardMaterial({ color: 0xE9CF8E, emissive: 0xC9A961, emissiveIntensity: 0.9, metalness: 0.2, roughness: 0.3 }));
  lamp.position.set(0, -6, 0);
  logo.add(lamp);
  const glow = new THREE.PointLight(0xF2D79A, 2.2, 260, 1.6);
  glow.position.copy(lamp.position);
  logo.add(glow);

  const sill = new THREE.Mesh(new THREE.BoxGeometry(72, 8, 34),
    new THREE.MeshStandardMaterial({ color: 0x7E9A6E, metalness: 0.3, roughness: 0.55 }));
  sill.position.set(0, -66, 2);
  logo.add(sill);

  scene.add(logo);
  scene.add(new THREE.AmbientLight(0xffffff, 0.15));
  const key = new THREE.DirectionalLight(0xFFF1D6, 2.4);
  key.position.set(-160, 200, 520);
  scene.add(key);

  // Gold dust drifting behind the star
  const n = 140, pos = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) {
    pos[i * 3] = (Math.random() - .5) * 520;
    pos[i * 3 + 1] = (Math.random() - .5) * 520;
    pos[i * 3 + 2] = -60 - Math.random() * 200;
  }
  const dustGeo = new THREE.BufferGeometry();
  dustGeo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  const dust = new THREE.Points(dustGeo, new THREE.PointsMaterial({ color: 0xC9A961, size: 2.2, transparent: true, opacity: .55, depthWrite: false }));
  scene.add(dust);

  function resize() {
    const { width, height } = canvas.getBoundingClientRect();
    if (!width) return;
    renderer.setSize(width, height, false);
    camera.aspect = width / height;
    camera.updateProjectionMatrix();
  }
  new ResizeObserver(resize).observe(canvas);
  resize();

  const calm = matchMedia('(prefers-reduced-motion: reduce)');
  if (calm.matches) {
    logo.rotation.set(-0.12, 0.35, 0);
    renderer.render(scene, camera);
    return;
  }

  // Tilt toward the pointer
  let tx = 0, ty = 0;
  addEventListener('pointermove', e => {
    tx = (e.clientX / innerWidth - .5) * 0.7;
    ty = (e.clientY / innerHeight - .5) * 0.5;
  }, { passive: true });

  let visible = true;
  new IntersectionObserver(([e]) => { visible = e.isIntersecting; if (visible) loop(); }).observe(canvas);

  const t0 = performance.now();
  let raf = 0;
  function loop() {
    cancelAnimationFrame(raf);
    if (!visible || document.hidden) return;
    raf = requestAnimationFrame(loop);
    const t = (performance.now() - t0) / 1000;

    // Intro: the star turns in from the side and settles (1.6 s, ease-out)
    const k = Math.min(t / 1.6, 1), ease = 1 - Math.pow(1 - k, 3);
    logo.scale.setScalar(0.6 + 0.4 * ease);
    const spin = (1 - ease) * Math.PI * 1.5;

    logo.rotation.y += ((Math.sin(t * 0.45) * 0.45 + tx) + spin - logo.rotation.y) * 0.06;
    logo.rotation.x += ((Math.sin(t * 0.3) * 0.08 + ty) - logo.rotation.x) * 0.06;
    logo.position.y = Math.sin(t * 0.8) * 6;
    glow.intensity = 2 + Math.sin(t * 2.1) * 0.35;
    dust.rotation.z = t * 0.02;

    renderer.render(scene, camera);
  }
  document.addEventListener('visibilitychange', loop);
  loop();
}
