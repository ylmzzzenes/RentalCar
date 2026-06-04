(function () {
    const widget = document.getElementById("ai-chat-widget");
    if (!widget) return;

    const panel = document.getElementById("ai-chat-panel");
    const toggle = document.getElementById("ai-chat-toggle");
    const close = document.getElementById("ai-chat-close");
    const form = document.getElementById("ai-chat-form");
    const input = document.getElementById("ai-chat-input");
    const chatBody = document.getElementById("ai-chat-body");
    const messages = document.getElementById("ai-chat-messages");
    const cards = document.getElementById("ai-chat-cars");
    const applyFilters = document.getElementById("ai-apply-filters");
    const tokenInput = form ? form.querySelector('input[name="__RequestVerificationToken"]') : null;

    let latestFilters = null;
    let loadingBubble = null;

    function setPanelOpen(isOpen) {
        if (!panel) return;
        panel.classList.toggle("d-none", !isOpen);
        panel.setAttribute("aria-hidden", isOpen ? "false" : "true");
        if (isOpen) {
            input?.focus();
        }
    }

    function isPanelOpen() {
        return panel && !panel.classList.contains("d-none");
    }

    toggle?.addEventListener("click", function () {
        setPanelOpen(!isPanelOpen());
    });

    close?.addEventListener("click", function () {
        setPanelOpen(false);
    });

    document.addEventListener("keydown", function (event) {
        if (event.key === "Escape" && isPanelOpen()) {
            setPanelOpen(false);
        }
    });

    chatBody?.addEventListener("wheel", function (event) {
        event.stopPropagation();
    }, { passive: true });

    form?.addEventListener("submit", async function (event) {
        event.preventDefault();
        const text = (input?.value || "").trim();
        if (!text) return;

        appendBubble(text, true);
        input.value = "";
        clearCards();
        setLoading(true);

        try {
            const selectedCarId = resolveSelectedCarId();
            const response = await fetch("/chat/message", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": tokenInput ? tokenInput.value : ""
                },
                body: JSON.stringify({
                    message: text,
                    selectedCarId: selectedCarId || null,
                    compareCarIds: window.CarCompareCart?.getIds?.() || []
                })
            });

            const data = await response.json();
            if (!response.ok) {
                appendBubble(data?.error || "Asistan yanıt veremedi.", false);
                return;
            }

            appendBubble(data.message || "Yanıt alınamadı.", false);

            if (data.priceAnalysis) {
                renderPriceCard(data.priceAnalysis);
            }
            if (data.reliabilityAnalysis) {
                renderReliabilityCard(data.reliabilityAnalysis);
            }
            if (Array.isArray(data.cars) && data.cars.length > 0) {
                renderCars(data.cars);
            }
            if (data.listingCompleteness) {
                renderCompletenessCard(data.listingCompleteness);
            }
            if (data.sellerQuestions) {
                renderSellerQuestionsCard(data.sellerQuestions);
            }
            if (data.improvedDescription) {
                renderImprovedDescriptionCard(data.improvedDescription);
            }
            if (data.comparisonResult) {
                renderComparisonCard(data.comparisonResult);
            }
            if (Array.isArray(data.followUpQuestions) && data.followUpQuestions.length > 0) {
                renderFollowUps(data.followUpQuestions);
            }

            latestFilters = data.suggestedFilters || null;
            applyFilters?.classList.toggle("d-none", !latestFilters);
            scrollChatToBottom();
        } catch {
            appendBubble("Bağlantı hatası oluştu. Lütfen tekrar deneyin.", false);
        } finally {
            setLoading(false);
        }
    });

    applyFilters?.addEventListener("click", function () {
        if (!latestFilters) return;
        const url = new URL(window.location.origin + "/CarBrowse/List");
        const q = latestFilters.query || latestFilters.Query;
        if (q) url.searchParams.set("searchString", q);
        else if (latestFilters.city) url.searchParams.set("searchString", latestFilters.city);
        if (latestFilters.fuelType) url.searchParams.set("yakitTuru", latestFilters.fuelType);
        window.location.href = url.toString();
    });

    function resolveSelectedCarId() {
        const fromWidget = widget.getAttribute("data-selected-car-id");
        if (fromWidget) {
            const n = parseInt(fromWidget, 10);
            if (!Number.isNaN(n)) return n;
        }
        const match = window.location.pathname.match(/\/CarBrowse\/Details\/(\d+)/i);
        return match ? parseInt(match[1], 10) : null;
    }

    function appendBubble(text, isUser) {
        if (!messages) return;
        const div = document.createElement("div");
        div.className = "ai-bubble " + (isUser ? "ai-bubble-user" : "ai-bubble-assistant");
        div.textContent = text;
        messages.appendChild(div);
        scrollChatToBottom();
    }

    function scrollChatToBottom() {
        const target = chatBody || messages;
        if (!target) return;
        requestAnimationFrame(function () {
            target.scrollTop = target.scrollHeight;
        });
    }

    function renderCars(items) {
        if (!cards) return;
        for (const item of items) {
            const carId = item.carId || item.id;
            const image = item.imageUrl || "https://placehold.co/112x112/111827/e5e7eb?text=Ara%C3%A7";
            const title = item.title || "Araç";
            const price = item.price ? Number(item.price).toLocaleString("tr-TR") : "-";
            const city = item.city || "-";
            const html = `
                <a class="ai-car-card text-decoration-none text-light" href="/CarBrowse/Details/${carId}">
                    <img src="${image}" alt="${escapeHtml(title)}" onerror="this.src='https://placehold.co/112x112/111827/e5e7eb?text=Ara%C3%A7'" />
                    <div>
                        <div class="fw-semibold">${escapeHtml(title)}</div>
                        <small class="text-secondary">${escapeHtml(city)} · ${price} TL</small>
                    </div>
                </a>`;
            cards.insertAdjacentHTML("beforeend", html);
        }
        scrollChatToBottom();
    }

    function renderLlmMarkdown(raw) {
        if (!raw) return "";
        return raw.split("\n").map(function (line) {
            const t = line.trimEnd();
            if (t.startsWith("## "))
                return `<h6 class="text-warning fw-semibold mt-2 mb-1">${escapeHtml(t.slice(3))}</h6>`;
            if (t.startsWith("- "))
                return `<div class="ms-2 mb-1">• ${escapeHtml(t.slice(2))}</div>`;
            if (t.trim())
                return `<p class="mb-1">${escapeHtml(t)}</p>`;
            return "";
        }).join("");
    }

    function renderPriceCard(p) {
        if (!cards || !p) return;
        const listed = p.listedPrice != null ? Number(p.listedPrice).toLocaleString("tr-TR") : "—";
        const reference = p.referencePrice != null ? Number(p.referencePrice).toLocaleString("tr-TR") : "—";
        const predicted = p.predictedPrice != null ? Number(p.predictedPrice).toLocaleString("tr-TR") : "—";
        const median = p.marketMedianPrice != null ? Number(p.marketMedianPrice).toLocaleString("tr-TR") : "—";
        const diff = p.differencePercent != null ? `%${Number(p.differencePercent).toFixed(1)}` : "";
        const neg = p.negotiationMinPrice != null && p.negotiationMaxPrice != null
            ? `Teklif: ${Number(p.negotiationMinPrice).toLocaleString("tr-TR")}–${Number(p.negotiationMaxPrice).toLocaleString("tr-TR")} TL`
            : "";
        const mlLbl = p.mlPerspectiveLabel ? `ML: ${p.mlPerspectiveLabel}` : "";
        const mktLbl = p.marketPerspectiveLabel ? `Piyasa: ${p.marketPerspectiveLabel}` : "";
        const llmReport = p.llmFormattedReport
            ? `<div class="llm-price-report small mt-2">${renderLlmMarkdown(p.llmFormattedReport)}</div>`
            : "";
        const llm = !llmReport && p.llmExplanation
            ? `<div class="small text-warning mt-1"><strong>LLM:</strong> ${escapeHtml(p.llmExplanation)}</div>`
            : "";
        cards.insertAdjacentHTML("beforeend", `
            <div class="ai-insight-card">
                <div class="ai-insight-title">Fiyat analizi · ${escapeHtml(p.title || "")} · ${escapeHtml(p.label || "")}</div>
                <div class="small">İlan: <strong>${listed} TL</strong> · Referans: <strong>${reference} TL</strong> · ML: <strong>${predicted} TL</strong></div>
                <div class="small">Medyan: ${median} TL · Benzer: ${p.similarListingCount ?? "—"} · Fark: ${diff} · Güven: ${escapeHtml(p.confidenceLevel || "—")}</div>
                ${mlLbl || mktLbl ? `<div class="small mt-1">${escapeHtml(mlLbl)} ${escapeHtml(mktLbl)}</div>` : ""}
                <div class="small text-secondary mt-1"><strong>Sistem:</strong> ${escapeHtml(p.summary || "")}</div>
                ${llmReport}
                ${llm}
                ${neg ? `<div class="small mt-1">${escapeHtml(neg)}</div>` : ""}
            </div>`);
        scrollChatToBottom();
    }

    function renderCompletenessCard(c) {
        if (!cards || !c) return;
        const missing = (c.missingCriticalFields || []).slice(0, 3).map(escapeHtml).join("; ");
        cards.insertAdjacentHTML("beforeend", `
            <div class="ai-insight-card">
                <div class="ai-insight-title">İlan bilgi durumu · ${escapeHtml(c.completenessLabel || "")} · ${c.completenessScore ?? "—"}/100</div>
                <div class="small text-secondary">${escapeHtml(c.summary || "")}</div>
                ${missing ? `<div class="small text-warning mt-1">Kritik: ${missing}</div>` : ""}
            </div>`);
    }

    function renderSellerQuestionsCard(s) {
        if (!cards || !s) return;
        const qs = (s.questions || []).slice(0, 4).map(q => escapeHtml(q.question || q.Question || "")).join("<br/>");
        cards.insertAdjacentHTML("beforeend", `
            <div class="ai-insight-card">
                <div class="ai-insight-title">Satıcıya sorulacaklar</div>
                <div class="small">${qs}</div>
            </div>`);
    }

    function renderImprovedDescriptionCard(d) {
        if (!cards || !d) return;
        cards.insertAdjacentHTML("beforeend", `
            <div class="ai-insight-card">
                <div class="ai-insight-title">İyileştirilmiş açıklama</div>
                <div class="small text-light">${escapeHtml(d.improvedDescription || "")}</div>
            </div>`);
    }

    function renderComparisonCard(c) {
        if (!cards || !c) return;
        const narrative = c.llmNarrative ? `<div class="small mt-1">${escapeHtml(c.llmNarrative)}</div>` : "";
        cards.insertAdjacentHTML("beforeend", `
            <div class="ai-insight-card">
                <div class="ai-insight-title">Karşılaştırma</div>
                <div class="small">${escapeHtml(c.summary || "")} ${escapeHtml(c.recommendation || "")}</div>
                ${narrative}
            </div>`);
    }

    function renderReliabilityCard(r) {
        if (!cards || !r) return;
        const risks = (r.riskFactors || []).slice(0, 2).map(escapeHtml).join("; ");
        cards.insertAdjacentHTML("beforeend", `
            <div class="ai-insight-card">
                <div class="ai-insight-title">Güvenilirlik · ${escapeHtml(r.title || "")}</div>
                <div class="small">Skor: <strong>${r.score ?? "—"}/100</strong> · ${escapeHtml(r.label || "")}</div>
                <div class="small text-secondary mt-1">${escapeHtml(r.summary || "")}</div>
                ${risks ? `<div class="small text-warning mt-1">Risk: ${risks}</div>` : ""}
            </div>`);
    }

    function renderFollowUps(items) {
        if (!cards) return;
        const wrap = document.createElement("div");
        wrap.className = "ai-followups";
        for (const q of items.slice(0, 3)) {
            const btn = document.createElement("button");
            btn.type = "button";
            btn.className = "ai-followup-btn";
            btn.textContent = q;
            btn.addEventListener("click", function () {
                if (!input) return;
                input.value = q;
                form?.requestSubmit();
            });
            wrap.appendChild(btn);
        }
        cards.appendChild(wrap);
        scrollChatToBottom();
    }

    function clearCards() {
        if (cards) cards.innerHTML = "";
        applyFilters?.classList.add("d-none");
        latestFilters = null;
    }

    function setLoading(isLoading) {
        if (!input) return;
        input.disabled = isLoading;
        if (isLoading) {
            if (!messages || loadingBubble) return;
            loadingBubble = document.createElement("div");
            loadingBubble.className = "ai-bubble ai-bubble-assistant ai-bubble-loading";
            loadingBubble.textContent = "Yanıt hazırlanıyor…";
            messages.appendChild(loadingBubble);
            scrollChatToBottom();
        } else if (loadingBubble) {
            loadingBubble.remove();
            loadingBubble = null;
        }
    }

    function escapeHtml(value) {
        return String(value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }
})();
