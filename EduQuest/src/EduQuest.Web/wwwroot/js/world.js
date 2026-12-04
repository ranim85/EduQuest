// =====================================================================================
// EduQuest Island – 3D world (Three.js). Imported as an ES module by WorldInterop.cs.
// Everything is procedural (terrain, decor, avatar, accessories): no external 3D assets.
// =====================================================================================
import * as THREE from '../lib/three/three.module.min.js';
import { sfx } from './audio.js';

const DEG = Math.PI / 180;
const ISLAND_R = 72;
const ZONE_BARRIER_R = 13.5;
const STATION_RING_R = 8.5;
const INTERACT_DIST = 4.2;
const COIN_COUNT = 24;

const ZONE_LAYOUT = {
    beach: { angle: 210 * DEG, dist: 50, color: 0xffc94d },
    forest: { angle: 280 * DEG, dist: 44, color: 0x43a047 },
    caves: { angle: 350 * DEG, dist: 45, color: 0x8e5bd6 },
    volcano: { angle: 60 * DEG, dist: 40, color: 0xff6d3a },
    castle: { angle: 135 * DEG, dist: 43, color: 0x3d8bfd }
};
for (const z of Object.values(ZONE_LAYOUT)) {
    z.x = Math.cos(z.angle) * z.dist;
    z.z = Math.sin(z.angle) * z.dist;
}
const VOLCANO_PEAK = { x: Math.cos(60 * DEG) * 60, z: Math.sin(60 * DEG) * 60 };

const OUTFITS = {
    outfit_ocean: { color: 0x2196f3 },
    outfit_sunset: { color: 0xff7043 },
    outfit_forest: { color: 0x43a047 },
    outfit_galaxy: { color: 0x5e35b1, emissive: 0x2a1080 },
    outfit_gold: { color: 0xffc107, metalness: 0.75, roughness: 0.25 }
};

