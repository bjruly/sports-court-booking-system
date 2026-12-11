// Các trang của luồng đặt sân: cơ sở (CourtDetails), chọn giờ (Schedule), xem lại (Review), thanh toán (Checkout), vé (Details).

// ── Xem lại: mã đã gõ mà chưa bấm Áp dụng thì áp dụng trước, để khách thấy giá mới rồi mới xác nhận ──
(() => {
    const input = document.getElementById("voucherCode");
    const confirmForm = document.getElementById("confirmForm");
    if (!input || !confirmForm) return;

    const rejected = input.defaultValue.trim().toUpperCase();
    confirmForm.addEventListener("submit", event => {
        const code = input.value.trim().toUpperCase();
        if (!code || code === rejected) return;

        event.preventDefault();
        event.stopImmediatePropagation();
        input.form.requestSubmit();
    });
})();

// ── Giữ chỗ, thanh toán: bấm đúp chỉ gửi một lần ──
document.querySelectorAll("form[data-once]").forEach(form => {
    const button = form.querySelector('[type="submit"]')
        ?? document.querySelector(`[type="submit"][form="${form.getAttribute("id")}"]`);
    const label = button.querySelector("span") ?? button;
    const original = label.innerHTML;
    let isSent = false;

    form.addEventListener("submit", event => {
        if (isSent) {
            event.preventDefault();
            return;
        }

        isSent = true;
        button.setAttribute("aria-disabled", "true");
        label.textContent = form.dataset.once;
    });

    // Bấm Back có thể khôi phục nguyên trang đang khóa.
    window.addEventListener("pageshow", event => {
        if (!event.persisted) return;
        isSent = false;
        button.removeAttribute("aria-disabled");
        label.innerHTML = original;
    });
});

// ── Thanh toán: đếm ngược thời gian giữ chỗ ──
(() => {
    const hold = document.getElementById("hold");
    if (!hold) return;

    const clock = document.getElementById("holdClock");
    const ring = document.getElementById("holdRing");
    const text = document.getElementById("holdText");
    const retry = document.getElementById("holdRetry");
    const methods = document.getElementById("payMethods");
    const payButton = document.getElementById("payButton");
    const payLabel = document.getElementById("payLabel");
    const holdSeconds = Number(hold.dataset.total);
    const endsAt = Date.now() + Number(hold.dataset.seconds) * 1000;
    const twoDigits = value => String(value).padStart(2, "0");

    function tick() {
        const left = Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
        clock.textContent = `${twoDigits(Math.floor(left / 60))}:${twoDigits(left % 60)}`;
        ring.style.setProperty("--left", String(left / holdSeconds * 100));
        if (left > 0) {
            if (left <= 120 && !hold.classList.contains("is-urgent")) {
                hold.classList.add("is-urgent");
                text.textContent = `Chỉ còn ${left > 60 ? "2 phút" : "1 phút"}. Chọn cách trả tiền ngay để không mất sân.`;
            }
            return;
        }

        clearInterval(timer);
        hold.classList.add("is-urgent");
        text.textContent = "Đã hết thời gian giữ chỗ nên đơn này không thanh toán được nữa.";
        const wasPaying = methods.contains(document.activeElement) || document.activeElement === payButton;
        retry.hidden = false;
        methods.disabled = true;
        payButton.disabled = true;
        document.querySelectorAll(".checkout-exits form").forEach(form => { form.hidden = true; });
        if (wasPaying) retry.focus();
    }

    // Trả tiền mặt thì chưa trả gì ở bước này: nút nói đúng việc sắp xảy ra.
    function describePayment() {
        const { short, label } = methods.querySelector(":checked").dataset;
        const more = document.createElement("span");
        more.className = "sch-continue-more";
        more.textContent = label.slice(short.length);
        payLabel.replaceChildren(short, more);
    }

    methods.addEventListener("change", describePayment);
    window.addEventListener("pageshow", describePayment);
    const timer = setInterval(tick, 1000);
    tick();
})();

