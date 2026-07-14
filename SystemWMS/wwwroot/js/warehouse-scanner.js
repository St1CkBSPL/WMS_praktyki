let activeScannerCleanup = null;
let html5QrcodeLoadPromise = null;

function getErrorMessage(error) {
    if (error instanceof Error && error.message) {
        return error.message;
    }

    if (typeof error === "string" && error.trim()) {
        return error;
    }

    if (error && typeof error.message === "string") {
        return error.message;
    }

    return "Nieznany błąd aparatu. Sprawdź uprawnienia kamery w przeglądarce.";
}

async function loadHtml5Qrcode() {
    if (window.Html5Qrcode) {
        return;
    }

    if (html5QrcodeLoadPromise) {
        return html5QrcodeLoadPromise;
    }

    const staleScript = document.querySelector("script[data-html5-qrcode]");
    if (staleScript) {
        staleScript.remove();
    }

    html5QrcodeLoadPromise = new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = "https://unpkg.com/html5-qrcode@2.3.8/html5-qrcode.min.js";
        script.async = true;
        script.dataset.html5Qrcode = "true";
        script.onload = () => {
            if (window.Html5Qrcode) {
                resolve();
            } else {
                reject(new Error("Biblioteka QR została pobrana, ale nie uruchomiła się."));
            }
        };
        script.onerror = () => reject(new Error("Nie udało się pobrać biblioteki html5-qrcode."));
        document.head.appendChild(script);
    });

    try {
        await html5QrcodeLoadPromise;
    } catch (error) {
        html5QrcodeLoadPromise = null;
        throw error;
    }
}