// ------------------------------------------------------------------ math helpers
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
const lerp = (a, b, t) => a + (b - a) * t;
const smoothstep = (e0, e1, x) => { const t = clamp((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t); };
function hash(x, y) { const s = Math.sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.floor(s); }
function noise2(x, y) {
    const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi;
    const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
    const a = hash(xi, yi), b = hash(xi + 1, yi), c = hash(xi, yi + 1), d = hash(xi + 1, yi + 1);
    return (a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v) * 2 - 1;
}
function mulberry32(seed) {
    return () => {
        seed |= 0; seed = seed + 0x6D2B79F5 | 0;
        let t = Math.imul(seed ^ seed >>> 15, 1 | seed);
        t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t;
        return ((t ^ t >>> 14) >>> 0) / 4294967296;
    };
}
function angleLerp(a, b, t) {
    let d = b - a;
    while (d > Math.PI) d -= Math.PI * 2;
    while (d < -Math.PI) d += Math.PI * 2;
    return a + d * t;
}

// ------------------------------------------------------------------ terrain height field
function rawHeight(x, z) {
    const r = Math.hypot(x, z) / ISLAND_R;
    let h;
    if (r < 0.78) h = 4.2 - 2.6 * (r / 0.78) ** 2;
    else if (r < 1.0) h = 1.6 - 1.3 * ((r - 0.78) / 0.22);
    else h = 0.3 - (r - 1.0) * 14;
    h += (noise2(x * 0.06, z * 0.06) * 1.1 + noise2(x * 0.15 + 7, z * 0.15 - 3) * 0.35) * clamp(1 - r * 1.1, 0, 1);
    const dv = Math.hypot(x - VOLCANO_PEAK.x, z - VOLCANO_PEAK.z);
    h += 17 * Math.exp(-(dv * dv) / (2 * 10 * 10));
    h -= 6 * Math.exp(-(dv * dv) / (2 * 2.6 * 2.6));
    return h;
}
const FLAT_AREAS = [{ x: 0, z: 0, r: 11 }, ...Object.values(ZONE_LAYOUT).map(z => ({ x: z.x, z: z.z, r: 12.5 }))];
for (const a of FLAT_AREAS) a.h = Math.max(rawHeight(a.x, a.z), 1.2);
function heightAt(x, z) {
    let h = rawHeight(x, z);
    for (const a of FLAT_AREAS) {
        const d = Math.hypot(x - a.x, z - a.z);
        if (d < a.r) h = lerp(h, a.h, 1 - smoothstep(a.r * 0.55, a.r, d));
    }
    return h;
}

// ------------------------------------------------------------------ shared resources
const materialCache = new Map();
function mat(color, opts = {}) {
    const key = `${color}|${JSON.stringify(opts)}`;
    if (!materialCache.has(key)) {
        materialCache.set(key, new THREE.MeshStandardMaterial({ color, flatShading: true, roughness: 0.85, ...opts }));
    }
    return materialCache.get(key);
}
function mesh(geometry, material, { x = 0, y = 0, z = 0, cast = true, receive = false } = {}) {
    const m = new THREE.Mesh(geometry, material);
    m.position.set(x, y, z);
    m.castShadow = cast;
    m.receiveShadow = receive;
    return m;
}

function makeLabel(lines, { size = 44, color = '#ffffff', bg = 'rgba(20,30,60,0.72)', scale = 1 } = {}) {
    const canvas = document.createElement('canvas');
    const ctx2d = canvas.getContext('2d');
    const font = `bold ${size}px "Baloo 2", "Segoe UI Emoji", "Apple Color Emoji", system-ui, sans-serif`;
    ctx2d.font = font;
    const width = Math.max(...lines.map(l => ctx2d.measureText(l).width)) + size * 1.2;
    const height = lines.length * size * 1.25 + size * 0.6;
    canvas.width = Math.ceil(width);
    canvas.height = Math.ceil(height);
    ctx2d.font = font;
    ctx2d.fillStyle = bg;
    const r = size * 0.5;
    ctx2d.beginPath();
    ctx2d.roundRect(0, 0, canvas.width, canvas.height, r);
    ctx2d.fill();
    ctx2d.fillStyle = color;
    ctx2d.textAlign = 'center';
    ctx2d.textBaseline = 'middle';
    lines.forEach((l, i) => ctx2d.fillText(l, canvas.width / 2, size * 0.3 + size * 1.25 * (i + 0.5) + size * 0.05));
    const texture = new THREE.CanvasTexture(canvas);
    texture.colorSpace = THREE.SRGBColorSpace;
    const sprite = new THREE.Sprite(new THREE.SpriteMaterial({ map: texture, depthWrite: false, transparent: true }));
    const k = 0.012 * scale;
    sprite.scale.set(canvas.width * k, canvas.height * k, 1);
    sprite.renderOrder = 10;
    return sprite;
}
function disposeLabel(sprite) {
    if (!sprite) return;
    sprite.material.map?.dispose();
    sprite.material.dispose();
    sprite.parent?.remove(sprite);
}

// ------------------------------------------------------------------ world state (one world per page)
let W = null;

export function init(canvas, dotnetRef, config) {
    dispose();
    W = createWorld(canvas, dotnetRef, config);
}

export function updateState(config) { if (W) W.applyState(config); }
export function setAvatar(avatarColor, equipped) { if (W) W.setAvatar(avatarColor, equipped); }
export function setInputEnabled(enabled) { if (W) W.inputEnabled = !!enabled; }
export function celebrate(stars) { if (W) W.celebrate(stars); }
export function teleportTo(zoneCode) { if (W) W.teleportTo(zoneCode); }
export function dispose() { if (W) { W.destroy(); W = null; } }

function createWorld(canvas, dotnetRef, config) {
    const container = canvas.parentElement;
    const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 1.75));
    renderer.shadowMap.enabled = true;
    renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.05;

    const scene = new THREE.Scene();
    scene.fog = new THREE.Fog(0xbfe9ff, 90, 280);
    const camera = new THREE.PerspectiveCamera(55, 1, 0.1, 800);

    const world = {
        inputEnabled: true,
        config,
        stations: [],
        zones: {},
        coins: [],
        animated: [],
        particles: [],
        destroy: null
    };

    // ---------------- sky, light, sea
    const skyGeo = new THREE.SphereGeometry(500, 32, 16);
    const skyMat = new THREE.ShaderMaterial({
        side: THREE.BackSide, depthWrite: false, fog: false,
        uniforms: { top: { value: new THREE.Color(0x4aa8ff) }, bottom: { value: new THREE.Color(0xd8f3ff) } },
        vertexShader: 'varying vec3 vPos; void main(){ vPos = position; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }',
        fragmentShader: 'uniform vec3 top; uniform vec3 bottom; varying vec3 vPos; void main(){ float h = clamp(normalize(vPos).y * 1.6 + 0.15, 0.0, 1.0); gl_FragColor = vec4(mix(bottom, top, h), 1.0); }'
    });
    scene.add(new THREE.Mesh(skyGeo, skyMat));

    scene.add(new THREE.HemisphereLight(0xdff4ff, 0x6b8e4e, 0.95));
    const sun = new THREE.DirectionalLight(0xfff2d6, 2.1);
    sun.position.set(40, 80, 30);
    sun.castShadow = true;
    sun.shadow.mapSize.set(2048, 2048);
    Object.assign(sun.shadow.camera, { left: -35, right: 35, top: 35, bottom: -35, near: 1, far: 200 });
    sun.shadow.bias = -0.0008;
    scene.add(sun, sun.target);

    const seaGeo = new THREE.PlaneGeometry(700, 700, 90, 90);
    seaGeo.rotateX(-Math.PI / 2);
    const sea = new THREE.Mesh(seaGeo, new THREE.MeshPhongMaterial({ color: 0x1fa6d6, shininess: 90, transparent: true, opacity: 0.88, flatShading: true }));
    sea.receiveShadow = true;
    scene.add(sea);
    const seaBase = Float32Array.from(seaGeo.attributes.position.array);

    // ---------------- terrain
    const size = ISLAND_R * 2.7;
    const terrainGeo = new THREE.PlaneGeometry(size, size, 190, 190);
    terrainGeo.rotateX(-Math.PI / 2);
    const pos = terrainGeo.attributes.position;
    const colors = new Float32Array(pos.count * 3);
    const c = new THREE.Color();
    for (let i = 0; i < pos.count; i++) {
        const x = pos.getX(i), z = pos.getZ(i);
        const h = heightAt(x, z);
        pos.setY(i, h);
        const r = Math.hypot(x, z) / ISLAND_R;
        const dv = Math.hypot(x - VOLCANO_PEAK.x, z - VOLCANO_PEAK.z);
        if (h < 0.25) c.set(0xd9bf87);
        else if (r > 0.8 && h < 1.7) c.set(0xf3dca2);
        else if (dv < 16 && h > 6) c.set(h > 13 ? 0x4b3b36 : 0x7d6a5f);
        else c.set(noise2(x * 0.1, z * 0.1) > 0 ? 0x7cc35a : 0x66b04a);
        colors[i * 3] = c.r; colors[i * 3 + 1] = c.g; colors[i * 3 + 2] = c.b;
    }
    terrainGeo.setAttribute('color', new THREE.BufferAttribute(colors, 3));
    terrainGeo.computeVertexNormals();
    const terrain = new THREE.Mesh(terrainGeo, new THREE.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 0.95 }));
    terrain.receiveShadow = true;
    scene.add(terrain);

    const rand = mulberry32(2026);
    const stationPositions = [];

    // ---------------- zones & stations
    for (const [code, layout] of Object.entries(ZONE_LAYOUT)) {
        const toPlaza = Math.atan2(-layout.z, -layout.x);
        const stations = [];
        for (let k = 0; k < 5; k++) {
            const a = toPlaza + (k - 2) * 0.6;
            const sx = layout.x + Math.cos(a) * STATION_RING_R;
            const sz = layout.z + Math.sin(a) * STATION_RING_R;
            const station = createStation(code, k, sx, sz, layout.color);
            scene.add(station.group);
            stations.push(station);
            world.stations.push(station);
            stationPositions.push({ x: sx, z: sz });
        }
        const barrier = new THREE.Mesh(
            new THREE.CylinderGeometry(ZONE_BARRIER_R, ZONE_BARRIER_R, 9, 48, 1, true),
            new THREE.MeshBasicMaterial({ color: 0xb388ff, transparent: true, opacity: 0.22, side: THREE.DoubleSide, depthWrite: false }));
        barrier.position.set(layout.x, heightAt(layout.x, layout.z) + 3.5, layout.z);
        scene.add(barrier);
        world.zones[code] = { code, layout, stations, barrier, label: null, unlocked: false, requiredLevel: 1 };
    }

    buildPlaza(scene, world);
    buildPaths(scene);
    buildBeach(scene, world, ZONE_LAYOUT.beach, rand);
    buildForest(scene, world, ZONE_LAYOUT.forest);
    buildCaves(scene, world, ZONE_LAYOUT.caves, rand);
    buildVolcano(scene, world);
    buildCastle(scene, world, ZONE_LAYOUT.castle);
    buildScatter(scene, rand, stationPositions);
    buildClouds(scene, world, rand);

    // ---------------- coins hidden around the island
    const coinGeo = new THREE.CylinderGeometry(0.45, 0.45, 0.12, 20);
    coinGeo.rotateX(Math.PI / 2);
    const coinMat = new THREE.MeshStandardMaterial({ color: 0xffcc33, metalness: 0.8, roughness: 0.25, emissive: 0x664400 });
    const coinRand = mulberry32(77);
    for (let i = 0; world.coins.length < COIN_COUNT && i < 500; i++) {
        const a = coinRand() * Math.PI * 2, d = 8 + coinRand() * (ISLAND_R * 0.82 - 8);
        const x = Math.cos(a) * d, z = Math.sin(a) * d;
        if (heightAt(x, z) < 0.8 || Math.hypot(x - VOLCANO_PEAK.x, z - VOLCANO_PEAK.z) < 9) continue;
        if (stationPositions.some(p => Math.hypot(p.x - x, p.z - z) < 4)) continue;
        const coin = mesh(coinGeo, coinMat, { x, y: heightAt(x, z) + 1.1, z });
        scene.add(coin);
        world.coins.push({ key: `c${world.coins.length}`, mesh: coin, collected: false, baseY: coin.position.y });
    }

    // ---------------- player avatar & pet
    const player = {
        pos: new THREE.Vector3(0, heightAt(0, 4), 4),
        vy: 0, grounded: true, facing: Math.PI, speed: 0, walkPhase: 0
    };
    const avatar = buildAvatar();
    scene.add(avatar.root);
    let pet = null;
    let trailKind = null;
    let trailTimer = 0;

    world.setAvatar = (color, equipped) => {
        const eq = Object.fromEntries((equipped || []).map(e => [e.slot, e.code]));
        const outfit = OUTFITS[eq.Outfit];
        avatar.bodyMat.color.set(outfit ? outfit.color : color);
        avatar.bodyMat.emissive.set(outfit?.emissive ?? 0x000000);
        avatar.bodyMat.metalness = outfit?.metalness ?? 0;
        avatar.bodyMat.roughness = outfit?.roughness ?? 0.7;
        avatar.headAnchor.clear();
        avatar.backAnchor.clear();
        avatar.back = null;
        if (eq.Head) avatar.headAnchor.add(buildHeadAccessory(eq.Head));
        if (eq.Back) { avatar.back = buildBackAccessory(eq.Back); avatar.backAnchor.add(avatar.back.group); }
        if (pet) { scene.remove(pet.group); pet = null; }
        if (eq.Pet) {
            pet = buildPet(eq.Pet);
            pet.group.position.copy(player.pos).add(new THREE.Vector3(1.5, 0, 1.5));
            scene.add(pet.group);
        }
        trailKind = eq.Trail || null;
    };

    // ---------------- input
    const keys = new Set();
    const joystick = { x: 0, y: 0, active: false };
    const cam = { yaw: 0, pitch: 0.42, dist: 11, drag: null };
    let interactRequested = false;
    let jumpRequested = false;

    const isTyping = e => ['INPUT', 'TEXTAREA', 'SELECT'].includes(e.target?.tagName);
    const onKeyDown = e => {
        if (isTyping(e)) return;
        keys.add(e.code);
        if (e.code === 'Space') { jumpRequested = true; e.preventDefault(); }
        if (e.code === 'KeyE' || e.code === 'Enter') interactRequested = true;
        if (e.code.startsWith('Arrow')) e.preventDefault();
    };
    const onKeyUp = e => keys.delete(e.code);
    const onBlur = () => keys.clear();
    window.addEventListener('keydown', onKeyDown);
    window.addEventListener('keyup', onKeyUp);
    window.addEventListener('blur', onBlur);

    const onPointerDown = e => {
        if (e.pointerType === 'touch' && e.clientX < canvas.clientWidth * 0.4) return; // left side reserved for the joystick
        cam.drag = { id: e.pointerId, x: e.clientX, y: e.clientY };
        canvas.setPointerCapture(e.pointerId);
    };
    const onPointerMove = e => {
        if (!cam.drag || cam.drag.id !== e.pointerId) return;
        cam.yaw -= (e.clientX - cam.drag.x) * 0.006;
        cam.pitch = clamp(cam.pitch + (e.clientY - cam.drag.y) * 0.004, 0.12, 1.25);
        cam.drag.x = e.clientX; cam.drag.y = e.clientY;
    };
    const onPointerUp = e => { if (cam.drag?.id === e.pointerId) cam.drag = null; };
    const onWheel = e => { cam.dist = clamp(cam.dist * (1 + Math.sign(e.deltaY) * 0.1), 5, 24); e.preventDefault(); };
    canvas.addEventListener('pointerdown', onPointerDown);
    canvas.addEventListener('pointermove', onPointerMove);
    canvas.addEventListener('pointerup', onPointerUp);
    canvas.addEventListener('pointercancel', onPointerUp);
    canvas.addEventListener('wheel', onWheel, { passive: false });

    // Virtual joystick + jump button for tablets.
    const touchUi = [];
    if ('ontouchstart' in window || navigator.maxTouchPoints > 0) {
        const zone = document.createElement('div');
        zone.className = 'eq-joystick';
        zone.innerHTML = '<div class="eq-joystick-knob"></div>';
        const knob = zone.firstChild;
        container.appendChild(zone);
        let jid = null, cx = 0, cy = 0;
        zone.addEventListener('pointerdown', e => {
            jid = e.pointerId; zone.setPointerCapture(jid);
            const r = zone.getBoundingClientRect(); cx = r.left + r.width / 2; cy = r.top + r.height / 2;
            joystick.active = true;
        });
        zone.addEventListener('pointermove', e => {
            if (e.pointerId !== jid) return;
            let dx = e.clientX - cx, dy = e.clientY - cy;
            const len = Math.hypot(dx, dy), max = 55;
            if (len > max) { dx = dx / len * max; dy = dy / len * max; }
            knob.style.transform = `translate(${dx}px, ${dy}px)`;
            joystick.x = dx / max; joystick.y = -dy / max;
        });
        const release = e => {
            if (e.pointerId !== jid) return;
            jid = null; joystick.active = false; joystick.x = joystick.y = 0; knob.style.transform = '';
        };
        zone.addEventListener('pointerup', release);
        zone.addEventListener('pointercancel', release);

        const jumpBtn = document.createElement('button');
        jumpBtn.className = 'eq-jump-btn';
        jumpBtn.textContent = '⤒';
        jumpBtn.addEventListener('pointerdown', e => { e.preventDefault(); jumpRequested = true; });
        container.appendChild(jumpBtn);
        touchUi.push(zone, jumpBtn);
    }

    // ---------------- minimap
    const minimap = document.createElement('canvas');
    minimap.className = 'eq-minimap';
    minimap.width = minimap.height = 160;
    container.appendChild(minimap);
    const mm = minimap.getContext('2d');
    function drawMinimap() {
        const s = 160, k = s / (ISLAND_R * 2.3), cx = s / 2;
        mm.clearRect(0, 0, s, s);
        mm.fillStyle = 'rgba(31,166,214,0.85)';
        mm.beginPath(); mm.arc(cx, cx, s / 2, 0, Math.PI * 2); mm.fill();
        mm.fillStyle = '#7cc35a';
        mm.beginPath(); mm.arc(cx, cx, ISLAND_R * 0.98 * k, 0, Math.PI * 2); mm.fill();
        mm.fillStyle = '#f3dca2';
        mm.lineWidth = 6 * k; mm.strokeStyle = '#f3dca2';
        mm.beginPath(); mm.arc(cx, cx, ISLAND_R * 0.9 * k, 0, Math.PI * 2); mm.stroke();
        for (const zone of Object.values(world.zones)) {
            mm.fillStyle = zone.unlocked ? '#' + zone.layout.color.toString(16).padStart(6, '0') : '#9e9e9e';
            mm.beginPath(); mm.arc(cx + zone.layout.x * k, cx + zone.layout.z * k, 9, 0, Math.PI * 2); mm.fill();
            mm.font = '12px sans-serif'; mm.textAlign = 'center'; mm.textBaseline = 'middle';
            mm.fillText(zone.unlocked ? zone.emoji || '•' : '🔒', cx + zone.layout.x * k, cx + zone.layout.z * k);
        }
        mm.fillStyle = '#ffd54f';
        for (const coin of world.coins) if (!coin.collected && coin.mesh.visible) mm.fillRect(cx + coin.mesh.position.x * k - 1.5, cx + coin.mesh.position.z * k - 1.5, 3, 3);
        mm.save();
        mm.translate(cx + player.pos.x * k, cx + player.pos.z * k);
        mm.rotate(-player.facing + Math.PI);
        mm.fillStyle = '#ffffff'; mm.strokeStyle = '#1b2a4a'; mm.lineWidth = 2;
        mm.beginPath(); mm.moveTo(0, -8); mm.lineTo(6, 6); mm.lineTo(-6, 6); mm.closePath(); mm.fill(); mm.stroke();
        mm.restore();
    }

    // ---------------- state from .NET
    let nearKey = null;
    let lastLockedToast = 0;

    world.applyState = cfg => {
        world.config = cfg;
        const t = cfg.lang === 'En'
            ? { level: n => `Level ${n}`, keys: (a, b) => `${a}/${b} crystal keys`, locked: '🔒' }
            : cfg.lang === 'Ar'
                ? { level: n => `المستوى ${n}`, keys: (a, b) => `${a}/${b} مفاتيح بلّورية`, locked: '🔒' }
                : { level: n => `Niveau ${n}`, keys: (a, b) => `${a}/${b} clés de cristal`, locked: '🔒' };
        const rec = cfg.recommended;
        for (const z of cfg.zones) {
            const zone = world.zones[z.code];
            if (!zone) continue;
            zone.unlocked = z.unlocked;
            zone.requiredLevel = z.requiredLevel;
            zone.emoji = z.emoji;
            zone.barrier.visible = !z.unlocked;
            disposeLabel(zone.label);
            const requirement = z.requiredKeys > 0 ? `🗝️ ${t.keys(cfg.keysEarned, z.requiredKeys)}` : `${t.locked} ${t.level(z.requiredLevel)}`;
            const title = `${z.emoji} ${z.name}${z.hasKey ? ' 🗝️' : ''}`;
            const lines = z.unlocked ? [title] : [title, requirement];
            zone.label = makeLabel(lines, { size: 46, scale: 1.25, bg: z.unlocked ? 'rgba(20,40,80,0.7)' : 'rgba(80,40,120,0.8)' });
            zone.label.position.set(zone.layout.x, heightAt(zone.layout.x, zone.layout.z) + 5.4, zone.layout.z);
            zone.label.material.depthTest = false;
            zone.label.renderOrder = 20;
            scene.add(zone.label);
            for (const s of z.stations) {
                const station = zone.stations[s.index];
                if (!station) continue;
                // The guide beam follows the server's recommendation (balanced practice across subjects).
                const isNext = !!rec && rec.zone === z.code && rec.index === s.index;
                station.update(z.unlocked && s.unlocked, s.bestStars, isNext);
            }
        }
        const collected = new Set(cfg.collectedCoins || []);
        for (const coin of world.coins) {
            coin.collected = collected.has(coin.key);
            coin.mesh.visible = !coin.collected && !cfg.coinsMaxed;
        }
        nearKey = null; // force a proximity refresh
    };

    world.teleportTo = code => {
        const zone = world.zones[code];
        if (!zone) return;
        const dir = Math.atan2(-zone.layout.z, -zone.layout.x);
        const d = ZONE_BARRIER_R + 3;
        player.pos.set(zone.layout.x + Math.cos(dir) * d, 0, zone.layout.z + Math.sin(dir) * d);
        player.pos.y = heightAt(player.pos.x, player.pos.z);
        player.facing = Math.atan2(zone.layout.x - player.pos.x, zone.layout.z - player.pos.z);
        cam.yaw = player.facing + Math.PI;
        sfx.jump();
    };

    // Accessibility: "reduce motion" (child setting or OS preference) calms confetti, trails and waves.
    const reduceMotion = () => !!world.config?.reduceMotion ||
        window.matchMedia?.('(prefers-reduced-motion: reduce)').matches === true;

    world.celebrate = stars => {
        const count = reduceMotion() ? 6 + stars * 2 : 40 + stars * 30;
        const geo = new THREE.PlaneGeometry(0.18, 0.28);
        const palette = [0xff5252, 0xffd740, 0x69f0ae, 0x40c4ff, 0xe040fb, 0xffab40];
        for (let i = 0; i < count; i++) {
            const m = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ color: palette[i % palette.length], side: THREE.DoubleSide, transparent: true }));
            m.position.copy(player.pos).add(new THREE.Vector3(0, 2, 0));
            scene.add(m);
            world.particles.push({
                mesh: m, life: 2.6,
                vel: new THREE.Vector3((Math.random() - 0.5) * 9, 6 + Math.random() * 7, (Math.random() - 0.5) * 9),
                spin: new THREE.Vector3(Math.random() * 8, Math.random() * 8, 0), gravity: 9, ownsMaterial: true
            });
        }
    };

    function spawnTrail() {
        if (!trailKind || reduceMotion()) return;
        const bubble = trailKind === 'trail_bubbles';
        const m = new THREE.Mesh(
            bubble ? new THREE.SphereGeometry(0.15 + Math.random() * 0.12, 8, 6) : new THREE.OctahedronGeometry(0.14),
            new THREE.MeshBasicMaterial({ color: bubble ? 0x9be7ff : [0xffee58, 0xffffff, 0xff80ab][Math.floor(Math.random() * 3)], transparent: true, opacity: bubble ? 0.55 : 0.95 }));
        m.position.copy(player.pos).add(new THREE.Vector3((Math.random() - 0.5) * 0.6, 0.4 + Math.random() * 0.6, (Math.random() - 0.5) * 0.6));
        scene.add(m);
        world.particles.push({
            mesh: m, life: 1.2, vel: new THREE.Vector3(0, bubble ? 1.2 : 0.4, 0),
            spin: new THREE.Vector3(0, 4, 0), gravity: 0, fade: true, ownsMaterial: true, ownsGeometry: true
        });
    }

    // ---------------- resize
    const resize = () => {
        const w = container.clientWidth || window.innerWidth, h = container.clientHeight || window.innerHeight;
        renderer.setSize(w, h, false);
        camera.aspect = w / h;
        camera.updateProjectionMatrix();
    };
    const ro = new ResizeObserver(resize);
    ro.observe(container);
    resize();

    // ---------------- main loop
    const clock = new THREE.Clock();
    let frame = 0, raf = 0;
    const tmp = new THREE.Vector3();

    function update(dt, time) {
        // --- movement
        let ix = 0, iy = 0;
        if (world.inputEnabled) {
            if (keys.has('KeyW') || keys.has('ArrowUp')) iy += 1;
            if (keys.has('KeyS') || keys.has('ArrowDown')) iy -= 1;
            if (keys.has('KeyA') || keys.has('ArrowLeft')) ix -= 1;
            if (keys.has('KeyD') || keys.has('ArrowRight')) ix += 1;
            if (joystick.active) { ix += joystick.x; iy += joystick.y; }
        }
        const inputLen = Math.min(1, Math.hypot(ix, iy));
        const running = keys.has('ShiftLeft') || keys.has('ShiftRight') || (joystick.active && inputLen > 0.92);
        const targetSpeed = inputLen > 0.05 ? (running ? 11 : 7) * inputLen : 0;
        player.speed = lerp(player.speed, targetSpeed, 1 - Math.exp(-10 * dt));

        if (inputLen > 0.05) {
            const fx = -Math.sin(cam.yaw), fz = -Math.cos(cam.yaw);
            const rx = -fz, rz = fx;
            const mx = fx * iy + rx * ix, mz = fz * iy + rz * ix;
            const targetFacing = Math.atan2(mx, mz);
            player.facing = angleLerp(player.facing, targetFacing, 1 - Math.exp(-12 * dt));
        }
        if (player.speed > 0.01) {
            const nx = player.pos.x + Math.sin(player.facing) * player.speed * dt;
            const nz = player.pos.z + Math.cos(player.facing) * player.speed * dt;
            if (heightAt(nx, nz) > 0.35) { player.pos.x = nx; player.pos.z = nz; }
        }

        // --- locked zones are protected by a magic barrier
        for (const zone of Object.values(world.zones)) {
            if (zone.unlocked) continue;
            const dx = player.pos.x - zone.layout.x, dz = player.pos.z - zone.layout.z;
            const d = Math.hypot(dx, dz);
            if (d < ZONE_BARRIER_R + 0.6) {
                const k = (ZONE_BARRIER_R + 0.6) / Math.max(d, 0.001);
                player.pos.x = zone.layout.x + dx * k;
                player.pos.z = zone.layout.z + dz * k;
                if (time - lastLockedToast > 4) {
                    lastLockedToast = time;
                    dotnetRef.invokeMethodAsync('OnLockedZoneTouched', zone.code).catch(() => { });
                }
            }
        }

        // --- jump & gravity
        const ground = heightAt(player.pos.x, player.pos.z);
        if (jumpRequested && player.grounded && world.inputEnabled) {
            player.vy = 8.5; player.grounded = false; sfx.jump();
        }
        jumpRequested = false;
        player.vy -= 24 * dt;
        player.pos.y += player.vy * dt;
        if (player.pos.y <= ground) { player.pos.y = ground; player.vy = 0; player.grounded = true; }

        // --- avatar animation
        avatar.root.position.copy(player.pos);
        avatar.root.rotation.y = player.facing;
        const moving = player.speed > 0.3;
        player.walkPhase += dt * (moving ? player.speed * 1.6 : 0);
        const swing = moving ? Math.sin(player.walkPhase) * 0.7 : 0;
        avatar.legs[0].rotation.x = swing;
        avatar.legs[1].rotation.x = -swing;
        avatar.arms[0].rotation.x = -swing * 0.8;
        avatar.arms[1].rotation.x = swing * 0.8;
        avatar.body.position.y = 0.95 + (moving ? Math.abs(Math.sin(player.walkPhase)) * 0.06 : Math.sin(time * 2) * 0.02);
        if (avatar.back?.animate) avatar.back.animate(time, player.speed, !player.grounded);

        // --- pet follows the player
        if (pet) {
            const behind = tmp.set(-Math.sin(player.facing) * 1.8 + Math.cos(player.facing) * 1.0, 0, -Math.cos(player.facing) * 1.8 - Math.sin(player.facing) * 1.0).add(player.pos);
            pet.group.position.x = lerp(pet.group.position.x, behind.x, 1 - Math.exp(-4 * dt));
            pet.group.position.z = lerp(pet.group.position.z, behind.z, 1 - Math.exp(-4 * dt));
            const groundPet = heightAt(pet.group.position.x, pet.group.position.z);
            pet.group.position.y = groundPet + pet.hover + Math.sin(time * (pet.hover > 0 ? 3 : 8)) * (pet.hover > 0 ? 0.25 : 0.03);
            pet.group.rotation.y = angleLerp(pet.group.rotation.y, Math.atan2(player.pos.x - pet.group.position.x, player.pos.z - pet.group.position.z), 1 - Math.exp(-6 * dt));
            pet.animate(time);
        }

        // --- trail
        if (trailKind && moving) {
            trailTimer -= dt;
            if (trailTimer <= 0) { spawnTrail(); trailTimer = 0.06; }
        }

        // --- camera
        const target = tmp.set(player.pos.x, player.pos.y + 1.6, player.pos.z);
        const cx = target.x + Math.sin(cam.yaw) * Math.cos(cam.pitch) * cam.dist;
        const cz = target.z + Math.cos(cam.yaw) * Math.cos(cam.pitch) * cam.dist;
        let cy = target.y + Math.sin(cam.pitch) * cam.dist;
        cy = Math.max(cy, heightAt(cx, cz) + 1.2, 0.8);
        camera.position.lerp(new THREE.Vector3(cx, cy, cz), 1 - Math.exp(-8 * dt));
        camera.lookAt(target);
        sun.position.set(player.pos.x + 40, player.pos.y + 80, player.pos.z + 30);
        sun.target.position.copy(player.pos);

        // --- stations: animation + proximity
        let nearest = null, nearestDist = INTERACT_DIST;
        for (const s of world.stations) {
            s.animate(time);
            const d = Math.hypot(player.pos.x - s.x, player.pos.z - s.z);
            if (d < nearestDist) { nearest = s; nearestDist = d; }
        }
        const zoneOfNearest = nearest ? world.zones[nearest.zoneCode] : null;
        const canPlay = !!nearest && zoneOfNearest.unlocked && nearest.unlocked;
        const key = nearest ? `${nearest.zoneCode}:${nearest.index}:${canPlay}` : null;
        if (key !== nearKey) {
            nearKey = key;
            dotnetRef.invokeMethodAsync('OnNearStation', nearest?.zoneCode ?? null, nearest?.index ?? -1, canPlay).catch(() => { });
        }
        if (interactRequested && canPlay && world.inputEnabled) {
            dotnetRef.invokeMethodAsync('OnStationActivated', nearest.zoneCode, nearest.index).catch(() => { });
        }
        interactRequested = false;

        // --- coins
        for (const coin of world.coins) {
            if (!coin.mesh.visible) continue;
            coin.mesh.rotation.y = time * 2.5;
            coin.mesh.position.y = coin.baseY + Math.sin(time * 2 + coin.baseY) * 0.15;
            if (Math.hypot(player.pos.x - coin.mesh.position.x, player.pos.z - coin.mesh.position.z) < 1.4 && Math.abs(player.pos.y + 1 - coin.mesh.position.y) < 2) {
                coin.mesh.visible = false;
                coin.collected = true;
                sfx.coin();
                dotnetRef.invokeMethodAsync('OnCoinCollected', coin.key).catch(() => { });
            }
        }

        // --- decor & particles
        for (const fn of world.animated) fn(time, dt);
        for (let i = world.particles.length - 1; i >= 0; i--) {
            const p = world.particles[i];
            p.life -= dt;
            p.vel.y -= p.gravity * dt;
            p.mesh.position.addScaledVector(p.vel, dt);
            p.mesh.rotation.x += p.spin.x * dt;
            p.mesh.rotation.y += p.spin.y * dt;
            if (p.fade) p.mesh.material.opacity = Math.max(0, p.life);
            if (p.life <= 0) {
                scene.remove(p.mesh);
                if (p.ownsMaterial) p.mesh.material.dispose();
                if (p.ownsGeometry) p.mesh.geometry.dispose();
                world.particles.splice(i, 1);
            }
        }

        // --- sea waves (every other frame is enough)
        if (frame % 2 === 0 && !reduceMotion()) {
            const arr = seaGeo.attributes.position.array;
            for (let i = 0; i < arr.length; i += 3) {
                const x = seaBase[i], z = seaBase[i + 2];
                arr[i + 1] = Math.sin(x * 0.06 + time * 1.2) * 0.22 + Math.cos(z * 0.08 + time * 0.9) * 0.18;
            }
            seaGeo.attributes.position.needsUpdate = true;
            seaGeo.computeVertexNormals();
        }
        if (frame % 6 === 0) drawMinimap();
    }

    function loop() {
        raf = requestAnimationFrame(loop);
        const dt = Math.min(clock.getDelta(), 0.05);
        const time = clock.elapsedTime;
        update(dt, time);
        renderer.render(scene, camera);
        frame++;
    }

    world.destroy = () => {
        cancelAnimationFrame(raf);
        ro.disconnect();
        window.removeEventListener('keydown', onKeyDown);
        window.removeEventListener('keyup', onKeyUp);
        window.removeEventListener('blur', onBlur);
        canvas.removeEventListener('pointerdown', onPointerDown);
        canvas.removeEventListener('pointermove', onPointerMove);
        canvas.removeEventListener('pointerup', onPointerUp);
        canvas.removeEventListener('pointercancel', onPointerUp);
        canvas.removeEventListener('wheel', onWheel);
        touchUi.forEach(el => el.remove());
        minimap.remove();
        scene.traverse(o => {
            if (o.geometry) o.geometry.dispose();
            if (o.material) (Array.isArray(o.material) ? o.material : [o.material]).forEach(m => { m.map?.dispose(); m.dispose(); });
        });
        materialCache.clear();
        renderer.dispose();
    };

    world.applyState(config);
    world.setAvatar(config.avatarColor, config.equipped);
    camera.position.set(0, 10, 16);
    loop();
    dotnetRef.invokeMethodAsync('OnWorldReady').catch(() => { });
    return world;
}

