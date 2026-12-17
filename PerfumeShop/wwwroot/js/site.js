// Gallery hover effect: while the mouse is over a perfume card, tint the whole page
// with that perfume's color, glowing from where the card is (CSS does the drawing, see site.css body::before).
document.querySelectorAll(".perfume-card[data-color]").forEach(card => {
    card.addEventListener("mouseenter", () => {
        const r = card.getBoundingClientRect();
        const body = document.body;
        body.style.setProperty("--hover-color", card.dataset.color);
        body.style.setProperty("--hx", ((r.left + r.width / 2) / innerWidth * 100) + "%");
        body.style.setProperty("--hy", ((r.top + r.height / 2) / innerHeight * 100) + "%");
        body.classList.add("perfume-hover");
    });
    card.addEventListener("mouseleave", () => document.body.classList.remove("perfume-hover"));
});

// Scent icons orbit: after 2 s of hovering the ring starts turning. The speed eases
// up from 0 and, on mouse-out, eases back down, so the motion never jumps.
const ORBIT_DELAY = 2000;   // ms of hovering before it starts
const ORBIT_SPEED = 24;     // degrees per second at full speed
const orbits = [...document.querySelectorAll(".perfume-card")].map(card => {
    const ring = card.querySelector(".orbit");
    if (!ring) return null;
    const o = { ring, icons: [...ring.querySelectorAll("i")], angle: 0, speed: 0, hoverSince: null };
    card.addEventListener("mouseenter", () => { o.hoverSince = performance.now(); startLoop(); });
    card.addEventListener("mouseleave", () => { o.hoverSince = null; });
    return o;
}).filter(Boolean);

let running = false, last = 0;
function startLoop() {
    if (running) return;
    running = true;
    last = performance.now();
    requestAnimationFrame(tick);
}
function tick(now) {
    const dt = Math.min((now - last) / 1000, 0.1); // cap so a slow frame never causes a jump
    last = now;
    let anyMoving = false;
    for (const o of orbits) {
        const spinning = o.hoverSince !== null && now - o.hoverSince > ORBIT_DELAY;
        const target = spinning ? ORBIT_SPEED : 0;
        o.speed += (target - o.speed) * Math.min(1, dt * 1.2); // smooth ease towards target speed
        if (o.speed < 0.05 && !spinning) o.speed = 0;
        o.angle = (o.angle + o.speed * dt) % 360;
        o.ring.style.transform = `rotate(${o.angle}deg)`;
        for (const i of o.icons) i.style.transform = `rotate(${-o.angle}deg)`;
        if (o.speed > 0 || o.hoverSince !== null) anyMoving = true;
    }
    if (anyMoving) requestAnimationFrame(tick); else running = false;
}
