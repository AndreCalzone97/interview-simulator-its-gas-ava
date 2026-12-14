// Scena 3D del colloquio: ufficio e recruiter del gruppo AVA (modelli Blender esportati in glTF), mostrati nel browser con three.js.
// Uso gli stessi asset del progetto Unreal: l'ufficio "ufficio_colloquio2" e il personaggio con le animazioni "camminata" e
// "alzarsi" (Mixamo). La camera è quella che AVA ha messo al posto del candidato ("Camera_Colloquio_1P").
// I gesti (annuire, pensare, salutare…) arrivano dal campo segnale_avatar del turno, lo stesso che riceverebbe Unreal.
import * as THREE from "three";
import { GLTFLoader } from "./vendor/three/addons/loaders/GLTFLoader.js";

// Blender usa Z verso l'alto, glTF e three.js Y: converto le coordinate prese dal file .blend.
const daBlender = (x, y, z = 0) => new THREE.Vector3(x, z, -y);
// Il personaggio Mixamo è in centimetri "gonfiati": in piedi le anche stanno a 6,73 unità. Lo porto a circa 1,75 m.
const SCALA = 0.95 / 6.73;
const POSTO_RECRUITER = daBlender(0.185, 1.10);   // centro della sedia del recruiter (Sedia_HR)
const PORTA = daBlender(1.25, -2.05);             // appena dentro la porta
const GIRO = daBlender(1.25, 0.45);               // di fianco alla scrivania, lato recruiter

export class Scena3D {
  constructor(canvas) {
    this.canvas = canvas;
    this.pronta = false;
    this.parlando = false;
    this.gesto = { nome: "neutro", t: 0 };
    this.stato = "fuori";
    this.orologio = new THREE.Clock();
  }

  async avvia() {
    const r = this.renderer = new THREE.WebGLRenderer({ canvas: this.canvas, antialias: true, preserveDrawingBuffer: true });
    r.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    r.outputColorSpace = THREE.SRGBColorSpace;
    r.toneMapping = THREE.ACESFilmicToneMapping;
    r.toneMappingExposure = 1.05;
    const scena = this.scena = new THREE.Scene();
    scena.background = new THREE.Color(0xdfe7ea);

    // Luci: le luci area di Blender non passano in glTF, quindi rifaccio a mano finestra, soffitto e cielo.
    scena.add(new THREE.HemisphereLight(0xf4f1ea, 0x8a7f72, 1.6));
    const sole = new THREE.DirectionalLight(0xfff1dc, 1.4); sole.position.copy(daBlender(-4, -1.5, 3.5)); scena.add(sole);
    for (const p of [daBlender(0, -0.75, 2.8), daBlender(0, 0.95, 2.8)]) { const l = new THREE.PointLight(0xfff6e8, 6, 6, 1.6); l.position.copy(p); scena.add(l); }

    const loader = new GLTFLoader();
    const [ufficio, recruiter] = await Promise.all([loader.loadAsync("3d/ufficio.glb"), loader.loadAsync("3d/recruiter.glb")]);
    scena.add(ufficio.scene);

    // Camera: uso quella di AVA (vista dal posto del candidato); se manca, una vista simile fatta a mano.
    const camAva = ufficio.cameras.find(c => c.name.includes("Colloquio")) ?? ufficio.cameras[0];
    this.camera = new THREE.PerspectiveCamera(camAva?.fov ?? 50, 16 / 10, 0.05, 50);
    this.camere = Object.fromEntries(ufficio.cameras.map(c => [c.name, c]));
    this.camAva = camAva;
    this.usaCamera(camAva);

    // Recruiter: un gruppo che sposto e giro io; dentro c'è il modello in scala.
    this.figura = new THREE.Group();
    recruiter.scene.scale.setScalar(SCALA);
    this.figura.add(recruiter.scene);
    scena.add(this.figura);
    recruiter.scene.traverse(o => {
      if (o.isMesh) { o.frustumCulled = false; if (o.material) { o.material.color?.set(0x2f4858); o.material.roughness = 0.7; } }
    });
    this.ossa = {};
    recruiter.scene.traverse(o => { if (o.isBone) this.ossa[o.name.replace("mixamorig", "").replace(":", "")] = o; });
    this.mixer = new THREE.AnimationMixer(recruiter.scene);
    const clip = n => recruiter.animations.find(a => a.name === n);
    this.camminata = this.mixer.clipAction(clip("camminata"));
    this.alzarsi = this.mixer.clipAction(clip("alzarsi"));
    this.alzarsi.setLoop(THREE.LoopOnce, 1); this.alzarsi.clampWhenFinished = true;
    this.durataAlzarsi = clip("alzarsi").duration;

    this.ridimensiona();
    new ResizeObserver(() => this.ridimensiona()).observe(this.canvas);
    this.seduto();
    this.pronta = true;
    this.renderer.setAnimationLoop(() => this.disegna());
  }