// =====================================================================================
// Builders
// =====================================================================================

function createStation(zoneCode, index, x, z, color) {
    const y = heightAt(x, z);
    const group = new THREE.Group();
    group.position.set(x, y, z);
    group.add(mesh(new THREE.CylinderGeometry(1.1, 1.4, 0.8, 8), mat(0xb0a99f), { y: 0.4, receive: true }));
    const ringMat = new THREE.MeshStandardMaterial({ color, emissive: color, emissiveIntensity: 0.4, flatShading: true });
    const ring = mesh(new THREE.TorusGeometry(1.15, 0.09, 6, 28), ringMat, { y: 0.82 });
    ring.rotation.x = Math.PI / 2;
    group.add(ring);
    const crystalMat = new THREE.MeshStandardMaterial({ color: 0xffd54f, emissive: 0xffb300, emissiveIntensity: 0.6, flatShading: true, transparent: true });
    const crystal = mesh(new THREE.OctahedronGeometry(0.6), crystalMat, { y: 2 });
    group.add(crystal);
    const beam = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.45, 26, 12, 1, true),
        new THREE.MeshBasicMaterial({ color: 0xfff59d, transparent: true, opacity: 0.28, depthWrite: false, side: THREE.DoubleSide }));
    beam.position.y = 13;
    beam.visible = false;
    group.add(beam);

    const station = { zoneCode, index, x, z, group, crystal, beam, label: null, unlocked: false, stars: 0 };
    station.update = (unlocked, stars, isNext) => {
        station.unlocked = unlocked;
        station.stars = stars;
        beam.visible = isNext;
        if (!unlocked) { crystalMat.color.set(0x9e9e9e); crystalMat.emissive.set(0x000000); crystalMat.opacity = 0.55; }
        else if (stars > 0) { crystalMat.color.set(0x66bb6a); crystalMat.emissive.set(0x2e7d32); crystalMat.opacity = 1; }
        else { crystalMat.color.set(0xffd54f); crystalMat.emissive.set(0xffb300); crystalMat.opacity = 1; }
        disposeLabel(station.label);
        const starsText = '★'.repeat(stars) + '☆'.repeat(3 - stars);
        station.label = makeLabel(unlocked ? [`${index + 1}`, starsText] : [`🔒 ${index + 1}`], {
            size: 40, scale: 0.75, color: stars === 3 ? '#ffe082' : '#ffffff',
            bg: unlocked ? 'rgba(20,40,80,0.65)' : 'rgba(60,60,60,0.6)'
        });
        station.label.position.y = 3.6;
        group.add(station.label);
    };
    station.animate = time => {
        crystal.rotation.y = time * 1.4 + index;
        crystal.position.y = 2 + Math.sin(time * 2 + index) * 0.18;
        if (beam.visible) beam.material.opacity = 0.2 + Math.sin(time * 3) * 0.08;
    };
    return station;
}

