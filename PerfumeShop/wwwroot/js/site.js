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

// Dark mode toggle: flips <html data-theme> and saves the choice in a cookie for a year,
// so the server (_Layout.cshtml) renders the same theme on the next page.
const themeBtn = document.getElementById("theme-toggle");
if (themeBtn) {
    themeBtn.addEventListener("click", () => {
        const dark = document.documentElement.dataset.theme !== "dark";
        document.documentElement.dataset.theme = dark ? "dark" : "light";
        document.cookie = `theme=${dark ? "dark" : "light"}; path=/; max-age=31536000; SameSite=Lax`;
        themeBtn.textContent = dark ? "☀️" : "🌙";
    });
}

// Glass navbar: shrink it and add a shadow once the page is scrolled
const nav = document.querySelector(".glass-nav");
const onScroll = () => nav && nav.classList.toggle("scrolled", scrollY > 20);
addEventListener("scroll", onScroll, { passive: true });
onScroll();

// Scroll animations: elements with .reveal fade and slide in the first time they come into view.
// Cards in the same row get a small extra delay each (--rd), so they arrive one after another.
const revealer = new IntersectionObserver(entries => {
    for (const e of entries) {
        if (e.isIntersecting) { e.target.classList.add("in"); revealer.unobserve(e.target); }
    }
}, { threshold: 0.12 });
document.querySelectorAll(".reveal").forEach(el => revealer.observe(el));

// ---------- Home hero "sea waves" ----------
// The canvas is drawn at 1/6 of the real size, one color per cell, and the browser stretches it
// smoothly, so the waves look soft and it stays cheap. Every cell's color comes from a sum of sine
// waves that move with time; near the mouse an extra ring wave spreads out like a stone dropped in water.
const heroCanvas = document.querySelector(".hero-canvas");
if (heroCanvas) {
    const hero = heroCanvas.parentElement;
    const ctx = heroCanvas.getContext("2d");
    const CELL = 6;

    // Palette from the perfume of the day's color: deep shade, the color itself, a lighter neighbour
    // hue, a contrasting neighbour hue, and a pearly highlight
    const hex = getComputedStyle(hero).getPropertyValue("--fc").trim() || "#c9a96e";
    const [h, s, l] = hexToHsl(hex);
    const palette = [
        hsl(h, s, Math.max(0.12, l * 0.45)),
        hsl(h, s, l),
        hsl(h + 25, Math.min(1, s * 1.1), Math.min(0.8, l + 0.15)),
        hsl(h - 35, s * 0.9, Math.min(0.7, l + 0.05)),
        hsl(h + 10, s * 0.35, 0.88)
    ];

    let w = 0, hgt = 0, img = null;
    function resize() {
        w = Math.ceil(hero.clientWidth / CELL); hgt = Math.ceil(hero.clientHeight / CELL);
        heroCanvas.width = w; heroCanvas.height = hgt;
        img = ctx.createImageData(w, hgt);
    }
    resize();
    addEventListener("resize", resize);

    // mouse in canvas cells; the ripple follows it with easing and fades in/out (amp)
    const mouse = { x: w * 0.7, y: hgt * 0.5, tx: w * 0.7, ty: hgt * 0.5, amp: 0, target: 0 };
    hero.addEventListener("mousemove", e => {
        const r = hero.getBoundingClientRect();
        mouse.tx = (e.clientX - r.left) / CELL; mouse.ty = (e.clientY - r.top) / CELL; mouse.target = 1;
    });
    hero.addEventListener("mouseleave", () => mouse.target = 0);

    let visible = true;
    new IntersectionObserver(([e]) => { visible = e.isIntersecting; if (visible) requestAnimationFrame(draw); }).observe(hero);
    const still = matchMedia("(prefers-reduced-motion: reduce)").matches;

    function draw(now) {
        const t = now / 1000;
        mouse.x += (mouse.tx - mouse.x) * 0.08;
        mouse.y += (mouse.ty - mouse.y) * 0.08;
        mouse.amp += (mouse.target - mouse.amp) * 0.04;
        const data = img.data;
        const cx = w * (0.5 + 0.3 * Math.sin(t * 0.13)), cy = hgt * (0.5 + 0.3 * Math.cos(t * 0.17));
        let i = 0;
        for (let y = 0; y < hgt; y++) {
            for (let x = 0; x < w; x++) {
                let v = Math.sin(x * 0.07 + t * 0.6)
                      + Math.sin(y * 0.11 - t * 0.45)
                      + Math.sin((x * 0.7 + y) * 0.06 + t * 0.8)
                      + Math.sin(Math.hypot(x - cx, y - cy) * 0.09 - t * 0.9);
                if (mouse.amp > 0.01) {
                    const d = Math.hypot(x - mouse.x, y - mouse.y);
                    v += 2.2 * mouse.amp * Math.sin(d * 0.28 - t * 4) * Math.exp(-d / 35);
                }
                const c = pick(0.5 + v / 8.4);
                data[i++] = c[0]; data[i++] = c[1]; data[i++] = c[2]; data[i++] = 255;
            }
        }
        ctx.putImageData(img, 0, 0);
        if (visible && !still) requestAnimationFrame(draw);
    }
    requestAnimationFrame(draw);

    // smooth blend along the palette, position p from 0 to 1
    function pick(p) {
        p = Math.min(0.999, Math.max(0, p)) * (palette.length - 1);
        const k = Math.floor(p), f = p - k, a = palette[k], b = palette[k + 1];
        const e = f * f * (3 - 2 * f);
        return [a[0] + (b[0] - a[0]) * e, a[1] + (b[1] - a[1]) * e, a[2] + (b[2] - a[2]) * e];
    }
    function hexToHsl(hx) {
        const n = parseInt(hx.slice(1), 16), r = (n >> 16 & 255) / 255, g = (n >> 8 & 255) / 255, b = (n & 255) / 255;
        const max = Math.max(r, g, b), min = Math.min(r, g, b), d = max - min, L = (max + min) / 2;
        if (d === 0) return [0, 0, L];
        const S = d / (1 - Math.abs(2 * L - 1));
        const H = max === r ? ((g - b) / d + 6) % 6 : max === g ? (b - r) / d + 2 : (r - g) / d + 4;
        return [H * 60, S, L];
    }
    function hsl(H, S, L) {
        H = ((H % 360) + 360) % 360;
        const c = (1 - Math.abs(2 * L - 1)) * S, x = c * (1 - Math.abs((H / 60) % 2 - 1)), m = L - c / 2;
        const [r, g, b] = H < 60 ? [c, x, 0] : H < 120 ? [x, c, 0] : H < 180 ? [0, c, x] : H < 240 ? [0, x, c] : H < 300 ? [x, 0, c] : [c, 0, x];
        return [(r + m) * 255, (g + m) * 255, (b + m) * 255];
    }
}
