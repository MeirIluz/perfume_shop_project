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
        floatBottle(t);
        if (visible && !still) requestAnimationFrame(frame);
    }
    requestAnimationFrame(frame);

    // ---- 1. The bottle floats: read the water height under its left and right side ----
    // The average height lifts/sinks it, the difference between the sides tilts it.
    // It follows with easing (0.08 per frame) so it rocks like something with weight, not jitter.
    const bob = hero.querySelector(".feat-bob"), refl = hero.querySelector(".feat-reflect");
    const rctx = refl && refl.getContext("2d");
    const bobState = { y: 0, tilt: 0 };
    let r = null;   // hero position, measured once per frame
    function heightAt(px, py) {   // px/py in screen pixels relative to the hero -> water height there
        const x = Math.round((px + 12) * W / (r.width + 24)), y = Math.round((py + 12) * H / (r.height + 24));
        return x > 0 && y > 0 && x < W - 1 && y < H - 1 ? cur[y * W + x] : 0;
    }
    function floatBottle(t) {
        if (!bob) return;
        const hr = r = hero.getBoundingClientRect(), br = bob.getBoundingClientRect(), rr = refl && refl.getBoundingClientRect();
        const baseY = br.bottom - hr.top - 15, left = br.left - hr.left + br.width * 0.25, right = br.left - hr.left + br.width * 0.75;
        const hL = heightAt(left, baseY), hR = heightAt(right, baseY);
        bobState.y += (Math.max(-14, Math.min(14, (hL + hR) * 6)) - bobState.y) * 0.08;          // pushed-down water (negative) -> bottle dips
        bobState.tilt += (Math.max(-10, Math.min(10, (hR - hL) * 9)) - bobState.tilt) * 0.08;   // capped: rocks, never tips over
        const idle = Math.sin(t * 1.1) * 3;                             // gentle floating even on calm water
        bob.style.transform = `translateY(${(-bobState.y + idle).toFixed(2)}px) rotate(${bobState.tilt.toFixed(2)}deg)`;
        drawReflection(t, idle - bobState.y, hr, rr);
    }

    // ---- 3. Reflection: the photo drawn upside down, one thin row at a time. Each row is shifted
    // sideways by a sine wave plus the water slope at that spot, so the mirror image wobbles like on water.
    function drawReflection(t, lift, hr, rr) {
        if (!rctx || !photo || !photo.complete || !photo.naturalWidth) return;
        const w = refl.width = refl.clientWidth, h = refl.height = refl.clientHeight;
        const pw = photo.clientWidth, ph = photo.clientHeight, x0 = (w - pw) / 2;
        const sx = photo.naturalWidth / pw, sy = photo.naturalHeight / ph;
        rctx.clearRect(0, 0, w, h);
        for (let row = 0; row < h; row += 2) {
            const srcRow = ph - 1 - row + lift;                        // read the bottle from its base upward
            if (srcRow < 0 || srcRow >= ph) continue;
            const slope = heightAt(rr.left - hr.left + w / 2, rr.top - hr.top + row) * 1.5;
            const wobble = Math.sin(row * 0.22 - t * 2.6) * (1 + row * 0.06) + slope;
            rctx.drawImage(photo, 0, srcRow * sy, photo.naturalWidth, 2 * sy, x0 + wobble, row, pw, 2);
        }
        // fade it out downward, and keep it faint like a real reflection
        rctx.globalCompositeOperation = "destination-in";
        const g = rctx.createLinearGradient(0, 0, 0, h);
        g.addColorStop(0, "rgba(0,0,0,.45)"); g.addColorStop(1, "rgba(0,0,0,0)");
        rctx.fillStyle = g; rctx.fillRect(0, 0, w, h);
        rctx.globalCompositeOperation = "source-over";
    }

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
// =====================================================================
// 4 + 5. Mist layer: one transparent canvas over the whole page (clicks pass through it).
// Soft round "puffs" are drawn on it: a trail behind the mouse (4) and the add-to-cart spray (5).
// The loop only runs while there are puffs to draw.
// =====================================================================
const mist = (() => {
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) return null;
    const cv = document.createElement("canvas");
    cv.className = "mist-layer"; cv.setAttribute("aria-hidden", "true");
    document.body.appendChild(cv);
    const g = cv.getContext("2d");
    const size = () => { cv.width = innerWidth; cv.height = innerHeight; };
    size(); addEventListener("resize", size);
    const puffs = [];
    let running = false;

    function add(p) {
        puffs.push(Object.assign({ vx: 0, vy: 0, age: 0, life: 900, r: 14, grow: 30, alpha: .22 }, p));
        if (puffs.length > 260) puffs.shift();
        if (!running) { running = true; last = performance.now(); requestAnimationFrame(loop); }
    }
    let last = 0;
    function loop(now) {
        const dt = Math.min(50, now - last); last = now;
        g.clearRect(0, 0, cv.width, cv.height);
        for (let i = puffs.length - 1; i >= 0; i--) {
            const p = puffs[i];
            p.age += dt;
            if (p.target) {                         // spray puff flying to the cart: steer toward it
                const t = p.target.getBoundingClientRect(), tx = t.left + t.width / 2, ty = t.top + t.height / 2;
                if (p.age > p.wait) { p.vx += (tx - p.x) * 0.0009 * dt; p.vy += (ty - p.y) * 0.0009 * dt; p.vx *= 0.9; p.vy *= 0.9; }
                if (Math.hypot(tx - p.x, ty - p.y) < 14 && p.age > p.wait) { p.onArrive && p.onArrive(); puffs.splice(i, 1); continue; }
            }
            p.x += p.vx * dt / 16; p.y += p.vy * dt / 16;
            if (!p.target) { p.vy -= 0.004 * dt; p.vx *= 0.98; }   // trail mist drifts up slowly, like spray
            const k = p.age / p.life;
            if (k >= 1) { puffs.splice(i, 1); continue; }
            const r = p.r + p.grow * k, a = p.alpha * (1 - k);
            const grd = g.createRadialGradient(p.x, p.y, 0, p.x, p.y, r);
            grd.addColorStop(0, hexA(p.color, a)); grd.addColorStop(1, hexA(p.color, 0));
            g.fillStyle = grd; g.beginPath(); g.arc(p.x, p.y, r, 0, Math.PI * 2); g.fill();
        }
        if (puffs.length) requestAnimationFrame(loop); else { running = false; g.clearRect(0, 0, cv.width, cv.height); }
    }
    function hexA(hex, a) {
        const n = parseInt(hex.replace("#", ""), 16);
        return `rgba(${n >> 16 & 255},${n >> 8 & 255},${n & 255},${a})`;
    }
    return { add };
})();