function buildPlaza(scene, world) {
    const h = heightAt(0, 0);
    scene.add(mesh(new THREE.CylinderGeometry(8, 8.3, 0.4, 32), mat(0xd7ccc8), { y: h + 0.05, receive: true, cast: false }));
    scene.add(mesh(new THREE.CylinderGeometry(2.6, 2.9, 0.9, 20), mat(0x90a4ae), { y: h + 0.6 }));
    const water = mesh(new THREE.CylinderGeometry(2.3, 2.3, 0.1, 20), new THREE.MeshStandardMaterial({ color: 0x4fc3f7, emissive: 0x0277bd, emissiveIntensity: 0.3 }), { y: h + 1.0, cast: false });
    scene.add(water);
    scene.add(mesh(new THREE.CylinderGeometry(0.35, 0.5, 2.4, 10), mat(0x90a4ae), { y: h + 1.9 }));
    const top = mesh(new THREE.SphereGeometry(0.6, 12, 8), new THREE.MeshStandardMaterial({ color: 0x81d4fa, transparent: true, opacity: 0.75 }), { y: h + 3.2 });
    scene.add(top);
    world.animated.push(t => { top.scale.setScalar(1 + Math.sin(t * 4) * 0.12); });

    // Signpost pointing to each zone
    scene.add(mesh(new THREE.CylinderGeometry(0.12, 0.12, 3.4, 6), mat(0x8d6e63), { x: 5.5, y: h + 1.7, z: 3.5 }));
    Object.values(ZONE_LAYOUT).forEach((zone, i) => {
        const board = mesh(new THREE.BoxGeometry(1.6, 0.35, 0.08), mat(zone.color), { x: 5.5, y: h + 2.9 - i * 0.42, z: 3.5 });
        board.rotation.y = -Math.atan2(zone.z - 3.5, zone.x - 5.5);
        board.translateX(0.8);
        scene.add(board);
    });
    const welcome = makeLabel(['🏝️ EduQuest Island'], { size: 52, scale: 1.3, bg: 'rgba(255,140,0,0.85)' });
    welcome.position.set(0, h + 6.5, 0);
    scene.add(welcome);
}