// ── Vé: gửi lịch chơi cho bạn bè ──
document.getElementById("shareTicket")?.addEventListener("click", async event => {
    const { title, text, url } = event.currentTarget.dataset;
    const label = event.currentTarget.querySelector("span");
    if (navigator.share) {
        // Khách đóng bảng chia sẻ cũng báo lỗi, không cần nói gì thêm.
        await navigator.share({ title, text, url }).catch(() => {});
        return;
    }

    label.dataset.original ??= label.textContent;
    try {
        await navigator.clipboard.writeText(`${text} ${url}`);
        label.textContent = "Đã chép, dán để gửi";
    } catch {
        label.textContent = "Không chép được";
    }
    setTimeout(() => { label.textContent = label.dataset.original; }, 3000);
});

// ── Xem lại: áp dụng hoặc bỏ mã thì quay về đúng chỗ ô mã ──
(() => {
    const VOUCHER_KEY = "datSan:ma";
    const remember = () => sessionStorage.setItem(VOUCHER_KEY, "1");
    document.querySelectorAll("form[data-voucher]").forEach(form => form.addEventListener("submit", remember));
    document.querySelectorAll("a[data-voucher]").forEach(link => link.addEventListener("click", remember));

    const result = document.getElementById("voucherResult");
    if (!result || !sessionStorage.getItem(VOUCHER_KEY)) return;

    sessionStorage.removeItem(VOUCHER_KEY);
    const total = document.querySelector("[data-roll-from]")?.dataset;
    if (total && total.rollFrom !== total.rollTo) document.documentElement.classList.add("has-new-voucher");
    const target = document.getElementById("voucherError") ? document.getElementById("voucherCode") : result;
    target.focus({ preventScroll: true });
    target.scrollIntoView({ block: "center", behavior: "instant" });
})();

// ── Xem lại: giữ ghi chú khi trang tải lại để áp dụng mã giảm giá ──
(() => {
    const note = document.querySelector("[data-draft]");
    if (!note) return;

    if (!note.value) note.value = sessionStorage.getItem(note.dataset.draft) ?? "";
    note.addEventListener("input", () => sessionStorage.setItem(note.dataset.draft, note.value));
})();

let isPlaceRestored = false;

// ── Chọn ngày, đổi sân ──
(() => {
    const dateForm = document.getElementById("dateForm");
    if (!dateForm) return;

    const dateInput = document.getElementById("playDate");
    const dateButton = document.getElementById("dateButton");
    const dateStatus = document.getElementById("dateStatus");
    const form = document.getElementById("slotSelectionForm");
    const summary = document.getElementById("summary");
    const shownDate = dateInput.defaultValue;
    const PLACE_KEY = "datSan:viTri";
    let reloadTimer;
    let pendingLink;
    let editedByKeyboard = false;

    // Khóa lịch cũ ngay khi khách đổi ngày hoặc sân, để không gửi nhầm giờ của lịch trước.
    function setLoading(loading) {
        if (form) form.inert = loading;
        if (summary) summary.inert = loading;
        document.querySelector(".court-rows")?.classList.toggle("is-loading", loading);
        pendingLink?.classList.toggle("is-loading", loading);
        dateButton.classList.toggle("is-loading", loading && !pendingLink);
        dateStatus.classList.toggle("sr-only", loading);
        dateStatus.textContent = loading ? "Đang tải lịch…" : "";
    }

    function rememberPlace(focusId) {
        sessionStorage.setItem(PLACE_KEY, JSON.stringify({ path: location.pathname.split("/")[2], y: scrollY, focusId }));
    }

    function resetDate() {
        clearTimeout(reloadTimer);
        dateInput.value = shownDate;
        setLoading(false);
        pendingLink = undefined;
    }

    // Đổi ngày hay đổi sân tải lại trang: đưa khách về đúng chỗ đang xem.
    const place = JSON.parse(sessionStorage.getItem(PLACE_KEY) ?? "null");
    sessionStorage.removeItem(PLACE_KEY);
    if (place && place.path === location.pathname.split("/")[2]) {
        isPlaceRestored = true;
        scrollTo({ top: place.y, behavior: "instant" });
        document.getElementById(place.focusId)?.focus({ preventScroll: true });
    }

    document.querySelectorAll("[data-keep-hours]").forEach(link =>
        link.addEventListener("click", event => {
            if (event.ctrlKey || event.metaKey || event.shiftKey) return;
            pendingLink = link;
            rememberPlace(link.id);
            setLoading(true);
        }));

    // Nút "Ngày khác" mở lịch của trình duyệt. Trình duyệt cũ không có showPicker thì hiện ô nhập ngày.
    if ("showPicker" in HTMLInputElement.prototype) {
        dateForm.classList.add("has-picker");
        dateInput.tabIndex = -1;
        dateButton.addEventListener("click", event => {
            editedByKeyboard = event.detail === 0;
            dateInput.showPicker();
        });
    }

    dateInput.addEventListener("keydown", () => { editedByKeyboard = true; });
    dateInput.addEventListener("input", () => {
        clearTimeout(reloadTimer);
        if (dateInput.value === shownDate) {
            resetDate();
            return;
        }

        setLoading(true);
        if (!dateInput.validity.valid) {
            dateStatus.classList.remove("sr-only");
            dateStatus.textContent = `Chọn ngày từ hôm nay đến ${dateInput.max.split("-").reverse().join("/")}.`;
            return;
        }

        // Dùng phím thì ngày đổi từng phần nên chờ khách chọn xong.
        reloadTimer = setTimeout(() => dateForm.requestSubmit(), editedByKeyboard ? 900 : 0);
    });
    dateForm.addEventListener("submit", () => {
        clearTimeout(reloadTimer);
        rememberPlace(dateButton.id);
    });

    // Bấm Back có thể khôi phục nguyên trang đang khóa.
    window.addEventListener("pageshow", event => {
        if (event.persisted) resetDate();
    });

    // Danh sách sân dài hoặc dải ngày trên màn hình hẹp có thể cuộn: đưa mục đang xem vào tầm mắt.
    document.querySelectorAll(".sch-court-list, .sch-days").forEach(list => {
        const current = list.querySelector("[aria-current]");
        if (!current) return;
        list.scrollLeft = current.offsetLeft - list.offsetLeft - (list.clientWidth - current.clientWidth) / 2;
        list.scrollTop = current.offsetTop - list.offsetTop - 60;
    });
})();

