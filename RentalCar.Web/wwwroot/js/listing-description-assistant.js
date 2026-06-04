(function () {
    const form = document.getElementById("createCarForm");
    const textarea = document.getElementById("listingDescription");
    const preview = document.getElementById("descriptionAiPreview");
    const improvedField = document.getElementById("descriptionAiImproved");
    if (!form || !textarea) return;

    const token = form.querySelector('input[name="__RequestVerificationToken"]')?.value;

    function toneFromButton(btn) {
        const t = btn.getAttribute("data-tone") || "Professional";
        return t;
    }

    async function improve(tone) {
        const body = {
            originalDescription: textarea.value || "",
            brand: document.getElementById("CatalogBrand")?.value,
            model: document.getElementById("Model")?.value,
            year: parseInt(document.getElementById("ModelYear")?.value || "0", 10) || null,
            mileage: parseInt(document.getElementById("OdometerKm")?.value || "0", 10) || null,
            fuelType: document.getElementById("FuelType")?.selectedOptions?.[0]?.text,
            transmission: document.getElementById("Transmission")?.selectedOptions?.[0]?.text,
            damageInfo: document.getElementById("HasAccidentRecord")?.value === "1" ? "Var" : document.getElementById("HasAccidentRecord")?.value === "0" ? "Yok" : null,
            paintChangedInfo: document.getElementById("BodyWorkNotes")?.value,
            serviceHistory: document.getElementById("HasServiceHistory")?.value === "1" ? "Var" : document.getElementById("HasServiceHistory")?.value === "0" ? "Yok" : null,
            city: document.getElementById("City")?.value,
            tone: tone
        };

        const res = await fetch("/CarManagement/ImproveDescription", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token || ""
            },
            body: JSON.stringify(body)
        });
        const data = await res.json();
        if (!res.ok || !data.success) {
            alert(data?.warning || data?.message || "Açıklama iyileştirilemedi.");
            return;
        }
        if (preview) preview.classList.remove("d-none");
        if (improvedField) improvedField.textContent = data.improvedDescription || "";
    }

    document.querySelectorAll("[data-desc-improve]").forEach(btn => {
        btn.addEventListener("click", function () {
            btn.disabled = true;
            improve(toneFromButton(btn)).finally(() => { btn.disabled = false; });
        });
    });

    document.getElementById("descriptionAiApply")?.addEventListener("click", function () {
        if (improvedField?.textContent) textarea.value = improvedField.textContent;
    });
})();