function buildPaths(scene) {
    const stoneGeo = new THREE.CylinderGeometry(0.9, 1, 0.18, 7);
    const stoneMat = mat(0xe8dcc6);
    const positions = [];
    for (const zone of Object.values(ZONE_LAYOUT)) {
        const len = Math.hypot(zone.x, zone.z) - STATION_RING_R - 2;
        for (let d = 9; d < len; d += 2.4) {
            const t = d / Math.hypot(zone.x, zone.z);
            positions.push([zone.x * t, zone.z * t]);
        }
    }
    const inst = new THREE.InstancedMesh(stoneGeo, stoneMat, positions.length);
    const m = new THREE.Matrix4();
    positions.forEach(([x, z], i) => {
        m.makeRotationY(i * 1.7);
        m.setPosition(x, heightAt(x, z) + 0.05, z);
        inst.setMatrixAt(i, m);
    });
    inst.receiveShadow = true;
    scene.add(inst);
}

function palmTree(x, z, scale = 1) {
    const g = new THREE.Group();
    const trunkMat = mat(0xa1887f);
    let px = 0, py = 0;
    for (let i = 0; i < 7; i++) {
        const seg = mesh(new THREE.CylinderGeometry(0.22 - i * 0.015, 0.26 - i * 0.015, 0.8, 7), trunkMat, { x: px, y: py + 0.4 });
        seg.rotation.z = -0.08 * i;
        g.add(seg);
        px += 0.06 * i; py += 0.78;
    }
    const leafMat = mat(0x2e7d32, { side: THREE.DoubleSide });
    for (let i = 0; i < 7; i++) {
        const leaf = mesh(new THREE.ConeGeometry(0.35, 2.6, 4), leafMat, { x: px, y: py, z: 0 });
        leaf.rotation.set(Math.PI / 2 + 0.5, 0, 0);
        const pivot = new THREE.Group();
        pivot.position.set(px, py, 0);
        leaf.position.set(0, 0, 1.2);
        pivot.add(leaf);
        pivot.rotation.y = (i / 7) * Math.PI * 2;
        g.add(pivot);
    }
    for (let i = 0; i < 3; i++) g.add(mesh(new THREE.SphereGeometry(0.2, 8, 6), mat(0x6d4c41), { x: px + Math.cos(i * 2) * 0.25, y: py - 0.25, z: Math.sin(i * 2) * 0.25 }));
    g.position.set(x, heightAt(x, z), z);
    g.scale.setScalar(scale);
    return g;
}

function buildBeach(scene, world, zone, rand) {
    const cx = zone.x, cz = zone.z, h = heightAt(cx, cz);
    // Sand castle in the middle of the beach
    const sand = mat(0xe6c27a);
    scene.add(mesh(new THREE.BoxGeometry(3, 1.2, 3), sand, { x: cx, y: h + 0.6, z: cz }));
    [[-1.3, -1.3], [1.3, -1.3], [-1.3, 1.3], [1.3, 1.3]].forEach(([dx, dz]) => {
        scene.add(mesh(new THREE.CylinderGeometry(0.55, 0.65, 2, 8), sand, { x: cx + dx, y: h + 1, z: cz + dz }));
        scene.add(mesh(new THREE.ConeGeometry(0.6, 0.8, 8), mat(0xd4a95a), { x: cx + dx, y: h + 2.4, z: cz + dz }));
    });
    const flag = mesh(new THREE.PlaneGeometry(0.8, 0.5), mat(0xff5252, { side: THREE.DoubleSide }), { x: cx + 0.4, y: h + 3.2, z: cz });
    scene.add(mesh(new THREE.CylinderGeometry(0.04, 0.04, 1.6, 4), mat(0x5d4037), { x: cx, y: h + 2.4, z: cz }));
    scene.add(flag);
    world.animated.push(t => { flag.rotation.y = Math.sin(t * 3) * 0.3; });

    // Palms and parasols around
    for (let i = 0; i < 9; i++) {
        const a = rand() * Math.PI * 2, d = 14 + rand() * 9;
        const x = cx + Math.cos(a) * d, z = cz + Math.sin(a) * d;
        if (heightAt(x, z) > 0.6) scene.add(palmTree(x, z, 0.9 + rand() * 0.4));
    }
    for (let i = 0; i < 3; i++) {
        const a = zone.angle + (i - 1) * 0.5, d = zone.dist + 6;
        const x = Math.cos(a) * d, z = Math.sin(a) * d, y = heightAt(x, z);
        scene.add(mesh(new THREE.CylinderGeometry(0.06, 0.06, 2.6, 5), mat(0xeeeeee), { x, y: y + 1.3, z }));
        scene.add(mesh(new THREE.ConeGeometry(1.6, 0.7, 10), mat([0xff7043, 0x29b6f6, 0xffee58][i]), { x, y: y + 2.7, z }));
    }
    // Wandering crabs
    for (let i = 0; i < 4; i++) {
        const crab = new THREE.Group();
        crab.add(mesh(new THREE.SphereGeometry(0.35, 10, 8), mat(0xe53935), { y: 0.25 }));
        crab.children[0].scale.set(1.3, 0.6, 1);
        [-0.15, 0.15].forEach(dx => {
            crab.add(mesh(new THREE.SphereGeometry(0.07, 6, 6), mat(0xffffff), { x: dx, y: 0.5, z: 0.2 }));
            crab.add(mesh(new THREE.SphereGeometry(0.035, 6, 6), mat(0x000000), { x: dx, y: 0.52, z: 0.26 }));
        });
        [-0.5, 0.5].forEach(dx => crab.add(mesh(new THREE.SphereGeometry(0.14, 6, 6), mat(0xc62828), { x: dx, y: 0.3, z: 0.25 })));
        const a = zone.angle + (i - 1.5) * 0.35, d = zone.dist + 9;
        const bx = Math.cos(a) * d, bz = Math.sin(a) * d;
        scene.add(crab);
        world.animated.push(t => {
            const off = Math.sin(t * 0.8 + i * 2) * 2.5;
            const x = bx + Math.cos(zone.angle + Math.PI / 2) * off, z = bz + Math.sin(zone.angle + Math.PI / 2) * off;
            crab.position.set(x, heightAt(x, z), z);
            crab.rotation.y = -zone.angle;
        });
    }
}

