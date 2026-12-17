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

// ---------- Home hero: water with a "shark fin" wake ----------
// A small water simulation runs on a grid (one cell = 5x5 screen pixels). Every cell has a height.
// Each frame a cell's new height = average pull of its 4 neighbours - its previous height, slightly damped.
// That rule makes waves spread out. The mouse pushes the water down along the path it moved, and because
// the mouse moves faster than the waves spread, the waves pile up behind it in a V shape: a boat/fin wake.
const heroCanvas = document.querySelector(".hero-canvas");
if (heroCanvas) {
    const hero = heroCanvas.parentElement;
    const ctx = heroCanvas.getContext("2d");
    const CELL = 4, DAMPING = 0.982;   // lower = waves calm down sooner
    let W, H, cur, prev, img;

    function resize() {
        W = Math.ceil(hero.clientWidth / CELL); H = Math.ceil(hero.clientHeight / CELL);
        heroCanvas.width = W; heroCanvas.height = H;
        cur = new Float32Array(W * H); prev = new Float32Array(W * H);
        img = ctx.createImageData(W, H);
    }
    resize();
    addEventListener("resize", resize);

    // Colors: read them from the bottle photo itself, dark to light.
    // Fallback while the photo loads (or if there is none): shades of the stored color.
    let palette = shadesOf(getComputedStyle(hero).getPropertyValue("--fc").trim() || "#c9a96e");
    const photo = hero.querySelector(".featured .bottle-img");
    if (photo) {
        const usePhoto = () => { const p = paletteFromPhoto(photo); if (p) palette = p; };
        photo.complete ? usePhoto() : photo.addEventListener("load", usePhoto);
    }

    // The mouse pushes the water along the whole line it travelled since the last frame
    let last = null;
    hero.addEventListener("mousemove", e => {
        const r = hero.getBoundingClientRect();
        const p = { x: (e.clientX - r.left + 12) * W / (r.width + 24), y: (e.clientY - r.top + 12) * H / (r.height + 24) }; // canvas sticks out 12px on each side (see CSS)
        if (last) {
            // Push the same small amount for every cell of path travelled. So the energy depends on the
            // distance, not on how many mouse events fired: a slow drag adds almost nothing (no deep hole
            // under a resting cursor) and a fast swipe can't flood the whole banner.
            const dist = Math.hypot(p.x - last.x, p.y - last.y);
            const steps = Math.min(60, Math.floor(dist));
            for (let s = 1; s <= steps; s++)
                push(last.x + (p.x - last.x) * s / steps, last.y + (p.y - last.y) * s / steps, 0.55);
            if (steps === 0) return;   // moved less than one cell: keep the old start point, wait for more movement
        }
        last = p;
    });
    hero.addEventListener("mouseleave", () => last = null);

    function push(x, y, amount) {
        const cx = Math.round(x), cy = Math.round(y);
        // soft round "finger" (bell-shaped), so it makes long gentle waves instead of sharp little rings
        for (let dy = -3; dy <= 3; dy++)
            for (let dx = -3; dx <= 3; dx++) {
                const px = cx + dx, py = cy + dy;
                if (px < 1 || py < 1 || px >= W - 1 || py >= H - 1) continue;
                cur[py * W + px] -= amount * Math.exp(-(dx * dx + dy * dy) / 3);
            }
    }

    function step() {
        for (let y = 1; y < H - 1; y++)
            for (let x = 1; x < W - 1; x++) {
                const i = y * W + x;
                prev[i] = ((cur[i - 1] + cur[i + 1] + cur[i - W] + cur[i + W]) / 2 - prev[i]) * DAMPING;
            }
        [cur, prev] = [prev, cur];
        // smoothing pass: each cell leans a little toward its neighbours, which irons out small choppy
        // ripples and leaves only the soft, long waves
        for (let y = 1; y < H - 1; y++)
            for (let x = 1; x < W - 1; x++) {
                const i = y * W + x;
                // soft cap (tanh) so the water can never slosh higher than a gentle wave
                const v = cur[i] * 0.8 + (cur[i - 1] + cur[i + 1] + cur[i - W] + cur[i + W]) * 0.05;
                cur[i] = 4 * Math.tanh(v / 4);
            }
    }

    let visible = true, drops = 0;
    new IntersectionObserver(([e]) => { visible = e.isIntersecting; if (visible) requestAnimationFrame(frame); }).observe(hero);
    const still = matchMedia("(prefers-reduced-motion: reduce)").matches;

    function frame(now) {
        const t = now / 1000;
        // now and then a tiny drop, so the water never looks frozen
        if (++drops % 90 === 0) push(1 + Math.random() * (W - 2), 1 + Math.random() * (H - 2), 0.15);
        step();
        const d = img.data;
        for (let y = 0; y < H; y++)
            for (let x = 0; x < W; x++) {
                const i = y * W + x;
                // Lighting like real water, with the light coming from the top-left:
                // - slope facing the light = brighter, facing away = darker (diffuse)
                // - where the slope faces the light almost exactly, a white glint appears (specular), like sun on waves
                // - the water is a bit darker in the trough and lighter on the crest (depth)
                const inside = x > 0 && x < W - 1 && y > 0 && y < H - 1;
                const sx = inside ? cur[i - 1] - cur[i + 1] : 0, sy = inside ? cur[i - W] - cur[i + W] : 0;
                const light = sx * 0.7 + sy * 0.5;
                const swell = Math.sin(x * 0.03 + t * 0.4) * Math.sin(y * 0.045 - t * 0.3) * 0.12;
                const c = pick(0.45 + swell + light * 0.4 + cur[i] * 0.03);
                const glint = light > 0.6 ? Math.min(1, (light - 0.6) * 0.9) ** 2 : 0;
                const o = i * 4;
                d[o] = c[0] + (255 - c[0]) * glint; d[o + 1] = c[1] + (255 - c[1]) * glint; d[o + 2] = c[2] + (255 - c[2]) * glint; d[o + 3] = 255;
            }
        ctx.putImageData(img, 0, 0);
        if (visible && !still) requestAnimationFrame(frame);
    }
    requestAnimationFrame(frame);

    // smooth blend along the palette (dark -> light), p from 0 to 1
    function pick(p) {
        p = Math.min(0.999, Math.max(0, p)) * (palette.length - 1);
        const k = Math.floor(p), f = p - k, a = palette[k], b = palette[k + 1], e = f * f * (3 - 2 * f);
        return [a[0] + (b[0] - a[0]) * e, a[1] + (b[1] - a[1]) * e, a[2] + (b[2] - a[2]) * e];
    }

    // Shrink the photo to 40px, keep the solid (non-transparent) pixels, sort them dark to light and
    // take 5 of them evenly spread: those are the bottle's real colors, from its shadows to its shine.
    function paletteFromPhoto(im) {
        try {
            const c = document.createElement("canvas"), s = 40;
            c.width = s; c.height = s;
            const g = c.getContext("2d");
            g.drawImage(im, 0, 0, s, s);
            const px = g.getImageData(0, 0, s, s).data, cols = [];
            for (let i = 0; i < px.length; i += 4)
                if (px[i + 3] > 200) cols.push([px[i], px[i + 1], px[i + 2]]);
            if (cols.length < 20) return null;
            const lum = c => 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2];
            cols.sort((a, b) => lum(a) - lum(b));
            // Keep each color's hue but set its brightness to a fixed ladder, so very dark bottles
            // (e.g. Bleu de Chanel, almost black) still give water you can see waves on
            const targets = [22, 42, 66, 100, 160];
            return [0.08, 0.3, 0.55, 0.78, 0.95].map((q, k) => {
                const c = cols[Math.floor(q * (cols.length - 1))], f = targets[k] / Math.max(12, lum(c));
                const g = lum(c) * f;   // then make it a bit more colorful (further from gray)
                return c.map(v => Math.max(0, Math.min(255, g + (v * f - g) * 1.4)));
            });
        } catch { return null; }
    }
    function shadesOf(hex) {
        const n = parseInt(hex.slice(1), 16), base = [n >> 16 & 255, n >> 8 & 255, n & 255];
        return [0.35, 0.65, 1, 1.25, 1.6].map(k => base.map(v => Math.min(255, v * k)));
    }
}