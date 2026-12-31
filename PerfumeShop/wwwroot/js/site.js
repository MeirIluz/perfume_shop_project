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
    // It follows with slow easing (2.5% per frame) so it sways like something heavy, not jitter.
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
        bobState.y += (Math.max(-6, Math.min(6, (hL + hR) * 2.5)) - bobState.y) * 0.025;          // pushed-down water (negative) -> bottle dips
        bobState.tilt += (Math.max(-3, Math.min(3, (hR - hL) * 3)) - bobState.tilt) * 0.025;   // slow easing + small cap: a heavy bottle that sways, never shakes
        const idle = Math.sin(t * 1.1) * 3;                             // gentle floating even on calm water
        bob.style.transform = `translateY(${(-bobState.y + idle).toFixed(2)}px) rotate(${bobState.tilt.toFixed(2)}deg)`;
        drawReflection(t, idle - bobState.y, hr, rr);
    }

    // ---- 3. Reflection: the photo drawn upside down in small tiles (2px tall, 16px wide). Each tile is
    // moved by the real water under it: sideways by the wave's slope, up/down by its height, and it is
    // dimmed where the wave faces away from the light. So when the wake passes, the waves break it up.
    function drawReflection(t, lift, hr, rr) {
        if (!rctx || !photo || !photo.complete || !photo.naturalWidth) return;
        const w = refl.width = refl.clientWidth, h = refl.height = refl.clientHeight;
        const pw = photo.clientWidth, ph = photo.clientHeight, x0 = (w - pw) / 2;
        const sx = photo.naturalWidth / pw, sy = photo.naturalHeight / ph, TILE = 16;
        const ox = rr.left - hr.left, oy = rr.top - hr.top;
        rctx.clearRect(0, 0, w, h);
        for (let row = 0; row < h; row += 2) {
            for (let tx = 0; tx < pw; tx += TILE) {
                const px = ox + x0 + tx + TILE / 2, py = oy + row;
                const here = heightAt(px, py), slopeX = heightAt(px - 6, py) - heightAt(px + 6, py);
                const srcRow = ph - 1 - row + lift + here * 3;               // waves stretch it up and down
                if (srcRow < 0 || srcRow >= ph) continue;
                const shift = Math.sin(row * 0.22 - t * 2.2) * (0.6 + row * 0.04) + slopeX * 9;
                rctx.globalAlpha = Math.max(0.15, Math.min(1, 1 - slopeX * 0.8));
                const tw = Math.min(TILE, pw - tx);
                rctx.drawImage(photo, tx * sx, srcRow * sy, tw * sx, 2 * sy, x0 + tx + shift, row, tw, 2);
            }
        }
        rctx.globalAlpha = 1;
        // fade it out downward, and keep it faint like a real reflection
        rctx.globalCompositeOperation = "destination-in";
        const g = rctx.createLinearGradient(0, 0, 0, h);
        g.addColorStop(0, "rgba(0,0,0,.6)"); g.addColorStop(1, "rgba(0,0,0,0)");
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
// A form that was already sent can't be sent again while the page waits for the answer.
// (Together with the double-click rule in _Layout.cshtml: "Add product" or "+ Add" stock could run twice.)
// =====================================================================
document.addEventListener("submit", e => {
    if (e.defaultPrevented || e.target.method !== "post" || e.target.matches(".js-add-form")) return;
    if (e.target.dataset.sent) e.preventDefault();
    e.target.dataset.sent = "1";
});
addEventListener("pageshow", () => document.querySelectorAll("form[data-sent]").forEach(f => delete f.dataset.sent));

// The server answers fetch() with JSON. Anything else is an error page, usually because someone signed in or out
// in another tab, so this page's security token is old.
async function readJson(res) {
    if ((res.headers.get("content-type") || "").includes("json")) return res.json();
    const text = "This page is out of date. Please reload it and try again.";
    return { message: text, error: text };
}

// =====================================================================
// Add to Cart. The form is sent with fetch() as a POST, asking for a JSON answer:
//   200 {"ok":true,"count":3}            -> a small copy of the bottle flies into the cart icon, the badge updates
//   400 {"ok":false,"message":"..."}     -> the server's reason is shown (out of stock, too many, admin...)
// Without JavaScript the same form simply posts and the server redirects back with a message.
// =====================================================================
document.addEventListener("submit", async e => {
    const form = e.target.closest(".js-add-form");
    if (!form) return;
    e.preventDefault();
    const btn = form.querySelector("button");
    btn.disabled = true;                              // no double-click double-adds
    try {
        const res = await fetch(form.action, { method: "POST", body: new FormData(form), headers: { "Accept": "application/json" } });
        const data = await readJson(res);
        if (!res.ok) { toast(data.message || "Could not add this perfume.", true); return; }
        flyToCart(form, () => {
            setCartCount(data.count);
            // a confirmed AI suggestion is done: swap the Yes/No buttons for a note
            if (form.classList.contains("advisor-confirm")) form.replaceWith(Object.assign(document.createElement("small"), { textContent: "Added to your bag." }));
        });
    } catch {
        toast("Could not reach the shop. Please try again.", true);
    } finally {
        btn.disabled = false;
    }
});

function setCartCount(n) {
    const badge = document.querySelector("#cart-icon .cart-count");
    if (!badge) return;
    badge.textContent = n;
    badge.classList.toggle("empty", n === 0);
}

function toast(text, isError) {
    const t = document.getElementById("toast");
    if (!t) { alert(text); return; }
    t.textContent = text;
    t.className = "toast-msg show" + (isError ? " error" : "");
    clearTimeout(t._timer);
    t._timer = setTimeout(() => t.className = "toast-msg", 3500);
}

// A small copy of the chosen bottle jumps out and flies in an arc into the cart icon, shrinking as it goes.
function flyToCart(from, done) {
    const holder = from.closest(".perfume-card, .detail");
    const bottle = holder && holder.querySelector(".bottle-img, svg");
    const cart = document.getElementById("cart-icon");
    const bumpCart = () => { if (cart) { cart.classList.remove("bump"); void cart.offsetWidth; cart.classList.add("bump"); } done(); };
    if (!bottle || !cart || matchMedia("(prefers-reduced-motion: reduce)").matches) { bumpCart(); return; }

    const b = bottle.getBoundingClientRect(), c = cart.getBoundingClientRect();
    const mini = bottle.cloneNode(true);
    mini.classList.add("fly-bottle");
    mini.classList.remove("vt-bottle");
    Object.assign(mini.style, { left: b.left + "px", top: b.top + "px", width: b.width + "px", height: b.height + "px" });
    document.body.appendChild(mini);

    // the arc: up from the card, then down into the cart (x moves evenly, y follows a curve)
    const dx = c.left + c.width / 2 - (b.left + b.width / 2), dy = c.top + c.height / 2 - (b.top + b.height / 2);
    const end = 0.12;                               // final size compared to the card's bottle
    const frames = [];
    for (let i = 0; i <= 20; i++) {
        const k = i / 20, lift = -140 * Math.sin(Math.PI * k);   // the arc's height
        const s = i < 4 ? 1 - 0.45 * (i / 4) : 0.55 - (0.55 - end) * ((i - 4) / 16);   // pop out, then shrink
        frames.push({ transform: `translate(${dx * k}px, ${dy * k + lift * (1 - k)}px) scale(${s}) rotate(${-20 * Math.sin(Math.PI * k)}deg)`, opacity: i === 20 ? 0.4 : 1 });
    }
    mini.animate(frames, { duration: 850, easing: "cubic-bezier(.45,.05,.4,1)" }).onfinish = () => { mini.remove(); bumpCart(); };
}

// Cart page: changing a quantity saves it right away (the form posts, the server checks stock)
// If "Go to checkout" is clicked right after typing, the quantity is saved first and then checkout opens.
let savingQty = null;
document.addEventListener("change", e => {
    if (e.target.matches(".qty-input")) { savingQty = e.target.form; savingQty.submit(); }
});
document.addEventListener("click", e => {
    const link = e.target.closest(".js-checkout");
    if (!link || !savingQty) return;
    e.preventDefault();
    savingQty.append(Object.assign(document.createElement("input"), { type: "hidden", name: "returnUrl", value: link.getAttribute("href") }));
    savingQty.submit();
});

// =====================================================================
// Page transition: when a perfume is opened, its bottle smoothly grows from its spot in the gallery
// to its spot on the details page while the rest of the page cross-fades. This uses the browser's
// View Transitions feature: both pages give the bottle the same name ("hero-bottle"), and the
// browser animates between the two positions. Browsers without the feature just open the page normally.
// =====================================================================
document.addEventListener("click", e => {
    const a = e.target.closest('a[href*="/Products/Details/"]');
    if (!a) return;
    document.querySelectorAll(".vt-bottle").forEach(el => el.classList.remove("vt-bottle"));
    const img = a.querySelector(".bottle-img, svg") || a.closest(".perfume-card, .featured")?.querySelector(".bottle-img, svg");
    if (img) img.classList.add("vt-bottle");      // only the clicked bottle carries the name
});
addEventListener("pageshow", () => document.querySelectorAll(".vt-bottle").forEach(el => el.classList.remove("vt-bottle")));

// Checkout: the Confirm Payment button works once (a double-click sends a single request).
// The server is still protected on its own by the unique checkout id.
document.addEventListener("submit", e => {
    const b = e.target.querySelector(".js-once");
    if (b && !e.defaultPrevented) setTimeout(() => { b.disabled = true; b.textContent = "Processing payment…"; }, 0);
});

// Admin: forms marked js-confirm ask first (remove product, delete category)
document.addEventListener("submit", e => {
    const f = e.target.closest(".js-confirm");
    if (f && !confirm(f.dataset.confirm || "Are you sure?")) e.preventDefault();
}, true);

// =====================================================================
// AI perfume advisor (the panel in the corner).
// Sends {"message": "...", "history": [...]} as JSON to POST /Assistant/Ask
// (anti-forgery token in a header) and shows the JSON answer:
//   200 {reply, intent, noMatch, products:[...]}  -> the reply + up to 3 product cards from the database
//   400 / 502 / 504 {error}                        -> the error text; the rest of the shop keeps working
// =====================================================================
(() => {
    const box = document.getElementById("advisor");
    if (!box) return;
    const panel = box.querySelector(".advisor-panel"), toggle = box.querySelector(".advisor-toggle");
    const log = box.querySelector(".advisor-log"), form = box.querySelector(".advisor-form");
    const input = form.querySelector("input[name=message]");
    const token = form.querySelector("input[name=__RequestVerificationToken]").value;
    const key = "advisor:" + box.dataset.user;   // one chat per user (and one for guests), kept while the tab is open
    let history = [];
    try { history = JSON.parse(sessionStorage.getItem(key)) || []; } catch { }   // unreadable saved chat: start a new one

    const open = show => {
        panel.hidden = !show;
        box.dataset.open = show;
        toggle.setAttribute("aria-expanded", show);
        if (show) { input.focus(); log.scrollTop = log.scrollHeight; }
    };
    toggle.addEventListener("click", () => open(panel.hidden));
    box.querySelector(".advisor-close").addEventListener("click", () => open(false));
    document.addEventListener("keydown", e => { if (e.key === "Escape" && !panel.hidden) open(false); });

    const esc = s => String(s).replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
    const money = n => "$" + Number(n).toFixed(2);
    const say = (text, who, extra = "") => {
        const p = document.createElement("div");
        p.className = "msg " + who + extra;
        p.textContent = text;
        log.appendChild(p);
        log.scrollTop = log.scrollHeight;
        return p;
    };
    // add_to_cart: the AI only proposes. The customer confirms with the button, which is the normal POST /Cart/Add.
    const confirmForm = (p, qty) => `<form action="/Cart/Add" method="post" class="js-add-form advisor-confirm">
            <input type="hidden" name="__RequestVerificationToken" value="${esc(token)}">
            <input type="hidden" name="productId" value="${p.id}"><input type="hidden" name="quantity" value="${qty}">
            <button class="btn btn-shop btn-sm js-add-to-cart">Yes, add ${qty > 1 ? qty + " bottles" : "it"}</button>
            <button type="button" class="btn btn-shop-outline btn-sm" onclick="this.form.replaceWith(Object.assign(document.createElement('small'), {textContent: 'Not added.'}))">No thanks</button></form>`;
    const cards = (products, confirmQty = 0) => {
        if (!products.length) return;
        const wrap = document.createElement("div");
        wrap.className = "advisor-cards";
        wrap.innerHTML = products.map(p => `
            <div class="advisor-card" style="--pc:${esc(p.color)}">
                <a href="${esc(p.url)}">${p.imageUrl ? `<img src="${esc(p.imageUrl)}" alt="">` : ""}</a>
                <div class="advisor-card-body">
                    <div class="brand">${esc(p.brand)}</div>
                    <a href="${esc(p.url)}" class="name">${esc(p.name)}</a>
                    <div>${p.regularPrice ? `<s>${money(p.regularPrice)}</s> ` : ""}<b>${money(p.price)}</b>
                        <span class="${p.stock > 0 ? "in" : "out"}">${p.stock > 0 ? "in stock" : "out of stock"}</span></div>
                    ${confirmQty ? confirmForm(p, confirmQty) : p.stock > 0 ? `<form action="/Cart/Add" method="post" class="js-add-form">
                        <input type="hidden" name="__RequestVerificationToken" value="${esc(token)}">
                        <input type="hidden" name="productId" value="${p.id}">
                        <button class="btn btn-shop btn-sm js-add-to-cart">Add to Cart</button></form>` : ""}
                </div>
            </div>`).join("");
        log.appendChild(wrap);
        log.scrollTop = log.scrollHeight;
    };

    // replay this tab's earlier conversation
    history.forEach(h => say(h.text, h.role === "user" ? "me" : "bot"));

    let waiting = false;   // one question at a time, so the answers can't arrive in the wrong order
    async function ask(message) {
        if (waiting) return;
        waiting = true;
        say(message, "me");
        input.value = "";
        form.querySelector("button").disabled = true;
        const thinking = say("Smelling the shelves…", "bot", " thinking");
        try {
            const res = await fetch("/Assistant/Ask", {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": token },
                // the names of the perfumes shown go with each answer, so the AI knows what "the last one" was
                body: JSON.stringify({ message, history: history.slice(-6).map(h => ({ role: h.role, text: (h.text + (h.shown ? "\n[Perfumes shown: " + h.shown + "]" : "")).slice(0, 1500) })) }),
            });
            const data = await readJson(res);
            thinking.remove();
            if (!res.ok) { say(data.error || "Something went wrong. Please try again.", "bot", " error"); return; }
            say(data.reply, "bot", data.noMatch ? " nomatch" : "");
            cards(data.products, data.intent === "add_to_cart" ? data.quantity : 0);
            history.push({ role: "user", text: message }, { role: "model", text: data.reply, shown: data.products.map(p => p.brand + " " + p.name).join(", ") });
            sessionStorage.setItem(key, JSON.stringify(history.slice(-8)));
        } catch {
            thinking.remove();
            say("I can't reach the shop right now. Please check your connection and try again.", "bot", " error");
        } finally {
            waiting = false;
            form.querySelector("button").disabled = false;
            input.focus();
        }
    }

    form.addEventListener("submit", e => {
        e.preventDefault();
        const m = input.value.trim();
        if (m) ask(m);
    });
    box.querySelectorAll(".advisor-ideas button").forEach(b => b.addEventListener("click", () => ask(b.textContent)));
})();