function buildForest(scene, world, zone) {
    const cx = zone.x, cz = zone.z, h = heightAt(cx, cz);
    // The talking tree
    const tree = new THREE.Group();
    tree.position.set(cx, h, cz);
    tree.add(mesh(new THREE.CylinderGeometry(1.1, 1.6, 6, 9), mat(0x795548), { y: 3 }));
    [[0, 7.2, 0, 3.2], [-2, 6.2, 0.5, 2.2], [2, 6.4, -0.3, 2.3], [0, 6, 2, 2], [0.5, 8.8, 0, 2]].forEach(([x, y, z, r]) =>
        tree.add(mesh(new THREE.IcosahedronGeometry(r, 0), mat(0x388e3c), { x, y, z })));
    const faceDir = Math.atan2(-cz, -cx);
    const face = new THREE.Group();
    face.rotation.y = -faceDir + Math.PI / 2;
    const eyes = [];
    [-0.45, 0.45].forEach(dx => {
        const eye = mesh(new THREE.SphereGeometry(0.28, 10, 8), mat(0xffffff), { x: dx, y: 3.6, z: 1.25 });
        eye.add(mesh(new THREE.SphereGeometry(0.13, 8, 6), mat(0x212121), { z: 0.2 }));
        face.add(eye);
        eyes.push(eye);
    });
    const mouth = mesh(new THREE.TorusGeometry(0.35, 0.07, 6, 12, Math.PI), mat(0x3e2723), { y: 2.7, z: 1.4 });
    mouth.rotation.z = Math.PI;
    face.add(mouth);
    tree.add(face);
    scene.add(tree);
    world.animated.push(t => {
        const blink = (t % 4) < 0.15 ? 0.1 : 1;
        eyes.forEach(e => (e.scale.y = blink));
        mouth.scale.y = 1 + Math.max(0, Math.sin(t * 6)) * 0.25 * ((t % 6) < 2 ? 1 : 0);
    });

    // Dense pine forest (instanced) and mushrooms
    const rand = mulberry32(11);
    const spots = [];
    for (let i = 0; i < 400 && spots.length < 70; i++) {
        const a = rand() * Math.PI * 2, d = ZONE_BARRIER_R + 1 + rand() * 13;
        const x = cx + Math.cos(a) * d, z = cz + Math.sin(a) * d;
        if (heightAt(x, z) < 1 || Math.hypot(x, z) < 12) continue;
        const along = (x * cx + z * cz) / Math.hypot(cx, cz);
        const lateral = Math.abs((x * cz - z * cx) / Math.hypot(cx, cz));
        if (lateral < 3 && along > 0 && along < Math.hypot(cx, cz)) continue; // keep the path clear
        spots.push([x, z, 0.8 + rand() * 0.7]);
    }
    scene.add(instancedTrees(spots, 0x2e7d32));
    for (let i = 0; i < 10; i++) {
        const a = rand() * Math.PI * 2, d = 10 + rand() * 3;
        const x = cx + Math.cos(a) * d, z = cz + Math.sin(a) * d, y = heightAt(x, z);
        scene.add(mesh(new THREE.CylinderGeometry(0.12, 0.16, 0.5, 6), mat(0xfff8e1), { x, y: y + 0.25, z }));
        scene.add(mesh(new THREE.SphereGeometry(0.4, 10, 6, 0, Math.PI * 2, 0, Math.PI / 2), mat(i % 2 ? 0xe53935 : 0x8e24aa), { x, y: y + 0.45, z }));
    }
}

function instancedTrees(spots, leafColor) {
    const g = new THREE.Group();
    const trunk = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.22, 0.32, 1.6, 6), mat(0x6d4c41), spots.length);
    const leaves = new THREE.InstancedMesh(new THREE.ConeGeometry(1.3, 3.4, 7), mat(0xffffff), spots.length);
    const top = new THREE.InstancedMesh(new THREE.ConeGeometry(0.9, 2.2, 7), mat(0xffffff), spots.length);
    const m = new THREE.Matrix4(), s = new THREE.Vector3(), q = new THREE.Quaternion(), p = new THREE.Vector3();
    const color = new THREE.Color();
    spots.forEach(([x, z, sc], i) => {
        const y = heightAt(x, z);
        s.setScalar(sc);
        m.compose(p.set(x, y + 0.8 * sc, z), q, s); trunk.setMatrixAt(i, m);
        m.compose(p.set(x, y + 2.8 * sc, z), q, s); leaves.setMatrixAt(i, m);
        m.compose(p.set(x, y + 4.2 * sc, z), q, s); top.setMatrixAt(i, m);
        color.set(leafColor).offsetHSL((i % 5) * 0.012, 0, (i % 3) * 0.04 - 0.04);
        leaves.setColorAt(i, color);
        top.setColorAt(i, color.offsetHSL(0, 0, 0.05));
    });
    [trunk, leaves, top].forEach(x => { x.castShadow = true; g.add(x); });
    return g;
}

function buildCaves(scene, world, zone, rand) {
    const cx = zone.x, cz = zone.z, h = heightAt(cx, cz);
    const rockMat = mat(0x78909c);
    const arch = mesh(new THREE.TorusGeometry(3.6, 1.2, 6, 14, Math.PI), rockMat, { x: cx, y: h, z: cz });
    arch.rotation.y = -Math.atan2(-cz, -cx) + Math.PI / 2;
    scene.add(arch);
    scene.add(mesh(new THREE.CircleGeometry(2.4, 16), new THREE.MeshBasicMaterial({ color: 0x1a1030 }), { x: cx, y: h + 0.05, z: cz, cast: false }));
    scene.children[scene.children.length - 1].rotation.x = -Math.PI / 2;
    const glow = new THREE.PointLight(0xb388ff, 14, 22);
    glow.position.set(cx, h + 2.5, cz);
    scene.add(glow);
    const crystals = [];
    for (let i = 0; i < 16; i++) {
        const a = rand() * Math.PI * 2, d = 4 + rand() * 4;
        const x = cx + Math.cos(a) * d, z = cz + Math.sin(a) * d;
        const color = i % 2 ? 0x80deea : 0xce93d8;
        const crystal = mesh(new THREE.OctahedronGeometry(0.4 + rand() * 0.5), new THREE.MeshStandardMaterial({ color, emissive: color, emissiveIntensity: 0.5, flatShading: true }), { x, y: heightAt(x, z) + 0.5, z });
        crystal.scale.y = 1.8;
        crystal.rotation.z = (rand() - 0.5) * 0.6;
        scene.add(crystal);
        crystals.push(crystal);
    }
    for (let i = 0; i < 14; i++) {
        const a = rand() * Math.PI * 2, d = ZONE_BARRIER_R + 1 + rand() * 8;
        const x = cx + Math.cos(a) * d, z = cz + Math.sin(a) * d;
        if (heightAt(x, z) < 0.6) continue;
        const rock = mesh(new THREE.DodecahedronGeometry(0.8 + rand() * 1.4, 0), rockMat, { x, y: heightAt(x, z) + 0.3, z });
        rock.rotation.set(rand(), rand(), rand());
        scene.add(rock);
    }
    world.animated.push(t => {
        glow.intensity = 12 + Math.sin(t * 2) * 4;
        crystals.forEach((c, i) => (c.material.emissiveIntensity = 0.4 + Math.sin(t * 2 + i) * 0.25));
    });
}

function buildVolcano(scene, world) {
    const px = VOLCANO_PEAK.x, pz = VOLCANO_PEAK.z, ph = heightAt(px, pz);
    const lava = mesh(new THREE.CircleGeometry(2.6, 18), new THREE.MeshStandardMaterial({ color: 0xff6d00, emissive: 0xff3d00, emissiveIntensity: 1.4 }), { x: px, y: ph + 0.4, z: pz, cast: false });
    lava.rotation.x = -Math.PI / 2;
    scene.add(lava);
    const light = new THREE.PointLight(0xff7043, 30, 40);
    light.position.set(px, ph + 4, pz);
    scene.add(light);

    const emberGeo = new THREE.BufferGeometry();
    const count = 80;
    const emberPos = new Float32Array(count * 3);
    const emberVel = new Float32Array(count);
    const resetEmber = i => {
        emberPos[i * 3] = px + (Math.random() - 0.5) * 3;
        emberPos[i * 3 + 1] = ph + Math.random() * 2;
        emberPos[i * 3 + 2] = pz + (Math.random() - 0.5) * 3;
        emberVel[i] = 2 + Math.random() * 4;
    };
    for (let i = 0; i < count; i++) { resetEmber(i); emberPos[i * 3 + 1] += Math.random() * 10; }
    emberGeo.setAttribute('position', new THREE.BufferAttribute(emberPos, 3));
    const embers = new THREE.Points(emberGeo, new THREE.PointsMaterial({ color: 0xffab40, size: 0.35, transparent: true, opacity: 0.9 }));
    scene.add(embers);

    const smoke = [];
    for (let i = 0; i < 8; i++) {
        const puff = mesh(new THREE.IcosahedronGeometry(1.2, 0), new THREE.MeshStandardMaterial({ color: 0x9e9e9e, transparent: true, opacity: 0.5, flatShading: true }), { x: px, y: ph + i * 2, z: pz, cast: false });
        scene.add(puff);
        smoke.push({ puff, offset: i * 1.4 });
    }
    world.animated.push((t, dt) => {
        for (let i = 0; i < count; i++) {
            emberPos[i * 3 + 1] += emberVel[i] * dt;
            emberPos[i * 3] += Math.sin(t + i) * dt * 0.5;
            if (emberPos[i * 3 + 1] > ph + 14) resetEmber(i);
        }
        emberGeo.attributes.position.needsUpdate = true;
        light.intensity = 26 + Math.sin(t * 5) * 6;
        lava.material.emissiveIntensity = 1.2 + Math.sin(t * 3) * 0.3;
        smoke.forEach(s => {
            const k = ((t * 0.25 + s.offset / 11) % 1);
            s.puff.position.set(px + Math.sin(t * 0.3 + s.offset) * 2 * k, ph + 2 + k * 16, pz + k * 3);
            s.puff.scale.setScalar(0.6 + k * 2.2);
            s.puff.material.opacity = 0.5 * (1 - k);
        });
    });
}

