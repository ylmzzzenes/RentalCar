(function () {
    const STORAGE_KEY = "carsales_compare_cart";
    const MAX = 4;

    function read() {
        try {
            const raw = localStorage.getItem(STORAGE_KEY);
            const parsed = raw ? JSON.parse(raw) : [];
            return Array.isArray(parsed) ? parsed.filter(id => Number.isInteger(id) && id > 0).slice(0, MAX) : [];
        } catch {
            return [];
        }
    }

    function write(ids) {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(ids.slice(0, MAX)));
        updateBadge();
        document.dispatchEvent(new CustomEvent("comparecart:changed", { detail: { ids: read() } }));
    }

    function updateBadge() {
        const count = read().length;
        document.querySelectorAll("[data-compare-badge]").forEach(el => {
            el.textContent = "Karşılaştır (" + count + ")";
            el.classList.toggle("d-none", count === 0);
        });
        document.querySelectorAll("[data-compare-toggle]").forEach(btn => {
            const id = parseInt(btn.getAttribute("data-car-id") || "0", 10);
            const inCart = read().includes(id);
            btn.textContent = inCart ? "Karşılaştırmadan çıkar" : "Karşılaştırmaya ekle";
            btn.classList.toggle("btn-warning", inCart);
            btn.classList.toggle("btn-outline-warning", !inCart);
        });
    }

    function add(id) {
        const n = parseInt(id, 10);
        if (!n) return { ok: false, message: "Geçersiz araç." };
        const ids = read();
        if (ids.includes(n)) return { ok: true, message: "Zaten sepette." };
        if (ids.length >= MAX) return { ok: false, message: "En fazla 4 araç karşılaştırabilirsiniz." };
        ids.push(n);
        write(ids);
        return { ok: true, message: "Karşılaştırma sepetine eklendi." };
    }

    function remove(id) {
        const n = parseInt(id, 10);
        write(read().filter(x => x !== n));
        return { ok: true };
    }

    function toggle(id) {
        const n = parseInt(id, 10);
        return read().includes(n) ? remove(n) : add(n);
    }

    document.addEventListener("click", function (e) {
        const btn = e.target.closest("[data-compare-toggle]");
        if (!btn) return;
        e.preventDefault();
        const id = btn.getAttribute("data-car-id");
        const result = toggle(id);
        if (!result.ok && result.message) alert(result.message);
    });

    window.CarCompareCart = {
        getIds: read,
        add: add,
        remove: remove,
        toggle: toggle,
        updateBadge: updateBadge,
        max: MAX
    };

    updateBadge();
})();
