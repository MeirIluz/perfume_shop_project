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