function buildCastle(scene, world, zone) {
    const cx = zone.x, cz = zone.z, h = heightAt(cx, cz);
    const g = new THREE.Group();
    g.position.set(cx, h, cz);
    g.rotation.y = -Math.atan2(-cz, -cx) + Math.PI / 2;
    const stone = mat(0xcfd8dc), roof = mat(0x3d5afe);
    g.add(mesh(new THREE.BoxGeometry(6, 4, 6), stone, { y: 2, receive: true }));
    for (let i = -2; i <= 2; i += 1) {
        [[i * 1.2, 3.05], [i * 1.2, -3.05], [3.05, i * 1.2], [-3.05, i * 1.2]].forEach(([x, z]) =>
            g.add(mesh(new THREE.BoxGeometry(0.5, 0.6, 0.5), stone, { x, y: 4.3, z })));
    }
    g.add(mesh(new THREE.BoxGeometry(1.6, 2.4, 0.2), mat(0x5d4037), { y: 1.2, z: 3.05 }));
    const flags = [];
    [[-3, -3], [3, -3], [-3, 3], [3, 3]].forEach(([x, z], i) => {
        g.add(mesh(new THREE.CylinderGeometry(1.1, 1.2, 6.5, 10), stone, { x, y: 3.25, z }));
        g.add(mesh(new THREE.ConeGeometry(1.4, 2.2, 10), roof, { x, y: 7.6, z }));
        g.add(mesh(new THREE.CylinderGeometry(0.04, 0.04, 1.4, 4), mat(0x5d4037), { x, y: 9.3, z }));
        const flag = mesh(new THREE.PlaneGeometry(0.9, 0.55), mat([0xffd600, 0xff1744, 0x00e676, 0xff9100][i], { side: THREE.DoubleSide }), { x: x + 0.45, y: 9.7, z });
        g.add(flag);
        flags.push(flag);
    });
    g.add(mesh(new THREE.CylinderGeometry(1.4, 1.6, 9, 10), stone, { y: 4.5 }));
    g.add(mesh(new THREE.ConeGeometry(1.9, 3, 10), mat(0xffc107), { y: 10.5 }));
    scene.add(g);
    world.animated.push(t => flags.forEach((f, i) => { f.rotation.y = Math.sin(t * 3 + i) * 0.35; }));
}

function buildScatter(scene, rand, stationPositions) {
    const zoneCenters = Object.values(ZONE_LAYOUT);
    const spots = [];
    const flowers = [];
    for (let i = 0; i < 1500 && (spots.length < 60 || flowers.length < 120); i++) {
        const a = rand() * Math.PI * 2, d = 16 + rand() * (ISLAND_R * 0.8 - 16);
        const x = Math.cos(a) * d, z = Math.sin(a) * d;
        const y = heightAt(x, z);
        if (y < 1.2) continue;
        if (zoneCenters.some(zc => Math.hypot(zc.x - x, zc.z - z) < ZONE_BARRIER_R + 1)) continue;
        if (Math.hypot(x - VOLCANO_PEAK.x, z - VOLCANO_PEAK.z) < 13) continue;
        if (stationPositions.some(p => Math.hypot(p.x - x, p.z - z) < 4)) continue;
        const onPath = zoneCenters.some(zc => {
            const L = Math.hypot(zc.x, zc.z), along = (x * zc.x + z * zc.z) / L, lateral = Math.abs((x * zc.z - z * zc.x) / L);
            return along > 0 && along < L && lateral < 3;
        });
        if (onPath) continue;
        if (spots.length < 60 && rand() < 0.4) spots.push([x, z, 0.7 + rand() * 0.6]);
        else if (flowers.length < 120) flowers.push([x, z]);
    }
    scene.add(instancedTrees(spots, 0x43a047));

    const stem = new THREE.InstancedMesh(new THREE.CylinderGeometry(0.03, 0.03, 0.5, 4), mat(0x2e7d32), flowers.length);
    const head = new THREE.InstancedMesh(new THREE.IcosahedronGeometry(0.16, 0), mat(0xffffff), flowers.length);
    const m = new THREE.Matrix4(), color = new THREE.Color();
    const palette = [0xff4081, 0xffeb3b, 0xffffff, 0xba68c8, 0xff7043, 0x4fc3f7];
    flowers.forEach(([x, z], i) => {
        const y = heightAt(x, z);
        m.makeTranslation(x, y + 0.25, z); stem.setMatrixAt(i, m);
        m.makeTranslation(x, y + 0.52, z); head.setMatrixAt(i, m);
        head.setColorAt(i, color.set(palette[i % palette.length]));
    });
    scene.add(stem, head);
}

function buildClouds(scene, world, rand) {
    const cloudMat = new THREE.MeshStandardMaterial({ color: 0xffffff, flatShading: true, transparent: true, opacity: 0.92 });
    const clouds = [];
    for (let i = 0; i < 14; i++) {
        const g = new THREE.Group();
        const n = 3 + Math.floor(rand() * 3);
        for (let k = 0; k < n; k++) g.add(mesh(new THREE.IcosahedronGeometry(2 + rand() * 2, 0), cloudMat, { x: k * 2.6 - n, y: rand() * 1.2, z: rand() * 2, cast: false }));
        g.position.set((rand() - 0.5) * 240, 38 + rand() * 18, (rand() - 0.5) * 240);
        scene.add(g);
        clouds.push({ g, speed: 1 + rand() * 1.5 });
    }
    world.animated.push((t, dt) => clouds.forEach(c => {
        c.g.position.x += c.speed * dt;
        if (c.g.position.x > 140) c.g.position.x = -140;
    }));
}

// ------------------------------------------------------------------ avatar & accessories

function buildAvatar() {
    const root = new THREE.Group();
    const bodyMat = new THREE.MeshStandardMaterial({ color: 0xffb347, roughness: 0.7, flatShading: true });
    const skin = mat(0xffd9b3);
    const body = mesh(new THREE.CapsuleGeometry(0.42, 0.5, 4, 12), bodyMat, { y: 0.95 });
    root.add(body);
    const head = mesh(new THREE.SphereGeometry(0.46, 20, 16), skin, { y: 1.78 });
    root.add(head);
    head.add(mesh(new THREE.SphereGeometry(0.48, 20, 12, 0, Math.PI * 2, 0, Math.PI / 2.6), mat(0x5d4037), { y: 0.04 }));
    [-0.16, 0.16].forEach(dx => {
        const eye = mesh(new THREE.SphereGeometry(0.075, 10, 8), mat(0x1b1b1b), { x: dx, y: 0.04, z: 0.41 });
        eye.add(mesh(new THREE.SphereGeometry(0.025, 6, 6), mat(0xffffff), { x: 0.025, y: 0.03, z: 0.05 }));
        head.add(eye);
        head.add(mesh(new THREE.SphereGeometry(0.08, 8, 6), mat(0xff9e9e), { x: dx * 1.7, y: -0.1, z: 0.36 }));
    });
    const smile = mesh(new THREE.TorusGeometry(0.1, 0.022, 6, 12, Math.PI), mat(0x6d2b2b), { y: -0.13, z: 0.43 });
    smile.rotation.z = Math.PI;
    head.add(smile);

    const limb = (x, y, r, len, material) => {
        const pivot = new THREE.Group();
        pivot.position.set(x, y, 0);
        pivot.add(mesh(new THREE.CapsuleGeometry(r, len, 3, 8), material, { y: -len / 2 - r * 0.5 }));
        root.add(pivot);
        return pivot;
    };
    const arms = [limb(-0.5, 1.25, 0.12, 0.36, skin), limb(0.5, 1.25, 0.12, 0.36, skin)];
    const legs = [limb(-0.18, 0.55, 0.14, 0.28, mat(0x37474f)), limb(0.18, 0.55, 0.14, 0.28, mat(0x37474f))];

    const headAnchor = new THREE.Group();
    headAnchor.position.y = 2.2;
    root.add(headAnchor);
    const backAnchor = new THREE.Group();
    backAnchor.position.set(0, 1.05, -0.42);
    root.add(backAnchor);
    root.traverse(o => { if (o.isMesh) o.castShadow = true; });
    return { root, body, bodyMat, arms, legs, headAnchor, backAnchor, back: null };
}

function buildHeadAccessory(code) {
    const g = new THREE.Group();
    switch (code) {
        case 'cap_blue':
            g.add(mesh(new THREE.SphereGeometry(0.5, 16, 10, 0, Math.PI * 2, 0, Math.PI / 2), mat(0x1e88e5), { y: -0.3 }));
            g.add(mesh(new THREE.BoxGeometry(0.55, 0.05, 0.4), mat(0x1565c0), { y: -0.28, z: 0.5 }));
            break;
        case 'flower_crown': {
            const ring = mesh(new THREE.TorusGeometry(0.44, 0.05, 6, 20), mat(0x43a047), { y: -0.3 });
            ring.rotation.x = Math.PI / 2;
            g.add(ring);
            for (let i = 0; i < 8; i++) {
                const a = (i / 8) * Math.PI * 2;
                g.add(mesh(new THREE.IcosahedronGeometry(0.1, 0), mat([0xff4081, 0xffeb3b, 0xffffff, 0xba68c8][i % 4]), { x: Math.cos(a) * 0.44, y: -0.27, z: Math.sin(a) * 0.44 }));
            }
            break;
        }
        case 'hat_pirate':
            g.add(mesh(new THREE.CylinderGeometry(0.45, 0.5, 0.35, 14), mat(0x212121), { y: -0.12 }));
            g.add(mesh(new THREE.CylinderGeometry(0.8, 0.8, 0.06, 3), mat(0x212121), { y: -0.28 }));
            g.add(mesh(new THREE.SphereGeometry(0.08, 8, 6), mat(0xffffff), { y: -0.08, z: 0.47 }));
            break;
        case 'hat_wizard':
            g.add(mesh(new THREE.ConeGeometry(0.45, 1.2, 16), mat(0x3949ab), { y: 0.3 }));
            g.add(mesh(new THREE.CylinderGeometry(0.7, 0.7, 0.05, 20), mat(0x283593), { y: -0.28 }));
            g.add(mesh(new THREE.OctahedronGeometry(0.12), new THREE.MeshStandardMaterial({ color: 0xffeb3b, emissive: 0xffc107 }), { y: 0.25, z: 0.3 }));
            break;
        case 'helmet_astronaut': {
            g.add(mesh(new THREE.SphereGeometry(0.66, 20, 16), new THREE.MeshStandardMaterial({ color: 0xbbdefb, transparent: true, opacity: 0.3, roughness: 0.05 }), { y: -0.42, cast: false }));
            const ring = mesh(new THREE.TorusGeometry(0.5, 0.08, 8, 20), mat(0xeceff1), { y: -0.95 });
            ring.rotation.x = Math.PI / 2;
            g.add(ring);
            break;
        }
        case 'crown_gold': {
            const gold = new THREE.MeshStandardMaterial({ color: 0xffca28, metalness: 0.8, roughness: 0.25, side: THREE.DoubleSide });
            g.add(mesh(new THREE.CylinderGeometry(0.36, 0.38, 0.25, 12, 1, true), gold, { y: -0.18 }));
            for (let i = 0; i < 6; i++) {
                const a = (i / 6) * Math.PI * 2;
                g.add(mesh(new THREE.ConeGeometry(0.08, 0.22, 4), gold, { x: Math.cos(a) * 0.36, y: 0.04, z: Math.sin(a) * 0.36 }));
            }
            g.add(mesh(new THREE.OctahedronGeometry(0.07), mat(0xe53935), { y: -0.16, z: 0.38 }));
            break;
        }
    }
    g.traverse(o => { if (o.isMesh) o.castShadow = true; });
    return g;
}