  usaCamera(c) {
    if (!c) { this.camera.position.copy(daBlender(0.18, -0.9, 1.25)); this.camera.lookAt(daBlender(0.18, 1.1, 1.0)); return; }
    c.updateWorldMatrix(true, false);
    c.matrixWorld.decompose(this.camera.position, this.camera.quaternion, new THREE.Vector3());
    this.camera.fov = c.fov; this.camera.updateProjectionMatrix();
    // Dal posto del candidato il monitor copre metà del recruiter: sposto la vista di poco a destra e la punto su di lui.
    if (c.name.includes("Colloquio")) { this.camera.position.add(daBlender(0.16, 0, 0)); this.camera.lookAt(daBlender(0.2, 1.1, 1.0)); }
  }

  ridimensiona() {
    const w = this.canvas.clientWidth, h = this.canvas.clientHeight;
    if (!w || !h) return;
    this.renderer.setSize(w, h, false);
    this.camera.aspect = w / h; this.camera.updateProjectionMatrix();
  }

  // Seduto: primo fotogramma di "alzarsi" (l'animazione parte dalla posizione seduta).
  seduto() {
    this.camminata.stop();
    this.alzarsi.reset(); this.alzarsi.timeScale = 0; this.alzarsi.time = 0; this.alzarsi.play();
    this.figura.position.copy(POSTO_RECRUITER); this.figura.rotation.y = 0;
    this.stato = "seduto";
    if (this.camAva) this.usaCamera(this.camAva);
  }

  // Entrata: cammina dalla porta alla scrivania, si gira verso il candidato e si siede (animazione "alzarsi" al contrario).
  entra() {
    if (!this.pronta) return;
    this.alzarsi.stop();
    this.camminata.reset().play();
    this.percorso = [PORTA, GIRO, this.puntoInPiedi()];
    this.tappa = 1;
    this.figura.position.copy(PORTA);
    this.stato = "cammina";
    // Durante l'entrata uso una vista larga, così si vede tutto il percorso; quando si siede torno alla vista del candidato.
    this.vista("ampia");
  }

  // L'animazione "alzarsi" sposta le anche in avanti di circa mezzo metro: per sedersi parto da lì.
  puntoInPiedi() { return POSTO_RECRUITER.clone().add(new THREE.Vector3(0, 0, 3.34 * SCALA)); }

  congeda() {
    if (!this.pronta || this.stato !== "seduto") return;
    this.alzarsi.reset(); this.alzarsi.timeScale = 1; this.alzarsi.play();
    this.stato = "alzato";
    // In piedi dietro la scrivania riempirebbe la vista del candidato: passo alla vista dal lato della stanza.
    this.vista("ampia");
    this.segnale("saluta");
  }

  segnale(nome) { this.gesto = { nome: nome || "neutro", t: 0 }; }
  parla(si) { this.parlando = !!si; }

  disegna() {
    const dt = Math.min(this.orologio.getDelta(), 0.1);
    // Se la scena non è visibile (altre schermate della pagina) non disegno: risparmio batteria e processore.
    if (!this.canvas.clientWidth) return;
    if (this.stato === "cammina") this.cammina(dt);
    if (this.stato === "siede" && this.alzarsi.time <= 0.001) { this.alzarsi.timeScale = 0; this.alzarsi.time = 0; this.stato = "seduto"; this.usaCamera(this.camAva); this.segnale("saluta"); }
    this.mixer.update(dt);
    // Le ossa che l'animazione non tocca non vengono rimesse a posto dal mixer: salvo la posa e la ripristino dopo il disegno,
    // altrimenti i gesti si sommerebbero fotogramma dopo fotogramma.
    const salvate = Object.values(this.ossa).map(o => [o, o.quaternion.clone()]);
    this.gesti(dt);
    this.renderer.render(this.scena, this.camera);
    for (const [o, q] of salvate) o.quaternion.copy(q);
  }

