// EduQuest – synthesized sound effects (Web Audio, no asset files) and text-to-speech for pre-readers.

let ctx = null;
let muted = false;

function audio() {
    if (!ctx) {
        const Ctor = window.AudioContext || window.webkitAudioContext;
        if (!Ctor) return null;
        ctx = new Ctor();
    }
    if (ctx.state === 'suspended') ctx.resume();
    return ctx;
}

function tone(freq, start, duration, type = 'sine', gain = 0.15) {
    const ac = audio();
    if (!ac || muted) return;
    const osc = ac.createOscillator();
    const g = ac.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, ac.currentTime + start);
    g.gain.setValueAtTime(0.0001, ac.currentTime + start);
    g.gain.exponentialRampToValueAtTime(gain, ac.currentTime + start + 0.02);
    g.gain.exponentialRampToValueAtTime(0.0001, ac.currentTime + start + duration);
    osc.connect(g).connect(ac.destination);
    osc.start(ac.currentTime + start);
    osc.stop(ac.currentTime + start + duration + 0.05);
}

export const sfx = {
    correct() { [523, 659, 784].forEach((f, i) => tone(f, i * 0.08, 0.25, 'triangle')); },
    wrong() { tone(220, 0, 0.25, 'sine', 0.12); tone(196, 0.12, 0.3, 'sine', 0.1); },
    coin() { tone(988, 0, 0.08, 'square', 0.06); tone(1319, 0.07, 0.18, 'square', 0.06); },
    click() { tone(660, 0, 0.06, 'triangle', 0.08); },
    jump() { tone(392, 0, 0.12, 'triangle', 0.08); tone(587, 0.05, 0.12, 'triangle', 0.06); },
    levelUp() { [523, 659, 784, 1047, 1319].forEach((f, i) => tone(f, i * 0.1, 0.35, 'triangle', 0.14)); },
    purchase() { [784, 988, 1175].forEach((f, i) => tone(f, i * 0.07, 0.2, 'sine', 0.12)); },
    chest() { [392, 523, 659, 784, 1047].forEach((f, i) => tone(f, i * 0.06, 0.3, 'triangle', 0.12)); }
};

export function play(name) {
    const fn = sfx[name];
    if (fn) fn();
}

export function setMuted(value) {
    muted = !!value;
    if (muted && window.speechSynthesis) window.speechSynthesis.cancel();
}

/** Reads a question aloud. Emoji are stripped so the voice does not spell them out. */
export function speak(text, lang) {
    if (muted || !('speechSynthesis' in window) || !text) return;
    const clean = text.replace(/[\p{Extended_Pictographic}‍️]/gu, '').replace(/_/g, ' ').trim();
    if (!clean) return;
    window.speechSynthesis.cancel();
    const utterance = new SpeechSynthesisUtterance(clean);
    utterance.lang = lang === 'En' ? 'en-US' : lang === 'Ar' ? 'ar-SA' : 'fr-FR';
    utterance.rate = 0.9;
    utterance.pitch = 1.1;
    const voice = window.speechSynthesis.getVoices().find(v => v.lang && v.lang.startsWith(utterance.lang.substring(0, 2)));
    if (voice) utterance.voice = voice;
    window.speechSynthesis.speak(utterance);
}

export function stopSpeaking() {
    if ('speechSynthesis' in window) window.speechSynthesis.cancel();
}
