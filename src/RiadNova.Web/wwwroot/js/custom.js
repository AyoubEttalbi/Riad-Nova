document.addEventListener("DOMContentLoaded", function () {
    const toggle = document.querySelector(".mobile-nav-toggle button");
    const menu = document.getElementById("mobileNav");
    const backdrop = document.querySelector(".mobile-nav-backdrop");
    if (!toggle || !menu) return;

    function close() {
        menu.classList.remove("open");
        if (backdrop) backdrop.classList.remove("show");
        toggle.setAttribute("aria-expanded", "false");
        toggle.innerHTML = "&#9776; Menu";
    }

    toggle.addEventListener("click", function () {
        const open = menu.classList.toggle("open");
        if (backdrop) backdrop.classList.toggle("show", open);
        toggle.setAttribute("aria-expanded", String(open));
        toggle.innerHTML = open ? "&#10005; Close" : "&#9776; Menu";
    });

    if (backdrop) backdrop.addEventListener("click", close);
    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && menu.classList.contains("open")) close();
    });
});

document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("form[data-live-search]").forEach(function (form) {
        const target = document.querySelector(form.dataset.liveSearch);
        if (!target) return;
        const delay = parseInt(form.dataset.liveDelay || "450", 10);
        let timer = null;
        let controller = null;
        let lastQuery = new URLSearchParams(new FormData(form)).toString();

        function run() {
            const query = new URLSearchParams(new FormData(form)).toString();
            if (query === lastQuery) return;
            lastQuery = query;
            if (controller) controller.abort();
            controller = new AbortController();
            const url = (form.getAttribute("action") || window.location.pathname) + "?" + query;
            target.classList.add("is-loading");
            fetch(url, { signal: controller.signal, headers: { "X-Requested-With": "fetch" } })
                .then(function (response) { return response.text(); })
                .then(function (html) {
                    const doc = new DOMParser().parseFromString(html, "text/html");
                    const fresh = doc.querySelector(form.dataset.liveSearch);
                    if (fresh) target.innerHTML = fresh.innerHTML;
                    window.history.replaceState(null, "", url);
                })
                .catch(function (error) { if (error.name !== "AbortError") form.submit(); })
                .finally(function () { target.classList.remove("is-loading"); });
        }

        function schedule() {
            clearTimeout(timer);
            timer = setTimeout(run, delay);
        }

        form.addEventListener("input", schedule);
        form.addEventListener("change", schedule);
        if (window.jQuery) window.jQuery(form).on("change", "select", schedule);
        form.addEventListener("submit", function (event) {
            event.preventDefault();
            clearTimeout(timer);
            lastQuery = null;
            run();
        });
    });
});
