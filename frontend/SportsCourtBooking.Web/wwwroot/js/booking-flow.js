// Ba trang của luồng đặt sân: cơ sở (CourtDetails), chọn giờ (Schedule), xem lại (Review).

// ── Xem lại: giữ ghi chú khi trang tải lại để áp dụng mã giảm giá ──
(() => {
    const note = document.querySelector("[data-draft]");
    if (!note) return;

    if (!note.value) note.value = sessionStorage.getItem(note.dataset.draft) ?? "";
    note.addEventListener("input", () => sessionStorage.setItem(note.dataset.draft, note.value));
})();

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
            dateStatus.textContent = "Chọn ngày chơi từ hôm nay trở đi.";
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

    // Trên điện thoại các sân nằm trên một hàng cuộn ngang: đưa sân đang xem vào tầm mắt.
    const courtList = document.querySelector(".sch-court-list");
    const currentCourt = courtList?.querySelector("[aria-current]");
    if (currentCourt) {
        courtList.scrollLeft = currentCourt.offsetLeft - courtList.offsetLeft - 14;
        courtList.scrollTop = currentCourt.offsetTop - courtList.offsetTop - 60;
    }
})();

// ── Chọn giờ ──
(() => {
    const form = document.getElementById("slotSelectionForm");
    if (!form) return;

    const { maxHours, peakSurcharge } = window.scheduleRules;
    const summary = document.getElementById("summary");
    const dateForm = document.getElementById("dateForm");
    const courtLinks = Array.from(document.querySelectorAll(".sch-court[data-free]"));
    const keepHoursLinks = document.querySelectorAll("[data-keep-hours]");
    const slots = Array.from(form.querySelectorAll(".slot"));
    const freeSlots = slots.filter(slot => !slot.disabled);
    const rangeText = document.getElementById("selectedRange");
    const durationText = document.getElementById("selectedDuration");
    const totalLabel = document.getElementById("totalLabel");
    const totalText = document.getElementById("selectedTotal");
    const peakLine = document.getElementById("peakLine");
    const peakTotal = document.getElementById("peakTotal");
    const message = document.getElementById("selectionMessage");
    const live = document.getElementById("selectionLive");
    const clearButton = document.getElementById("clearSelection");
    const empty = {
        range: rangeText.textContent,
        duration: durationText.textContent,
        label: totalLabel.textContent,
        total: totalText.textContent
    };
    const selected = new Set();

    const hourOf = slot => Number(slot.dataset.hour);
    const selectedHours = () => Array.from(selected).sort((a, b) => a - b);
    const clock = hour => `${String(hour).padStart(2, "0")}:00`;
    const range = hours => `${clock(hours[0])} – ${clock(hours[hours.length - 1] + 1)}`;
    const span = (from, to) => Array.from({ length: to - from + 1 }, (_, index) => from + index);
    const number = new Intl.NumberFormat("vi-VN");
    const money = value => `${number.format(value)}₫`;
    const isFree = hour => freeSlots.some(slot => hourOf(slot) === hour);

    function setHiddenHours(target) {
        target.querySelectorAll('input[name="selectedHours"]').forEach(input => input.remove());
        selectedHours().forEach(hour => {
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

    function showCourts(hours) {
        courtLinks.forEach(link => {
            const { free, label, priceLabel, price, peakStart, peakSurcharge: surcharge } = link.dataset;
            const freeHours = free.split(",").filter(Boolean).map(Number);
            const fits = hours.length > 0 && hours.every(hour => freeHours.includes(hour));
            const total = hours.reduce((sum, hour) =>
                sum + Number(price) + (hour >= Number(peakStart) ? Number(surcharge) : 0), 0);

            link.querySelector(".sch-court-free").textContent = hours.length === 0 ? label
                : `${fits ? "Trống" : "Kín"} ${range(hours)}`;
            link.querySelector(".sch-court-price").textContent = fits ? money(total) : priceLabel;
            link.classList.toggle("is-match", fits);
            link.classList.toggle("is-taken", hours.length > 0 && !fits);
            link.querySelectorAll("[data-hour]").forEach(cell =>
                cell.classList.toggle("is-picked", selected.has(Number(cell.dataset.hour))));
        });
    }

    // Cả lưới giờ là một điểm dừng của phím Tab, phím mũi tên đi giữa các giờ trống.
    function setTabStop(target) {
        freeSlots.forEach(slot => { slot.tabIndex = slot === target ? 0 : -1; });
    }

    function render(announce = true) {
        const hours = selectedHours();
        const picked = slots.filter(slot => selected.has(hourOf(slot)));
        const total = picked.reduce((sum, slot) => sum + Number(slot.dataset.price), 0);
        const surcharge = picked.filter(slot => slot.dataset.peak === "true").length * peakSurcharge;
        const isFull = hours.length === maxHours;

        slots.forEach(slot => slot.setAttribute("aria-pressed", String(selected.has(hourOf(slot)))));
        form.classList.toggle("is-full", isFull);

        rangeText.textContent = hours.length ? range(hours) : empty.range;
        durationText.textContent = hours.length === 0 ? empty.duration
            : `${hours.length} giờ chơi${isFull ? ", đã đủ mức tối đa" : ""}`;
        totalLabel.textContent = hours.length ? "Tạm tính" : empty.label;
        totalText.textContent = hours.length ? money(total) : empty.total;
        peakLine.hidden = surcharge === 0;
        peakTotal.textContent = money(surcharge);
        clearButton.hidden = hours.length === 0;
        summary.classList.toggle("has-selection", hours.length > 0);
        showCourts(hours);

        // Đổi sân, đổi ngày hay tải lại trang vẫn mang theo giờ đang chọn.
        keepHoursLinks.forEach(link => { link.href = withHours(link.href, hours); });
        setHiddenHours(dateForm);
        // Link của ngày đang xem là địa chỉ chuẩn, kể cả khi lịch hiện ra từ trang Xem lại vì giờ vừa kín.
        history.replaceState(history.state, "", withHours(document.querySelector(".sch-day[aria-current]").href, hours));

        if (announce) {
            live.textContent = hours.length
                ? `Đã chọn ${range(hours)}, ${hours.length} giờ, tạm tính ${number.format(total)} đồng.`
                : "Chưa chọn giờ.";
        }
    }

    function select(hours) {
        selected.clear();
        hours.forEach(hour => selected.add(hour));
    }

    function pick(hour, slot) {
        const hours = selectedHours();
        const first = hours[0];
        const last = hours[hours.length - 1];
        message.textContent = "";

        if (hours.length === 0) {
            select([hour]);
        } else if (selected.has(hour)) {
            if (hour === first || hour === last) {
                selected.delete(hour);
            } else {
                // Bỏ một giờ ở giữa sẽ làm đứt lượt chơi: giữ phần phía trước.
                select(span(first, hour - 1));
                message.textContent = `Đã bỏ ${range([hour, last])} để các giờ còn lại liền nhau.`;
            }
        } else {
            // Bấm giờ đầu rồi giờ cuối: lấy luôn các giờ ở giữa.
            const wanted = span(Math.min(first, hour), Math.max(last, hour));
            const isAdjacent = hour === first - 1 || hour === last + 1;

            if (wanted.length <= maxHours && wanted.every(isFree)) {
                select(wanted);
            } else if (isAdjacent) {
                message.textContent = `Mỗi lượt đặt tối đa ${maxHours} giờ liền nhau.`;
                slot.classList.add("is-rejected");
                setTimeout(() => slot.classList.remove("is-rejected"), 400);
                return;
            } else {
                select([hour]);
                message.textContent = wanted.length > maxHours
                    ? `Đã chuyển sang ${clock(hour)}. Mỗi lượt đặt tối đa ${maxHours} giờ liền nhau.`
                    : `Đã chuyển sang ${clock(hour)} vì ở giữa có giờ không còn trống.`;
            }
        }

        render();
    }

    function neighbour(slot, key) {
        const index = freeSlots.indexOf(slot);
        if (key === "ArrowLeft") return freeSlots[index - 1];
        if (key === "ArrowRight") return freeSlots[index + 1];

        // Lên/xuống: sang hàng kế tiếp, ô gần nhất theo chiều ngang.
        const from = slot.getBoundingClientRect();
        const direction = key === "ArrowDown" ? 1 : -1;
        return freeSlots
            .map(target => {
                const box = target.getBoundingClientRect();
                return { target, dy: (box.top - from.top) * direction, dx: Math.abs(box.left - from.left) };
            })
            .filter(item => item.dy > 1)
            .sort((a, b) => a.dy - b.dy || a.dx - b.dx)[0]?.target;
    }

    freeSlots.forEach(slot => {
        slot.addEventListener("click", () => pick(hourOf(slot), slot));
        slot.addEventListener("focus", () => setTabStop(slot));
        slot.addEventListener("keydown", event => {
            if (!event.key.startsWith("Arrow")) return;
            event.preventDefault();
            neighbour(slot, event.key)?.focus();
        });
    });

    clearButton.addEventListener("click", () => {
        selected.clear();
        message.textContent = "";
        render();
        freeSlots[0].focus();
    });

    form.addEventListener("submit", event => {
        if (selected.size === 0) {
            event.preventDefault();
            message.textContent = "Chọn ít nhất một giờ trống để tiếp tục.";
            freeSlots[0].focus();
            return;
        }

        setHiddenHours(form);
    });

    select(slots.filter(slot => slot.dataset.selected === "true").map(hourOf));
    setTabStop(slots.find(slot => selected.has(hourOf(slot))) ?? freeSlots[0]);
    render(false);
})();
