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