// ── Chọn giờ ──
(() => {
    const form = document.getElementById("slotSelectionForm");
    if (!form) return;

    const { maxHours, peakSurcharge, requestedHours } = window.scheduleRules;
    const summary = document.getElementById("summary");
    const dateForm = document.getElementById("dateForm");
    const courtLinks = Array.from(document.querySelectorAll(".sch-court[data-free]"));
    const keepHoursLinks = document.querySelectorAll("[data-keep-hours]");
    const slots = Array.from(form.querySelectorAll(".slot"));
    const isTaken = slot => slot.getAttribute("aria-disabled") === "true";
    const freeSlots = slots.filter(slot => !isTaken(slot));
    const rangeText = document.getElementById("selectedRange");
    const durationText = document.getElementById("selectedDuration");
    const totalLabel = document.getElementById("totalLabel");
    const totalText = document.getElementById("selectedTotal");
    const totalHours = document.getElementById("totalHours");
    const peakLine = document.getElementById("peakLine");
    const peakTotal = document.getElementById("peakTotal");
    const message = document.getElementById("selectionMessage");
    const messageText = document.getElementById("selectionMessageText");
    const messageAction = document.getElementById("selectionMessageAction");
    const live = document.getElementById("selectionLive");
    const clearButton = document.getElementById("clearSelection");
    const empty = {
        range: rangeText.textContent,
        duration: durationText.textContent,
        label: totalLabel.textContent,
        total: totalText.textContent
    };
    const selected = new Set();
    // Giờ mang theo khi đổi ngày, đổi sân: giờ khách yêu cầu (kể cả giờ vừa kín) cho tới khi khách tự chọn lại.
    let carried = requestedHours;
    let messageTimer;
    let leaveTimer;
    let lastTotal = 0;
    let runAction;

    const hourOf = slot => Number(slot.dataset.hour);
    const selectedHours = () => Array.from(selected).sort((a, b) => a - b);
    const clock = hour => `${String(hour).padStart(2, "0")}:00`;
    const range = hours => `${clock(hours[0])} – ${clock(hours[hours.length - 1] + 1)}`;
    const span = (from, to) => Array.from({ length: to - from + 1 }, (_, index) => from + index);
    const number = new Intl.NumberFormat("vi-VN");
    const money = value => `${number.format(value)}₫`;
    const isFree = hour => freeSlots.some(slot => hourOf(slot) === hour);

    function hideMessage() {
        clearTimeout(messageTimer);
        clearTimeout(leaveTimer);
        message.classList.remove("is-shown", "is-leaving");
        messageText.textContent = "";
        messageAction.hidden = true;
    }

    // Thông báo tự ẩn để không che lưới giờ, trừ khi khách đang đọc hoặc đang đứng ở nút của nó.
    function scheduleHide() {
        clearTimeout(messageTimer);
        messageTimer = setTimeout(() => {
            if (message.matches(":hover, :focus-within")) {
                scheduleHide();
                return;
            }
            message.classList.add("is-leaving");
            leaveTimer = setTimeout(hideMessage, 160);
        }, 8000);
    }

    function showMessage(text, action) {
        hideMessage();
        messageText.textContent = text;
        messageAction.hidden = !action;
        messageAction.textContent = action?.label ?? "";
        runAction = action?.run;
        message.classList.add("is-shown");
        scheduleHide();
    }

    function setHiddenHours(target, hours) {
        target.querySelectorAll('input[name="selectedHours"]').forEach(input => input.remove());
        hours.forEach(hour => {
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = "selectedHours";
            input.value = String(hour);
            target.appendChild(input);
        });
    }

    function withHours(address, hours) {
        const url = new URL(address);
        url.searchParams.delete("selectedHours");
        hours.forEach(hour => url.searchParams.append("selectedHours", String(hour)));
        return url.href;
    }

    const courtTotal = ({ dataset }, hours) => hours.reduce((sum, hour) =>
        sum + Number(dataset.price) + (hour >= Number(dataset.peakStart) ? Number(dataset.peakSurcharge) : 0), 0);

    function showCourts(hours) {
        courtLinks.forEach(link => {
            const { free, label, priceLabel } = link.dataset;
            const freeHours = free.split(",").filter(Boolean).map(Number);
            const fits = hours.length > 0 && hours.every(hour => freeHours.includes(hour));
            const total = courtTotal(link, hours);

            link.querySelector(".sch-court-free").textContent = hours.length === 0 ? label
                : fits ? "Trống giờ này"
                : hours.some(hour => freeHours.includes(hour)) ? "Trống một phần" : "Kín giờ này";
            link.querySelector(".sch-court-price").textContent = fits ? money(total) : priceLabel;
            link.classList.toggle("is-match", fits);
            link.classList.toggle("is-taken", hours.length > 0 && !fits);
            link.querySelectorAll("[data-hour]").forEach(cell =>
                cell.classList.toggle("is-picked", selected.has(Number(cell.dataset.hour))));
        });
    }

    // Cả lưới giờ là một điểm dừng của phím Tab, phím mũi tên đi giữa các giờ, kể cả giờ đã kín.
    function setTabStop(target) {
        slots.forEach(slot => { slot.tabIndex = slot === target ? 0 : -1; });
    }

    function render(announce = true, change = { before: [] }) {
        const hours = selectedHours();
        const picked = slots.filter(slot => selected.has(hourOf(slot)));
        const total = picked.reduce((sum, slot) => sum + Number(slot.dataset.price), 0);
        const surcharge = picked.filter(slot => slot.dataset.peak === "true").length * peakSurcharge;
        const isFull = hours.length === maxHours;

        slots.forEach(slot => slot.setAttribute("aria-pressed", String(selected.has(hourOf(slot)))));
        form.classList.toggle("is-full", isFull);

        rangeText.textContent = hours.length ? range(hours) : empty.range;
        durationText.textContent = hours.length === 0 ? empty.duration
            : isFull ? `${hours.length} giờ chơi, đã đủ mức tối đa`
            : hours.length === 1 && isFree(hours[0] + 1) ? "1 giờ chơi, bấm thêm để chơi lâu hơn"
            : `${hours.length} giờ chơi`;
        totalLabel.textContent = hours.length ? "Tạm tính" : empty.label;
        totalHours.textContent = hours.length ? `${hours.length} giờ` : "";
        totalText.textContent = hours.length ? money(total) : empty.total;
        peakLine.hidden = surcharge === 0;
        peakTotal.textContent = money(surcharge);
        clearButton.hidden = hours.length === 0;
        summary.classList.toggle("has-selection", hours.length > 0);
        // Vạch sân trên tấm lịch hiện dần theo số giờ đã chọn.
        summary.style.setProperty("--drawn", String(isFull ? 1 : hours.length * .12));
        showCourts(carried);

        // Đổi sân, đổi ngày hay tải lại trang vẫn mang theo giờ đang chọn.
        keepHoursLinks.forEach(link => { link.href = withHours(link.href, carried); });
        setHiddenHours(dateForm, carried);
        // Link của ngày đang xem là địa chỉ chuẩn, kể cả khi lịch hiện ra từ trang Xem lại vì giờ vừa kín.
        history.replaceState(history.state, "", withHours(document.querySelector(".sch-day[aria-current]").href, carried));

        if (announce) {
            live.textContent = hours.length
                ? `Đã chọn ${range(hours)}, ${hours.length} giờ, tạm tính ${number.format(total)} đồng.`
                : "Chưa chọn giờ.";
            // motion.js nghe sự kiện này để cho bóng bay và tiền chạy.
            document.dispatchEvent(new CustomEvent("san:chon", { detail: { ...change, hours, total, lastTotal } }));
        }
        lastTotal = total;
    }

    function select(hours) {
        selected.clear();
        hours.forEach(hour => selected.add(hour));
        carried = hours;
    }

    function apply(hours, tapped) {
        const before = selectedHours();
        hideMessage();
        select(hours);
        render(true, { before, tapped });
    }

    function pick(hour, slot) {
        const hours = selectedHours();
        const first = hours[0];
        const last = hours[hours.length - 1];

        if (hours.length === 0) {
            apply([hour], slot);
        } else if (hour === first || hour === last) {
            apply(hours.filter(item => item !== hour));
        } else if (selected.has(hour)) {
            // Bỏ một giờ ở giữa sẽ làm đứt lượt chơi: giữ phần phía trước.
            apply(span(first, hour - 1));
            showMessage(`Đã bỏ ${range([hour, last])} để các giờ còn lại liền nhau.`,
                { label: "Hoàn tác", run: () => apply(hours) });
        } else {
            // Bấm giờ đầu rồi giờ cuối: lấy luôn các giờ ở giữa.
            const wanted = span(Math.min(first, hour), Math.max(last, hour));
            const isTooLong = wanted.length > maxHours;
            if (!isTooLong && wanted.every(isFree)) {
                apply(wanted, slot);
            } else if (hours.length === 1) {
                apply([hour], slot);
                showMessage(isTooLong
                    ? `Đã chuyển sang ${clock(hour)}. Mỗi lượt tối đa ${maxHours} giờ liền nhau.`
                    : `Đã chuyển sang ${clock(hour)} vì ở giữa có giờ đã kín.`,
                    { label: "Hoàn tác", run: () => apply(hours) });
            } else {
                // Khoảng đã chọn không bao giờ mất vì một lần bấm nhầm: khách tự quyết định có chọn lại hay không.
                showMessage(isTooLong
                    ? `Bạn vẫn đang chọn ${range(hours)}. Mỗi lượt tối đa ${maxHours} giờ liền nhau.`
                    : `Bạn vẫn đang chọn ${range(hours)}. Ở giữa có giờ đã kín.`,
                    { label: `Chọn lại từ ${clock(hour)}`, run: () => apply([hour]) });
                slot.classList.add("is-rejected");
                setTimeout(() => slot.classList.remove("is-rejected"), 400);
            }
        }
    }

    // Giờ đã kín: nói rõ và chỉ sang sân cùng cơ sở còn trống giờ đó.
    function explainTaken(slot) {
        const hour = hourOf(slot);
        if (slot.dataset.ownUrl) {
            showMessage(`${clock(hour)} đã nằm trong lịch của bạn.`,
                { label: "Xem đơn", run: () => { location.href = slot.dataset.ownUrl; } });
            return;
        }

        // Nhiều sân cùng trống thì gợi ý sân có giá gần sân đang xem nhất.
        const here = courtLinks.find(link => link.hasAttribute("aria-current"));
        const priceGap = (link, hours) => courtTotal(link, hours) - courtTotal(here, hours);
        const courtFreeAt = hours => courtLinks
            .filter(link => link !== here && hours.every(item => link.dataset.free.split(",").includes(String(item))))
            .sort((a, b) => Math.abs(priceGap(a, hours)) - Math.abs(priceGap(b, hours)))[0];
        // Đang chọn dở thì ưu tiên sân trống luôn cả khoảng, không thì chỉ cần trống giờ vừa bấm.
        const hours = selectedHours();
        const wanted = hours.length ? span(Math.min(hours[0], hour), Math.max(hours[hours.length - 1], hour)) : [hour];
        const fits = wanted.length <= maxHours && courtFreeAt(wanted);
        const link = fits || courtFreeAt([hour]);
        const target = fits ? wanted : [hour];
        if (!link) {
            showMessage(`${clock(hour)} đã có người đặt${courtLinks.length ? " ở mọi sân" : ""}. Chọn giờ khác hoặc ngày khác.`);
            return;
        }

        const gap = priceGap(link, target);
        const gapText = gap === 0 ? "cùng giá" : `${gap > 0 ? "đắt" : "rẻ"} hơn ${money(Math.abs(gap))}`;
        showMessage(`${clock(hour)} đã có người đặt. ${link.dataset.name} còn trống${target.length > 1 ? ` ${range(target)}` : ""}, ${gapText}.`, {
            label: `Sang ${link.dataset.name.replace(/\s*\(.*\)$/, "")}`,
            run: () => {
                link.href = withHours(link.href, target);
                link.click();
            }
        });
    }

    function neighbour(slot, key) {
        const index = slots.indexOf(slot);
        if (key === "ArrowLeft") return slots[index - 1];
        if (key === "ArrowRight") return slots[index + 1];

        // Lên/xuống: sang hàng kế tiếp, ô gần nhất theo chiều ngang.
        const from = slot.getBoundingClientRect();
        const direction = key === "ArrowDown" ? 1 : -1;
        return slots
            .map(target => {
                const box = target.getBoundingClientRect();
                return { target, dy: (box.top - from.top) * direction, dx: Math.abs(box.left - from.left) };
            })
            .filter(item => item.dy > 1)
            .sort((a, b) => a.dy - b.dy || a.dx - b.dx)[0]?.target;
    }

    slots.forEach(slot => {
        slot.addEventListener("click", () => isTaken(slot) ? explainTaken(slot) : pick(hourOf(slot), slot));
        slot.addEventListener("focus", () => setTabStop(slot));
        slot.addEventListener("keydown", event => {
            if (!event.key.startsWith("Arrow")) return;
            event.preventDefault();
            neighbour(slot, event.key)?.focus();
        });
    });

    function focusSlot(hour) {
        (freeSlots.find(slot => hourOf(slot) === hour) ?? freeSlots[0]).focus({ preventScroll: true });
    }

    messageAction.addEventListener("click", () => {
        runAction?.();
        if (!form.inert) focusSlot(selectedHours()[0]);
    });

    clearButton.addEventListener("click", () => {
        const [first] = selectedHours();
        apply([]);
        focusSlot(first);
    });

    form.addEventListener("submit", event => {
        if (selected.size === 0) {
            event.preventDefault();
            showMessage("Chọn ít nhất một giờ trống để tiếp tục.");
            freeSlots[0].focus();
            return;
        }

        setHiddenHours(form, selectedHours());
    });

    slots.filter(slot => slot.dataset.selected === "true").forEach(slot => selected.add(hourOf(slot)));
    setTabStop(slots.find(slot => selected.has(hourOf(slot))) ?? freeSlots[0]);
    render(false);

    // Mở lịch với giờ mang theo: cuộn tới giờ đó, trừ khi vừa khôi phục chỗ đang xem hoặc có thông báo cần đọc trước.
    const firstPicked = slots.find(slot => selected.has(hourOf(slot)));
    const isFreshVisit = performance.getEntriesByType("navigation")[0]?.type === "navigate";
    if (firstPicked && isFreshVisit && !isPlaceRestored && !document.querySelector(".sch-notice, .flash-stack")
        && firstPicked.getBoundingClientRect().bottom > innerHeight - 110) {
        firstPicked.scrollIntoView({ block: "center", behavior: "instant" });
    }
})();
