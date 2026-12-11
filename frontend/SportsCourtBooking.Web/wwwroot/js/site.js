// Chuyển động và tương tác cho giao diện khách hàng (_Layout).
(function () {
    const root = document.documentElement;
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // ── Sidebar: thu gọn trên máy tính, trượt ra trên điện thoại ──
    const collapseBtn = document.getElementById('appCollapseBtn');
    const menuBtn = document.getElementById('appMenuBtn');
    const scrim = document.getElementById('appScrim');

    function labelCollapse() {
        const label = root.classList.contains('sidebar-mini') ? 'Mở rộng menu' : 'Thu gọn menu';
        collapseBtn?.setAttribute('aria-label', label);
        collapseBtn?.setAttribute('title', label);
    }
    labelCollapse();
    collapseBtn?.addEventListener('click', () => {
        const mini = root.classList.toggle('sidebar-mini');
        labelCollapse();
        localStorage.setItem('sanNha_sidebar_mini', mini ? '1' : '0');
    });

    function setMenu(open) {
        root.classList.toggle('sidebar-open', open);
        menuBtn?.setAttribute('aria-expanded', String(open));
    }
    menuBtn?.addEventListener('click', () => setMenu(!root.classList.contains('sidebar-open')));
    scrim?.addEventListener('click', () => setMenu(false));

    const searchInput = document.getElementById('appSearchInput');
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') setMenu(false);
        if (searchInput && (event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
            event.preventDefault();
            root.classList.remove('sidebar-mini');
            labelCollapse();
            setMenu(true);
            // Chờ sidebar hiện ra rồi mới đặt con trỏ được.
            setTimeout(() => searchInput.focus(), 50);
        }
    });

    // ── Việc không lấy lại được thì hỏi trước khi gửi ──
    document.addEventListener('submit', event => {
        const question = event.target.dataset.confirm;
        if (question && !window.confirm(question)) event.preventDefault();
    });

    // ── Hiện dần các khối khi cuộn tới ──
    const reveals = document.querySelectorAll('.reveal');
    if (reduceMotion || !('IntersectionObserver' in window)) {
        reveals.forEach(el => el.classList.add('is-visible'));
    } else {
        const observer = new IntersectionObserver(entries => {
            entries.filter(entry => entry.isIntersecting).forEach((entry, index) => {
                const el = entry.target;
                el.style.transitionDelay = `${index * 80}ms`;
                el.classList.add('is-visible');
                observer.unobserve(el);
                // Bỏ độ trễ sau khi hiện xong để hiệu ứng hover phản hồi ngay.
                setTimeout(() => { el.style.transitionDelay = ''; }, 700 + index * 80);
            });
        }, { threshold: 0.08 });
        reveals.forEach(el => observer.observe(el));
    }

    // ── Số chạy từ 0 đến giá trị thật ──
    if (!reduceMotion) {
        const format = new Intl.NumberFormat('vi-VN');
        document.querySelectorAll('[data-count]').forEach(el => {
            const target = Number(el.dataset.count);
            if (!target) return;
            const finalText = el.textContent;
            const duration = 1100;
            let start;
            function frame(now) {
                start ??= now;
                const progress = Math.min((now - start) / duration, 1);
                el.textContent = format.format(Math.round(target * (1 - Math.pow(1 - progress, 3))));
                if (progress < 1) requestAnimationFrame(frame);
                else el.textContent = finalText;
            }
            requestAnimationFrame(frame);
        });
    }

    // ── Thẻ hero nghiêng nhẹ theo con trỏ ──
    if (!reduceMotion && window.matchMedia('(hover: hover)').matches) {
        document.querySelectorAll('[data-tilt]').forEach(card => {
            card.addEventListener('pointermove', event => {
                const box = card.getBoundingClientRect();
                const x = (event.clientX - box.left) / box.width;
                const y = (event.clientY - box.top) / box.height;
                card.style.setProperty('--rx', `${(0.5 - y) * 3}deg`);
                card.style.setProperty('--ry', `${(x - 0.5) * 3}deg`);
                card.style.setProperty('--mx', `${x * 100}%`);
                card.style.setProperty('--my', `${y * 100}%`);
            });
            card.addEventListener('pointerleave', () => {
                card.style.setProperty('--rx', '0deg');
                card.style.setProperty('--ry', '0deg');
            });
        });
    }

    // ── Gợn sóng khi bấm nút ──
    if (!reduceMotion) {
        document.addEventListener('pointerdown', event => {
            const button = event.target.closest('.button, .pill-btn');
            if (!button || button.disabled) return;
            const box = button.getBoundingClientRect();
            const ripple = document.createElement('span');
            ripple.className = 'ripple';
            ripple.style.left = `${event.clientX - box.left}px`;
            ripple.style.top = `${event.clientY - box.top}px`;
            button.appendChild(ripple);
            ripple.addEventListener('animationend', () => ripple.remove());
        });
    }
})();