// Which perfume color is under the mouse? A card's data-color, the details page's color, the hero's, or gold.
function perfumeColorAt(el) {
    const card = el && el.closest && el.closest("[data-color]");
    if (card) return card.dataset.color;
    const holder = el && el.closest && el.closest(".detail, .hero");
    const c = holder && getComputedStyle(holder).getPropertyValue(holder.classList.contains("hero") ? "--fc" : "--pc").trim();
    return c && c.startsWith("#") ? c : "#c9a96e";
}

// 4. Mist cursor: a puff every ~10px the mouse travels (not on touch screens)
if (mist && matchMedia("(pointer: fine)").matches) {
    let lx = -99, ly = -99;
    addEventListener("mousemove", e => {
        if (Math.hypot(e.clientX - lx, e.clientY - ly) < 10) return;
        lx = e.clientX; ly = e.clientY;
        mist.add({ x: e.clientX, y: e.clientY, vx: (Math.random() - .5) * .6, vy: -.2, color: perfumeColorAt(e.target), r: 6, grow: 22, life: 800, alpha: .25 });
    }, { passive: true });
}

// 5. Add to Cart spray: a burst of mist out of the bottle's top, which then flies into the cart icon.
// shortcut: the cart is not built yet, so the button only plays the effect; when the cart exists,
// keep this and also send the product to the server.
document.addEventListener("click", e => {
    const btn = e.target.closest(".js-add-to-cart");
    if (!btn) return;
    const holder = btn.closest(".perfume-card, .detail");
    const bottle = holder && holder.querySelector(".bottle-img, svg");
    const cart = document.getElementById("cart-icon");
    if (!bottle || !cart) return;
    const color = perfumeColorAt(holder), b = bottle.getBoundingClientRect();
    const nx = b.left + b.width / 2, ny = b.top + b.height * 0.12;     // the nozzle
    let arrived = 0;
    for (let i = 0; i < 34; i++) {
        const ang = -Math.PI / 2 + (Math.random() - .5) * 1.6, sp = 2 + Math.random() * 4;
        mist && mist.add({
            x: nx, y: ny, vx: Math.cos(ang) * sp, vy: Math.sin(ang) * sp, color, r: 5, grow: 10, life: 4000, alpha: .45,
            target: cart, wait: 250 + Math.random() * 250,
            onArrive: () => { if (++arrived === 1) { cart.classList.remove("bump"); void cart.offsetWidth; cart.classList.add("bump"); } }
        });
    }
    if (!mist) { cart.classList.remove("bump"); void cart.offsetWidth; cart.classList.add("bump"); }
});

// =====================================================================
// 7. Page transition: opening a perfume grows a circle of its color from the click point to fill
// the screen, then the next page starts covered in that same color and dissolves into view
// (the color is passed along in sessionStorage; see the small script in _Layout's <head>).
// =====================================================================
document.addEventListener("click", e => {
    const a = e.target.closest('a[href*="/Products/Details/"]');
    if (!a || e.ctrlKey || e.metaKey || e.shiftKey || e.button !== 0) return;
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    e.preventDefault();
    const color = perfumeColorAt(a);
    const wipe = document.createElement("div");
    wipe.className = "page-wipe";
    wipe.style.background = color;
    wipe.style.clipPath = `circle(0px at ${e.clientX}px ${e.clientY}px)`;
    document.body.appendChild(wipe);
    requestAnimationFrame(() => requestAnimationFrame(() => {
        wipe.style.clipPath = `circle(150vmax at ${e.clientX}px ${e.clientY}px)`;
    }));
    sessionStorage.setItem("wipe", color);
    setTimeout(() => location.href = a.href, 420);
});
// arriving page: fade the color cover away
if (document.documentElement.classList.contains("wiping")) {
    sessionStorage.removeItem("wipe");
    requestAnimationFrame(() => requestAnimationFrame(() => document.documentElement.classList.add("wipe-out")));
    setTimeout(() => document.documentElement.classList.remove("wiping", "wipe-out"), 900);
}
// coming back with the browser's Back button can restore the old page with the circle still on it
addEventListener("pageshow", e => { if (e.persisted) document.querySelectorAll(".page-wipe").forEach(w => w.remove()); });
