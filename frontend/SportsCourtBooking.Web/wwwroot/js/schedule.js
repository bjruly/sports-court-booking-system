// Trang chọn giờ chơi (Views/Home/Schedule.cshtml).
(() => {
    const { maxHours, peakSurcharge } = window.scheduleRules;
    const form = document.getElementById("slotSelectionForm");
    const summary = document.getElementById("summary");
    const dateForm = document.getElementById("dateForm");
    const dateInput = document.getElementById("playDate");
    const dateStatus = document.getElementById("dateStatus");
    const courtLinks = Array.from(document.querySelectorAll(".sch-court[data-free]"));
    const keepHoursLinks = document.querySelectorAll("[data-keep-hours]");
    const shownDate = dateInput.defaultValue;
    const selected = new Set();

    const selectedHours = () => Array.from(selected).sort((a, b) => a - b);
    const clock = hour => `${String(hour).padStart(2, "0")}:00`;
    const range = hours => `${clock(hours[0])} – ${clock(hours[hours.length - 1] + 1)}`;
    const money = new Intl.NumberFormat("vi-VN");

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

    // ── Đổi ngày: khóa lịch cũ ngay rồi tải lịch mới, để không gửi nhầm giờ của ngày trước ──
    let reloadTimer;
    let editedByKeyboard = false;

    function lockSchedule(locked) {
        if (form) form.inert = locked;
        if (summary) summary.inert = locked;
    }

    function resetDate() {
        clearTimeout(reloadTimer);
        dateInput.value = shownDate;
        dateStatus.textContent = "";
        lockSchedule(false);
    }

    dateInput.addEventListener("keydown", () => { editedByKeyboard = true; });
    dateInput.addEventListener("pointerdown", () => { editedByKeyboard = false; });
    dateInput.addEventListener("input", () => {
        clearTimeout(reloadTimer);
        if (dateInput.value === shownDate) {
            resetDate();
            return;
        }

        lockSchedule(true);
        if (!dateInput.validity.valid) {
            dateStatus.textContent = "Chọn ngày chơi từ hôm nay trở đi.";
            return;
        }

        dateStatus.textContent = "Đang tải lịch ngày mới…";
        // Gõ phím thay đổi từng phần ngày/tháng/năm nên chờ khách gõ xong.
        reloadTimer = setTimeout(() => dateForm.requestSubmit(), editedByKeyboard ? 900 : 0);
    });
    dateForm.addEventListener("submit", () => {
        clearTimeout(reloadTimer);
        setHiddenHours(dateForm);
    });
    // Bấm Back có thể khôi phục nguyên trang đang khóa.
    window.addEventListener("pageshow", event => {
        if (event.persisted) resetDate();
    });

    if (!form) return;

    // ── Chọn giờ ──
    const slots = Array.from(form.querySelectorAll(".slot"));
    const rangeText = document.getElementById("selectedRange");
    const durationText = document.getElementById("selectedDuration");
    const totalText = document.getElementById("selectedTotal");
    const peakLine = document.getElementById("peakLine");
    const peakTotal = document.getElementById("peakTotal");
    const message = document.getElementById("selectionMessage");
    const live = document.getElementById("selectionLive");
    const clearButton = document.getElementById("clearSelection");
    const emptyRange = rangeText.textContent;
    const emptyDuration = durationText.textContent;

    function showCourts(hours) {
        courtLinks.forEach(link => {
            const free = link.dataset.free.split(",").filter(Boolean).map(Number);
            const isFree = hours.every(hour => free.includes(hour));
            link.querySelector(".sch-court-status").textContent = hours.length === 0
                ? link.dataset.label
                : `${isFree ? "Trống" : "Kín"} ${range(hours)}`;
            link.classList.toggle("is-match", hours.length > 0 && isFree);
            link.classList.toggle("is-taken", hours.length > 0 && !isFree);
            link.querySelectorAll("[data-hour]").forEach(cell =>
                cell.classList.toggle("is-picked", selected.has(Number(cell.dataset.hour))));
        });
    }

    function render(announce = true) {
        const hours = selectedHours();
        const picked = slots.filter(slot => selected.has(Number(slot.dataset.hour)));
        const total = picked.reduce((sum, slot) => sum + Number(slot.dataset.price), 0);
        const surcharge = picked.filter(slot => slot.dataset.peak === "true").length * peakSurcharge;

        slots.forEach(slot =>
            slot.setAttribute("aria-pressed", String(selected.has(Number(slot.dataset.hour)))));

        rangeText.textContent = hours.length ? range(hours) : emptyRange;
        durationText.textContent = hours.length ? `${hours.length} giờ chơi` : emptyDuration;
        totalText.textContent = `${money.format(total)}₫`;
        peakLine.hidden = surcharge === 0;
        peakTotal.textContent = `${money.format(surcharge)}₫`;
        clearButton.hidden = hours.length === 0;
        summary.classList.toggle("has-selection", hours.length > 0);
        showCourts(hours);

        // Đổi sân hoặc đổi ngày vẫn mang theo giờ đang chọn.
        keepHoursLinks.forEach(link => {
            const url = new URL(link.href);
            url.searchParams.delete("selectedHours");
            hours.forEach(hour => url.searchParams.append("selectedHours", String(hour)));
            link.href = url.href;
        });

        if (announce) {
            live.textContent = hours.length
                ? `Đã chọn ${range(hours)}, ${hours.length} giờ, tạm tính ${money.format(total)} đồng.`
                : "Chưa chọn giờ.";
        }
    }

    function toggle(hour, slot) {
        const hours = selectedHours();
        const first = hours[0];
        const last = hours[hours.length - 1];
        message.textContent = "";

        if (selected.has(hour)) {
            if (hour === first || hour === last) {
                selected.delete(hour);
            } else {
                // Bỏ một giờ ở giữa sẽ làm đứt lượt chơi: giữ phần phía trước.
                hours.filter(item => item >= hour).forEach(item => selected.delete(item));
                message.textContent = `Đã bỏ ${range([hour, last])} để các giờ còn lại liền nhau.`;
            }
        } else if (hours.length === 0) {
            selected.add(hour);
        } else if (hour === first - 1 || hour === last + 1) {
            if (hours.length === maxHours) {
                message.textContent = `Mỗi lượt đặt tối đa ${maxHours} giờ liền nhau.`;
                slot.classList.add("is-rejected");
                setTimeout(() => slot.classList.remove("is-rejected"), 400);
                return;
            }
            selected.add(hour);
        } else {
            selected.clear();
            selected.add(hour);
            message.textContent = `Đã chuyển sang ${clock(hour)}. Một lượt đặt gồm các giờ liền nhau.`;
        }

        render();
    }

    slots.forEach(slot =>
        slot.addEventListener("click", () => toggle(Number(slot.dataset.hour), slot)));

    clearButton.addEventListener("click", () => {
        selected.clear();
        message.textContent = "";
        render();
        slots.find(slot => !slot.disabled).focus();
    });

    form.addEventListener("submit", event => {
        if (selected.size === 0) {
            event.preventDefault();
            message.textContent = "Chọn ít nhất một giờ trống để tiếp tục.";
            slots.find(slot => !slot.disabled).focus();
            return;
        }

        setHiddenHours(form);
    });

    slots
        .filter(slot => slot.dataset.selected === "true")
        .forEach(slot => selected.add(Number(slot.dataset.hour)));
    render(false);
})();
