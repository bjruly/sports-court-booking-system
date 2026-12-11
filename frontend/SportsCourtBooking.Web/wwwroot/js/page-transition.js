// Chuyển trang mượt: chọn kiểu chuyển động theo trang đi và trang đến. Hình ảnh của từng kiểu nằm ở motion.css.
// Trình duyệt chưa hỗ trợ, hoặc máy bật giảm chuyển động, thì trang đổi ngay như bình thường.
(() => {
    const root = document.documentElement;
    const ART = "court-art";

    // Độ sâu của trang trong luồng đặt sân: đi sâu hơn thì trượt sang trái, quay ra thì trượt sang phải.
    const DEPTH = ["/home/courtdetails", "/home/schedule", "/home/review", "/booking/checkout", "/booking/details"];
    const depthOf = url => DEPTH.findIndex(path => url.pathname.toLowerCase().startsWith(path)) + 1;
    const courtOf = url => url.pathname.split("/")[3] ?? url.searchParams.get("id");
    const isHome = url => ["/", "/home", "/home/index"].includes(url.pathname.toLowerCase());

    function kindOf(from, to) {
        // Trang ngoài luồng (đăng nhập, lịch của tôi...) không có chiều trước sau.
        if ([from, to].some(url => !isHome(url) && depthOf(url) === 0)) return "swap";

        const gap = depthOf(to) - depthOf(from);
        if (gap !== 0) return gap > 0 ? "forward" : "back";
        if (depthOf(to) !== 1 && depthOf(to) !== 2) return "swap";
        if (courtOf(from) !== courtOf(to)) return "court";

        const days = [from, to].map(url => url.searchParams.get("date") ?? "");
        return days[0] === days[1] ? "swap" : days[0] < days[1] ? "day-next" : "day-prev";
    }

    // Hình sân trên thẻ vừa bấm nở thành hình sân trên trang cơ sở, và thu về đúng thẻ khi quay lại.
    function cardArt(courtUrl) {
        const id = courtOf(courtUrl);
        return [...document.querySelectorAll(".court-card-link")]
            .find(link => courtOf(new URL(link.href)) === id)?.querySelector(".court-visual");
    }

    function nameCard(art, transition) {
        if (!art) return;
        art.style.viewTransitionName = ART;
        transition.finished.finally(() => { art.style.viewTransitionName = ""; });
    }

    window.addEventListener("pageswap", event => {
        if (!event.viewTransition || !event.activation?.entry) return;
        const to = new URL(event.activation.entry.url);
        if (isHome(new URL(location.href)) && depthOf(to) === 1) nameCard(cardArt(to), event.viewTransition);
    });

    window.addEventListener("pagereveal", event => {
        if (!event.viewTransition) return;
        root.classList.add("is-arriving");

        // Khối đang nằm trong màn hình hiện sẵn, để không hiện dần hai lần.
        document.querySelectorAll(".reveal").forEach(block => {
            if (block.getBoundingClientRect().top < innerHeight) block.classList.add("is-visible", "is-settled");
        });

        const fromUrl = window.navigation?.activation?.from?.url;
        if (!fromUrl) return;
        const from = new URL(fromUrl);
        const to = new URL(location.href);
        event.viewTransition.types?.add(kindOf(from, to));
        if (isHome(to) && depthOf(from) === 1) nameCard(cardArt(from), event.viewTransition);
    });
})();