export async function initializeWarehouseScanner(options) {
    await disposeWarehouseScanner();

    const barcodeInput = document.getElementById(options.inputId);
    const messageBox = document.getElementById(options.messageId);
    const qrButton = document.getElementById(options.qrButtonId);
    const qrModal = document.getElementById(options.qrModalId);
    const qrCloseButton = document.getElementById(options.qrCloseButtonId);
    const qrDescription = document.getElementById(options.qrDescriptionId);
    const bulkPanel = document.getElementById(options.bulkPanelId);
    const bulkHeading = document.getElementById(options.bulkHeadingId);
    const bulkList = document.getElementById(options.bulkListId);
    const bulkEmpty = document.getElementById(options.bulkEmptyId);
    const bulkSubmitButton = document.getElementById(options.bulkSubmitButtonId);
    const modeInputs = document.querySelectorAll(`input[name="${options.modeName}"]`);
    const bulkModeInputs = document.querySelectorAll(`input[name="${options.bulkModeName}"]`);
    const styleScopeAttribute = bulkList
        ? Array.from(bulkList.attributes).find(attribute => attribute.name.startsWith("b-"))?.name
        : null;

    if (!barcodeInput || !messageBox) {
        return;
    }

    let qrScanner = null;
    let qrModalOpen = false;
    let qrScanInProgress = false;
    let disposed = false;
    const bulkItems = new Map();
    const lastBulkScanAt = new Map();

    const focusInput = () => {
        if (!disposed && !qrModalOpen && document.body.contains(barcodeInput)) {
            barcodeInput.focus();
            barcodeInput.select();
        }
    };

    const getMode = () => {
        const checked = document.querySelector(`input[name="${options.modeName}"]:checked`);
        return checked ? checked.value : "PRZYJĘCIE";
    };

    const isBulkMode = () => {
        const checked = document.querySelector(`input[name="${options.bulkModeName}"]:checked`);
        return checked?.value === "HURTOWE";
    };

    const isIssueMode = () => getMode() === "WYDANIE";
    const getBulkOperationLabel = () => isIssueMode() ? "wydanie" : "przyjęcie";
    const getBulkOperationGenitive = () => isIssueMode() ? "wydania" : "przyjęcia";

    const createScopedElement = tagName => {
        const element = document.createElement(tagName);
        if (styleScopeAttribute) {
            element.setAttribute(styleScopeAttribute, "");
        }
        return element;
    };

    const showMessage = (message, isSuccess) => {
        if (disposed || !document.body.contains(messageBox)) {
            return;
        }

        messageBox.textContent = message;
        messageBox.classList.remove("scanner-message--success", "scanner-message--error", "scanner-message--hidden");
        messageBox.classList.add(isSuccess ? "scanner-message--success" : "scanner-message--error");
    };

    const getBulkTotal = () =>
        Array.from(bulkItems.values()).reduce((total, quantity) => total + quantity, 0);

    const renderBulkItems = () => {
        if (!bulkList || !bulkEmpty || !bulkSubmitButton) {
            return;
        }

        bulkList.replaceChildren();

        for (const [sku, quantity] of bulkItems) {
            const row = createScopedElement("div");
            row.className = "scanner-bulk-item";

            const skuLabel = createScopedElement("span");
            skuLabel.className = "scanner-bulk-sku";
            skuLabel.textContent = sku;

            const controls = createScopedElement("div");
            controls.className = "scanner-bulk-controls";

            const decreaseButton = createScopedElement("button");
            decreaseButton.type = "button";
            decreaseButton.className = "scanner-bulk-control";
            decreaseButton.textContent = "−";
            decreaseButton.setAttribute("aria-label", `Zmniejsz ilość ${sku}`);
            decreaseButton.addEventListener("click", () => {
                if (quantity <= 1) {
                    bulkItems.delete(sku);
                } else {
                    bulkItems.set(sku, quantity - 1);
                }
                renderBulkItems();
            });

            const quantityLabel = createScopedElement("span");
            quantityLabel.className = "scanner-bulk-quantity";
            quantityLabel.textContent = quantity.toString();

            const increaseButton = createScopedElement("button");
            increaseButton.type = "button";
            increaseButton.className = "scanner-bulk-control";
            increaseButton.textContent = "+";
            increaseButton.setAttribute("aria-label", `Zwiększ ilość ${sku}`);
            increaseButton.addEventListener("click", () => {
                bulkItems.set(sku, quantity + 1);
                renderBulkItems();
            });

            const removeButton = createScopedElement("button");
            removeButton.type = "button";
            removeButton.className = "scanner-bulk-control scanner-bulk-control--remove";
            removeButton.textContent = "×";
            removeButton.setAttribute("aria-label", `Usuń ${sku}`);
            removeButton.addEventListener("click", () => {
                bulkItems.delete(sku);
                renderBulkItems();
            });

            controls.append(decreaseButton, quantityLabel, increaseButton, removeButton);
            row.append(skuLabel, controls);
            bulkList.appendChild(row);
        }

        const total = getBulkTotal();
        bulkEmpty.hidden = bulkItems.size > 0;
        bulkSubmitButton.disabled = total === 0;
        bulkSubmitButton.textContent = `Zatwierdź ${getBulkOperationLabel()} ${total} części`;
        if (bulkHeading) {
            bulkHeading.textContent = `Części do ${getBulkOperationGenitive()}`;
        }
    };

    const addBulkCode = barcode => {
        const sku = barcode.trim();
        if (!sku) {
            return;
        }

        bulkItems.set(sku, (bulkItems.get(sku) || 0) + 1);
        renderBulkItems();
    };

    const submitScan = async () => {
        const barcode = barcodeInput.value.trim();
        if (!barcode) {
            focusInput();
            return;
        }

        if (isBulkMode()) {
            addBulkCode(barcode);
            barcodeInput.value = "";
            showMessage(`Dodano ${barcode} do operacji hurtowej.`, true);
            focusInput();
            return;
        }

        barcodeInput.disabled = true;

        try {
            const response = await fetch(options.endpointUrl, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    kod_kreskowy: barcode,
                    tryb_operacji: getMode()
                })
            });

            const data = await response.json();
            showMessage(data.message || "Operacja zakończona.", response.ok && data.success !== false);
        } catch (error) {
            showMessage(`Błąd komunikacji ze skanerem/API: ${getErrorMessage(error)}`, false);
        } finally {
            barcodeInput.value = "";
            barcodeInput.disabled = false;
            focusInput();
        }
    };

    const closeQrScanner = async (shouldFocus = true) => {
        qrModalOpen = false;

        if (qrModal) {
            qrModal.classList.add("scanner-qr-modal--hidden");
            qrModal.setAttribute("aria-hidden", "true");
        }

        const scannerToClose = qrScanner;
        qrScanner = null;

        if (scannerToClose) {
            try {
                if (scannerToClose.isScanning) {
                    await scannerToClose.stop();
                }
            } catch {
                // Kamera mogła zostać zatrzymana przez przeglądarkę lub zmianę widoku.
            }

            try {
                await scannerToClose.clear();
            } catch {
                // Czyszczenie elementu czytnika nie może blokować ponownej inicjalizacji.
            }
        }

        qrScanInProgress = false;
        if (shouldFocus) {
            focusInput();
        }
    };

    const submitBulkReceipt = async () => {
        const total = getBulkTotal();
        if (total === 0 || !bulkSubmitButton) {
            return;
        }

        bulkSubmitButton.disabled = true;
        await closeQrScanner(false);

        try {
            const response = await fetch(options.bulkEndpointUrl, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    tryb_operacji: getMode(),
                    pozycje: Array.from(bulkItems, ([kod_kreskowy, ilosc]) => ({
                        kod_kreskowy,
                        ilosc
                    }))
                })
            });

            const data = await response.json();
            if (!response.ok || data.success === false) {
                showMessage(data.message || "Nie udało się zatwierdzić operacji hurtowej.", false);
                renderBulkItems();
                return;
            }

            bulkItems.clear();
            lastBulkScanAt.clear();
            renderBulkItems();
            showMessage(data.message || `Zatwierdzono ${getBulkOperationLabel()} ${total} części.`, true);
        } catch (error) {
            showMessage(`Błąd operacji hurtowej: ${getErrorMessage(error)}`, false);
            renderBulkItems();
        }
    };

    const submitQrCode = async (decodedText) => {
        if (isBulkMode()) {
            const sku = decodedText.trim();
            const now = Date.now();
            const previousScanAt = lastBulkScanAt.get(sku) || 0;
            lastBulkScanAt.set(sku, now);

            if (now - previousScanAt >= 1500) {
                addBulkCode(sku);
            }
            return;
        }

        if (qrScanInProgress) {
            return;
        }

        qrScanInProgress = true;
        barcodeInput.value = decodedText.trim();
        await closeQrScanner(false);
        await submitScan();
    };

    const openQrScanner = async () => {
        if (!qrButton || !qrModal || !options.qrReaderId) {
            showMessage("Widok QR nie jest poprawnie skonfigurowany.", false);
            return;
        }

        if (!navigator.mediaDevices?.getUserMedia) {
            showMessage("Ta przeglądarka lub adres strony nie udostępnia aparatu. Użyj HTTPS albo localhost.", false);
            return;
        }

        try {
            await closeQrScanner(false);
            await loadHtml5Qrcode();

            let probeStream;
            try {
                probeStream = await navigator.mediaDevices.getUserMedia({
                    video: true,
                    audio: false
                });
            } catch (error) {
                throw new Error(`Przeglądarka nie widzi dostępnej kamery: ${getErrorMessage(error)}`);
            }

            const videoTrack = probeStream.getVideoTracks()[0];
            const cameraId = videoTrack?.getSettings().deviceId;
            probeStream.getTracks().forEach(track => track.stop());

            if (!cameraId) {
                throw new Error("Kamera została otwarta, ale przeglądarka nie zwróciła jej identyfikatora.");
            }

            qrModalOpen = true;
            qrScanInProgress = false;
            qrModal.classList.remove("scanner-qr-modal--hidden");
            qrModal.setAttribute("aria-hidden", "false");
            bulkPanel?.classList.toggle("scanner-bulk-panel--hidden", !isBulkMode());
            if (qrDescription) {
                qrDescription.textContent = isBulkMode()
                    ? `Skanuj kolejne kody do ${getBulkOperationGenitive()}. Kamera pozostanie aktywna do zatwierdzenia listy.`
                    : "Po wykryciu kodu operacja wykona się automatycznie.";
            }
            renderBulkItems();

            qrScanner = new window.Html5Qrcode(options.qrReaderId);
            await qrScanner.start(
                cameraId,
                { fps: 10, qrbox: { width: 250, height: 250 } },
                submitQrCode,
                () => { }
            );
        } catch (error) {
            await closeQrScanner(false);
            showMessage(`Nie można uruchomić aparatu QR: ${getErrorMessage(error)}`, false);
            focusInput();
        }
    };

    const onBarcodeKeyDown = event => {
        if (event.key === "Enter") {
            event.preventDefault();
            submitScan();
        }
    };
    const onQrButtonClick = event => {
        event.preventDefault();
        openQrScanner();
    };
    const onQrCloseClick = event => {
        event.preventDefault();
        closeQrScanner();
    };
    const onQrModalClick = event => {
        if (event.target === qrModal) {
            closeQrScanner();
        }
    };
    const onBulkSubmitClick = event => {
        event.preventDefault();
        submitBulkReceipt();
    };
    const onScanModeChange = () => {
        if (bulkItems.size > 0) {
            bulkItems.clear();
            lastBulkScanAt.clear();
            renderBulkItems();
            showMessage("Wyczyszczono listę po zmianie trybu skanowania.", true);
        }
    };
    const onDocumentClick = () => {
        if (!barcodeInput.disabled) {
            focusInput();
        }
    };

    barcodeInput.addEventListener("keydown", onBarcodeKeyDown);
    qrButton?.addEventListener("click", onQrButtonClick);
    qrCloseButton?.addEventListener("click", onQrCloseClick);
    qrModal?.addEventListener("click", onQrModalClick);
    bulkSubmitButton?.addEventListener("click", onBulkSubmitClick);
    modeInputs.forEach(input => input.addEventListener("change", onScanModeChange));
    bulkModeInputs.forEach(input => input.addEventListener("change", onScanModeChange));
    document.addEventListener("click", onDocumentClick);

    activeScannerCleanup = async () => {
        disposed = true;
        barcodeInput.removeEventListener("keydown", onBarcodeKeyDown);
        qrButton?.removeEventListener("click", onQrButtonClick);
        qrCloseButton?.removeEventListener("click", onQrCloseClick);
        qrModal?.removeEventListener("click", onQrModalClick);
        bulkSubmitButton?.removeEventListener("click", onBulkSubmitClick);
        modeInputs.forEach(input => input.removeEventListener("change", onScanModeChange));
        bulkModeInputs.forEach(input => input.removeEventListener("change", onScanModeChange));
        document.removeEventListener("click", onDocumentClick);
        await closeQrScanner(false);
    };

    focusInput();
}

export async function disposeWarehouseScanner() {
    const cleanup = activeScannerCleanup;
    activeScannerCleanup = null;

    if (cleanup) {
        await cleanup();
    }
}
