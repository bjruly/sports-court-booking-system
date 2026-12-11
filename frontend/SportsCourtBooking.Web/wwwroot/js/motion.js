// Hiệu ứng của giao diện khách hàng: bóng bay vào lịch khi chọn giờ, số tiền chạy, pháo giấy khi đặt xong.
// Mọi hiệu ứng ở đây chỉ là phần thêm vào: trang đã ở đúng trạng thái trước khi hiệu ứng chạy.
document.addEventListener("DOMContentLoaded", () => {
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;

    const EASE_OUT = "cubic-bezier(.16, 1, .3, 1)";
    const number = new Intl.NumberFormat("vi-VN");
    const rolls = new WeakMap();

    // Chữ trên trang đã là số đúng; số chạy chỉ thay tạm trong lúc chuyển động.
    function roll(target, from, to) {
        cancelAnimationFrame(rolls.get(target));
        const finalText = target.textContent;
        const startedAt = performance.now();
        const step = now => {
            const progress = Math.min((now - startedAt) / 420, 1);
            if (progress === 1) {
                target.textContent = finalText;
                return;
            }
            const value = from + (to - from) * (1 - (1 - Math.max(progress, 0)) ** 4);
            target.textContent = `${number.format(Math.round(value / 1000) * 1000)}₫`;
            rolls.set(target, requestAnimationFrame(step));
        };
        rolls.set(target, requestAnimationFrame(step));
    }

    const centreOf = element => {
        const box = element.getBoundingClientRect();
        return { x: box.left + box.width / 2, y: box.top + box.height / 2 };
    };

    // ── Chọn giờ ──
    const summary = document.getElementById("summary");
    if (summary) {
        const time = document.getElementById("selectedRange");
        const total = document.getElementById("selectedTotal");
        const ball = summary.querySelector(".court-art-ball");
        const ballIcon = ball.querySelector("use").getAttribute("href");
        let flight;

        // Bóng bay theo đường vòng từ ô vừa bấm vào tấm lịch: lớp ngoài đi ngang, lớp trong nảy lên.
        function fly(slot) {
            flight?.remove();
            const isBar = ball.getClientRects().length === 0;
            const from = centreOf(slot);
            const to = isBar ? { x: time.getBoundingClientRect().left + 10, y: centreOf(time).y } : centreOf(ball);
            const peak = Math.min(from.y, to.y) - 70;
            const duration = 460;

            const current = document.createElement("div");
            flight = current;
            current.className = "ball-flight";
            current.setAttribute("aria-hidden", "true");
            current.innerHTML = `<div><svg class="icon"><use href="${ballIcon}"></use></svg></div>`;
            document.body.append(current);

            ball.animate([{ opacity: 0 }, { opacity: 0 }], { duration });
            current.animate([{ transform: `translateX(${from.x}px)` }, { transform: `translateX(${to.x}px)` }], { duration, fill: "both" });
            current.firstElementChild.animate([
                { transform: `translateY(${from.y}px) rotate(0deg)`, easing: "cubic-bezier(.2, .7, .5, 1)" },
                { transform: `translateY(${peak}px) rotate(200deg)`, easing: "cubic-bezier(.5, 0, .8, .4)" },
                { transform: `translateY(${to.y}px) rotate(360deg)` }
            ], { duration, fill: "both" }).finished.then(() => {
                current.remove();
                const landing = isBar ? time : ball.firstElementChild;
                landing.animate([{ transform: "none" }, { transform: `translateY(${isBar ? -4 : -14}px)` }, { transform: "none" }],
                    { duration: 320, easing: "ease-in-out" });
            }, () => {});
        }

        document.addEventListener("san:chon", event => {
            const { tapped, before, hours, lastTotal, total: newTotal } = event.detail;
            const added = hours.filter(hour => !before.includes(hour));
            const isLeftward = before.length > 0 && added[0] < before[0];

            // Màu chọn lan từ giờ đã có sang giờ vừa bấm.
            document.querySelectorAll(".slot").forEach(slot => {
                const index = added.indexOf(Number(slot.dataset.hour));
                slot.classList.remove("is-filling");
                if (index < 0) return;
                slot.style.setProperty("--i", String(isLeftward ? added.length - 1 - index : index));
                slot.style.setProperty("--fill-from", isLeftward ? "100%" : "0%");
                void slot.offsetWidth;
                slot.classList.add("is-filling");
            });

            if (hours.length > 0 && newTotal !== lastTotal) roll(total, lastTotal, newTotal);
            else cancelAnimationFrame(rolls.get(total));
            if (tapped && added.length > 0) fly(tapped);
            time.animate([{ opacity: .2, translate: "0 8px" }, { opacity: 1, translate: "0 0" }], { duration: 240, easing: EASE_OUT });
        });
    }

    // ── Xem lại: vừa áp dụng mã thì tiền chạy từ giá gốc xuống giá mới ──
    const discounted = document.querySelector("[data-roll-from]");
    if (discounted && document.documentElement.classList.contains("has-new-voucher")) {
        roll(discounted, Number(discounted.dataset.rollFrom), Number(discounted.dataset.rollTo));
    }

    // ── Trang chủ trên màn hình cảm ứng: bóng chạy một lượt trên thẻ vừa cuộn vào giữa màn hình ──
    if (matchMedia("(hover: none)").matches) {
        const centred = new IntersectionObserver(entries => entries.forEach(entry =>
            entry.target.classList.toggle("is-centred", entry.isIntersecting)), { rootMargin: "-45% 0px -45%" });
        document.querySelectorAll(".court-card").forEach(card => centred.observe(card));
    }

    // ── Đặt xong: pháo giấy bung ra từ con dấu trên vé, một lần ──
    const ticket = document.querySelector(".ticket.is-new");
    if (ticket) {
        const COUNT = 36;
        const colours = ["#35905b", "#f2b63c", "#ffffff", "#8fdcaa", "#e2703a"];
        const stamp = centreOf(ticket.querySelector(".ticket-stamp"));
        const layer = document.createElement("div");
        layer.className = "confetti";
        layer.setAttribute("aria-hidden", "true");
        document.body.append(layer);

        const falls = Array.from({ length: COUNT }, (_, index) => {
            const piece = document.createElement("i");
            const angle = index / COUNT * Math.PI * 2;
            const reach = 90 + Math.random() * 170;
            const x = stamp.x + Math.cos(angle) * reach;
            const y = stamp.y + Math.sin(angle) * reach * .6 - 70;
            const turn = Math.random() * 540 - 270;
            piece.style.background = colours[index % colours.length];
            if (index % 3 === 0) piece.style.borderRadius = "50%";
            layer.append(piece);
            return piece.animate([
                { transform: `translate(${stamp.x}px, ${stamp.y}px) rotate(0deg) scale(0)`, opacity: 1, easing: EASE_OUT },
                { transform: `translate(${x}px, ${y}px) rotate(${turn}deg) scale(1)`, opacity: 1, offset: .4, easing: "cubic-bezier(.4, 0, .9, .6)" },
                { transform: `translate(${x + turn / 8}px, ${y + 260}px) rotate(${turn * 2}deg) scale(1)`, opacity: 0 }
            ], { duration: 1500 + Math.random() * 500, delay: 640, fill: "both" }).finished;
        });
        Promise.allSettled(falls).then(() => layer.remove());
    }
});