  cammina(dt) {
    const meta = this.percorso[this.tappa], pos = this.figura.position;
    const dir = meta.clone().sub(pos); dir.y = 0;
    const dist = dir.length(), passo = 0.9 * dt;
    const angolo = Math.atan2(dir.x, dir.z);
    this.figura.rotation.y += Math.atan2(Math.sin(angolo - this.figura.rotation.y), Math.cos(angolo - this.figura.rotation.y)) * Math.min(1, dt * 6);
    if (dist > passo) { pos.add(dir.normalize().multiplyScalar(passo)); return; }
    pos.copy(meta);
    if (++this.tappa < this.percorso.length) return;
    // Arrivato: si gira verso il candidato e si siede.
    this.figura.rotation.y = 0;
    this.figura.position.copy(POSTO_RECRUITER);
    this.camminata.fadeOut(0.25);
    this.alzarsi.reset(); this.alzarsi.time = this.durataAlzarsi; this.alzarsi.timeScale = -1; this.alzarsi.setEffectiveWeight(1); this.alzarsi.play();
    this.stato = "siede";
  }

  // Gesti procedurali sopra la posa seduta: piccole rotazioni di testa, collo, busto e braccio destro.
  gesti(dt) {
    if (this.stato !== "seduto" && this.stato !== "alzato") return;
    const g = this.gesto; g.t += dt;
    const o = this.ossa, t = g.t, T = performance.now() / 1000;
    const ruota = (osso, x = 0, y = 0, z = 0) => { if (osso) osso.rotation.x += x, osso.rotation.y += y, osso.rotation.z += z; };
    // Respiro e piccoli movimenti della testa quando parla.
    ruota(o.Spine1, Math.sin(T * 1.6) * 0.012);
    if (this.parlando) ruota(o.Head, Math.sin(T * 7) * 0.035, Math.sin(T * 2.3) * 0.05);
    const dissolvi = (durata) => Math.max(0, 1 - t / durata);
    switch (g.nome) {
      case "annuisce": ruota(o.Head, Math.sin(t * 9) * 0.18 * dissolvi(1.6)); break;
      case "pensieroso": { const k = Math.min(1, t * 2) * dissolvi(4); ruota(o.Head, 0.1 * k, 0, 0.16 * k); ruota(o.Neck, 0, 0.12 * k); break; }
      case "sorride": { const k = Math.min(1, t * 3) * dissolvi(3); ruota(o.Head, -0.06 * k, 0, -0.1 * k); ruota(o.Spine2, 0.06 * k); break; }
      case "serio": { const k = Math.min(1, t * 3) * dissolvi(4); ruota(o.Spine2, -0.06 * k); ruota(o.Head, 0.08 * k); break; }
      case "saluta": case "congeda": {
        const k = Math.min(1, t * 3) * dissolvi(2.6);
        // Gomito in fuori e avambraccio in alto (assi trovati misurando la posizione della mano), poi la mano oscilla.
        ruota(o.LeftArm, -1.2 * k, 0, 0.3 * k); ruota(o.LeftForeArm, 0, -1.4 * k, Math.sin(t * 9) * 0.35 * k);
        ruota(o.Head, 0.05 * k * Math.sin(t * 4));
        break;
      }
    }
  }

  // Una vista diversa: "ampia" è una camera mia dal lato della stanza (si vedono porta, scrivania e recruiter),
  // gli altri nomi sono le camere di AVA.
  vista(nome) {
    if (nome === "ampia") { this.camera.fov = 62; this.camera.position.copy(daBlender(-1.7, -0.6, 2.1)); this.camera.lookAt(daBlender(0.6, -0.1, 0.7)); this.camera.updateProjectionMatrix(); return; }
    this.usaCamera(this.camere[nome]);
  }
}