function buildBackAccessory(code) {
    const group = new THREE.Group();
    let animate = null;
    switch (code) {
        case 'backpack':
            group.add(mesh(new THREE.BoxGeometry(0.6, 0.65, 0.32), mat(0x8d6e63), { z: -0.12 }));
            group.add(mesh(new THREE.BoxGeometry(0.4, 0.25, 0.1), mat(0xa1887f), { y: -0.12, z: -0.32 }));
            break;
        case 'cape_red': {
            const pivot = new THREE.Group();
            pivot.position.y = 0.35;
            const cape = mesh(new THREE.PlaneGeometry(0.7, 1.0, 2, 4), mat(0xd32f2f, { side: THREE.DoubleSide }), { y: -0.5, z: -0.02 });
            pivot.add(cape);
            group.add(pivot);
            animate = (t, speed) => { pivot.rotation.x = -0.1 - Math.min(speed / 11, 1) * 0.9 + Math.sin(t * 8) * 0.05 * (speed > 0.5 ? 1 : 0.3); };
            break;
        }
        case 'wings_fairy': {
            const wingMat = new THREE.MeshStandardMaterial({ color: 0xf8bbd0, emissive: 0x80deea, emissiveIntensity: 0.3, transparent: true, opacity: 0.7, side: THREE.DoubleSide });
            const wings = [-1, 1].map(side => {
                const pivot = new THREE.Group();
                const wing = mesh(new THREE.CircleGeometry(0.5, 16), wingMat, { x: side * 0.45, y: 0.2, cast: false });
                wing.scale.set(1, 1.5, 1);
                pivot.add(wing);
                group.add(pivot);
                return { pivot, side };
            });
            animate = (t, speed, airborne) => wings.forEach(w => { w.pivot.rotation.y = w.side * (0.3 + Math.sin(t * (airborne ? 22 : 6)) * (airborne ? 0.6 : 0.2)); });
            break;
        }
        case 'jetpack': {
            const metal = new THREE.MeshStandardMaterial({ color: 0xb0bec5, metalness: 0.8, roughness: 0.3 });
            const flames = [];
            [-0.18, 0.18].forEach(x => {
                group.add(mesh(new THREE.CylinderGeometry(0.15, 0.15, 0.7, 10), metal, { x, z: -0.12 }));
                const flame = mesh(new THREE.ConeGeometry(0.12, 0.5, 8), new THREE.MeshBasicMaterial({ color: 0xff9100 }), { x, y: -0.6, z: -0.12, cast: false });
                flame.rotation.x = Math.PI;
                group.add(flame);
                flames.push(flame);
            });
            animate = (t, speed, airborne) => flames.forEach(f => {
                f.visible = airborne || speed > 0.5;
                f.scale.y = 0.8 + Math.random() * 0.6 + (airborne ? 0.8 : 0);
            });
            break;
        }
    }
    group.traverse(o => { if (o.isMesh && o.castShadow !== false) o.castShadow = true; });
    return { group, animate };
}

function buildPet(code) {
    const group = new THREE.Group();
    let hover = 0;
    let animate = () => { };
    switch (code) {
        case 'pet_turtle': {
            group.add(mesh(new THREE.SphereGeometry(0.45, 12, 8, 0, Math.PI * 2, 0, Math.PI / 2), mat(0x2e7d32), { y: 0.12 }));
            const headT = mesh(new THREE.SphereGeometry(0.16, 10, 8), mat(0x9ccc65), { y: 0.2, z: 0.5 });
            group.add(headT);
            [[-0.3, 0.3], [0.3, 0.3], [-0.3, -0.3], [0.3, -0.3]].forEach(([x, z]) => group.add(mesh(new THREE.SphereGeometry(0.1, 6, 6), mat(0x9ccc65), { x, y: 0.08, z })));
            animate = t => { headT.position.z = 0.5 + Math.sin(t * 2) * 0.05; };
            break;
        }
        case 'pet_cat': {
            group.add(mesh(new THREE.SphereGeometry(0.32, 12, 10), mat(0xffa726), { y: 0.32 }));
            group.children[0].scale.set(1, 0.9, 1.3);
            const headC = mesh(new THREE.SphereGeometry(0.24, 12, 10), mat(0xffa726), { y: 0.62, z: 0.32 });
            [-0.12, 0.12].forEach(x => headC.add(mesh(new THREE.ConeGeometry(0.07, 0.16, 4), mat(0xef6c00), { x, y: 0.22 })));
            [-0.08, 0.08].forEach(x => headC.add(mesh(new THREE.SphereGeometry(0.035, 6, 6), mat(0x1b5e20), { x, y: 0.04, z: 0.21 })));
            group.add(headC);
            const tail = mesh(new THREE.CylinderGeometry(0.04, 0.05, 0.6, 6), mat(0xef6c00), { y: 0.55, z: -0.45 });
            tail.rotation.x = -0.6;
            group.add(tail);
            animate = t => { tail.rotation.z = Math.sin(t * 4) * 0.4; };
            break;
        }
        case 'pet_parrot': {
            hover = 2.3;
            group.add(mesh(new THREE.SphereGeometry(0.22, 12, 10), mat(0xe53935), { y: 0 }));
            group.children[0].scale.set(0.9, 1.2, 1);
            group.add(mesh(new THREE.SphereGeometry(0.15, 10, 8), mat(0xe53935), { y: 0.3, z: 0.05 }));
            group.add(mesh(new THREE.ConeGeometry(0.05, 0.14, 6), mat(0xffca28), { y: 0.28, z: 0.22 }));
            group.children[2].rotation.x = Math.PI / 2;
            const wings = [-1, 1].map(s => {
                const w = mesh(new THREE.BoxGeometry(0.4, 0.05, 0.25), mat(s < 0 ? 0x43a047 : 0x1e88e5), { x: s * 0.28, y: 0.02 });
                group.add(w);
                return { w, s };
            });
            animate = t => wings.forEach(({ w, s }) => { w.rotation.z = s * Math.sin(t * 18) * 0.7; });
            break;
        }
        case 'pet_dragon': {
            hover = 2.6;
            const scales = mat(0x26a69a);
            const bodyD = mesh(new THREE.CapsuleGeometry(0.22, 0.4, 4, 10), scales, { y: 0 });
            bodyD.rotation.x = Math.PI / 2;
            group.add(bodyD);
            const headD = mesh(new THREE.SphereGeometry(0.2, 10, 8), scales, { y: 0.15, z: 0.42 });
            [-0.08, 0.08].forEach(x => headD.add(mesh(new THREE.ConeGeometry(0.04, 0.16, 5), mat(0xfff59d), { x, y: 0.18, z: -0.05 })));
            [-0.08, 0.08].forEach(x => headD.add(mesh(new THREE.SphereGeometry(0.035, 6, 6), mat(0xffeb3b), { x, y: 0.05, z: 0.17 })));
            group.add(headD);
            const wingShape = new THREE.Shape();
            wingShape.moveTo(0, 0); wingShape.lineTo(0.7, 0.25); wingShape.lineTo(0.55, -0.1); wingShape.lineTo(0.3, -0.05); wingShape.lineTo(0, 0);
            const wingGeo = new THREE.ShapeGeometry(wingShape);
            const wings = [-1, 1].map(s => {
                const pivot = new THREE.Group();
                pivot.position.set(s * 0.15, 0.12, 0);
                const w = new THREE.Mesh(wingGeo, mat(0x7e57c2, { side: THREE.DoubleSide }));
                w.rotation.x = -Math.PI / 2;
                w.scale.x = s;
                pivot.add(w);
                group.add(pivot);
                return { pivot, s };
            });
            const tailD = mesh(new THREE.ConeGeometry(0.1, 0.5, 6), scales, { y: -0.05, z: -0.5 });
            tailD.rotation.x = -Math.PI / 2;
            group.add(tailD);
            animate = t => {
                wings.forEach(({ pivot, s }) => { pivot.rotation.z = s * Math.sin(t * 7) * 0.6; });
                tailD.rotation.y = Math.sin(t * 3) * 0.4;
            };
            break;
        }
    }
    group.traverse(o => { if (o.isMesh) o.castShadow = true; });
    return { group, hover, animate };
}
