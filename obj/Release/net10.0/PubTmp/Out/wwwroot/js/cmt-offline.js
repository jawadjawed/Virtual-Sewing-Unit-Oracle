
class CmtOfflineApp {
    constructor() {
        this.zxingReader = null;
        this.isScanning = false;
        this.scanDebounceTimer = null;
        this._tempVideoElement = null;

        this.currentBundle = null;
        this.processedBundles = [];
        this.totalPieces = 0;

        this._domCache = {};
        this.init();
    }

    init() {
        this._cacheDomElements();
        this.bindEvents();
        this.updateCurrentTime();
        this.timeInterval = setInterval(() => this.updateCurrentTime(), 1000);
        this.updateEmptyState();
        window.addEventListener('beforeunload', () => this.dispose());
    }

    _cacheDomElements() {
        const ids = [
            'btnScan', 'btnCloseScanner', 'bndId', 'cmtId', 'btnSave',
            'btnCancel', 'offlineTime', 'offlineDate', 'autoTag',
            'scannerModal', 'reader', 'bundleStatus', 'loadingOverlay',
            'emptyState', 'bundleTableBody', 'summaryStats',
            'bundleHistorySection', 'totalBundles', 'totalPieces', 'bundleCount'
        ];

        this._domCache = {};
        ids.forEach(id => {
            const el = document.getElementById(id);
            if (el) this._domCache[id] = el;
        });
    }

    bindEvents() {
        const cache = this._domCache;

        if (cache.btnScan) {
            cache.btnScan.addEventListener('click', () => this.openScanner());
        }
        if (cache.btnCloseScanner) {
            cache.btnCloseScanner.addEventListener('click', () => this.closeScanner());
        }

        if (cache.bndId) {
            cache.bndId.addEventListener('input', (e) => this.handleInputChange(e));
            cache.bndId.addEventListener('blur', () => {
                const val = cache.bndId.value.trim();
                if (val) this.validateBundle(val);
            });
            cache.bndId.addEventListener('keypress', (e) => {
                if (e.key === 'Enter') {
                    e.preventDefault();
                    this.validateBundle(cache.bndId.value.trim());
                }
            });
        }

        if (cache.btnSave) {
            cache.btnSave.addEventListener('click', () => this.performOffline());
        }
        if (cache.btnCancel) {
            cache.btnCancel.addEventListener('click', () => this.resetForm());
        }
    }

    // ─────────────────────────────────────────────────────
    // ✅ ZXING SCANNER: Dynamic Video Element Handling
    // ─────────────────────────────────────────────────────

    async openScanner() {
        if (this.isScanning) return;

        const { scannerModal } = this._domCache;
        if (!scannerModal) {
            console.error('[CmtOffline] Scanner modal missing');
            return;
        }

        scannerModal.classList.remove('hidden');
        scannerModal.classList.add('flex');
        this.isScanning = true;

        try {
            // ✅ Create video element for ZXing
            const videoElement = this._ensureVideoElement('reader');

            // ✅ Initialize MULTI-FORMAT reader (supports Code 39, Code 128, QR, etc.)
            this.zxingReader = new ZXing.BrowserMultiFormatReader(
                undefined, // Hints - see note below for CDN compatibility
                { timeBetweenScansMillis: 500 } // Performance: throttle scans
            );

            // ✅ Start scanning with video element
            await this.zxingReader.decodeFromVideoDevice(
                undefined,           // Use default/back camera
                videoElement,        // HTMLVideoElement
                (result, err) => this._onScanCallback(result, err)
            );

            this._applyQrOverlay(videoElement);
            console.log('[CmtOffline] ✅ Multi-format scanner initialized');

        } catch (err) {
            console.error('[CmtOffline] Scanner init error:', err);
            this._handleScannerError(err);
        }
    }

    /**
     * Ensures target container has a proper <video> element for ZXing.
     * Replaces non-video elements or creates new video if missing.
     */
    _ensureVideoElement(containerId) {
        let target = document.getElementById(containerId);

        // Already a video element - perfect
        if (target && target.tagName.toLowerCase() === 'video') {
            return target;
        }

        // Exists but wrong element type - replace it
        if (target) {
            const parent = target.parentNode;
            if (parent) {
                const video = document.createElement('video');
                video.id = containerId;
                video.className = target.className || 'w-full h-auto rounded-2xl overflow-hidden bg-black';

                // Critical ZXing attributes
                video.setAttribute('playsinline', '');
                video.setAttribute('muted', '');
                video.setAttribute('autoplay', '');

                // Styling for consistent appearance
                video.style.cssText = 'width:100%;height:auto;display:block;object-fit:cover;border-radius:0.75rem;background:#000;';

                // Replace and cache
                parent.replaceChild(video, target);
                this._domCache[containerId] = video;
                this._tempVideoElement = video;
                return video;
            }
        }

        // Element doesn't exist - create and inject into modal
        const modal = document.getElementById('scannerModal');
        if (modal) {
            const video = document.createElement('video');
            video.id = containerId;
            video.className = 'w-full h-auto rounded-2xl overflow-hidden bg-black';
            video.setAttribute('playsinline', '');
            video.setAttribute('muted', '');
            video.setAttribute('autoplay', '');
            video.style.cssText = 'width:100%;height:auto;display:block;object-fit:cover;border-radius:0.75rem;background:#000;';

            // Insert into modal content area
            const contentArea = modal.querySelector('.bg-white') || modal;
            contentArea.insertBefore(video, contentArea.firstChild);

            this._domCache[containerId] = video;
            this._tempVideoElement = video;
            return video;
        }

        throw new Error(`ZXing setup failed: Cannot locate or create video element for '${containerId}'`);
    }
    _onScanCallback(result, err) {
        // Ignore normal scanning noise
        if (err) {
            if (err.name !== 'NotFoundException') {
                console.debug('[SCAN] Noise:', err.name);
            }
            return;
        }

        if (!result || this.isProcessingScan) return;

        // Extract text safely
        let text = this._extractScanText(result);
        if (!text) return;

        // Clean Code 39 delimiters
        if (text.startsWith('*') && text.endsWith('*') && text.length > 2) {
            text = text.slice(1, -1);
        }
        text = text.trim().toUpperCase(); // Code 39 is case-insensitive

        console.log('[SCAN] ✅ Detected:', `"${text}"`);

        // Immediate visual feedback
        this._showScanFeedback(text);

        // Validate format
        if (!this._isValidScan(text)) {
            console.warn('[SCAN] ❌ Invalid format:', text);
            this.showStatus(`✗ Invalid barcode format`, 'error');
            return;
        }

        // Lock to prevent double scans
        this.isProcessingScan = true;

        // Process immediately (no debounce)
        this._processScannedBarcode(text);
    }

    _showScanFeedback(text) {
        const statusEl = this._domCache.bundleStatus;
        if (statusEl) {
            statusEl.textContent = `✅ Scanned: ${text}`;
            statusEl.className = 'mt-2 text-sm font-medium min-h-6 transition-all duration-300 text-purple-600 animate-pulse';

            // Restore neutral after 1.5s
            setTimeout(() => {
                if (statusEl) {
                    statusEl.textContent = '';
                    statusEl.className = 'mt-2 text-sm font-medium min-h-6 transition-all duration-300 text-gray-500';
                }
            }, 1500);
        }
    }
    _processScannedBarcode(text) {
        console.log('[SCAN] 🚀 Processing:', text);

        // 1. Close scanner immediately
        this.closeScanner();

        // 2. Populate field reliably
        const bndIdEl = this._domCache.bndId;
        if (bndIdEl) {
            bndIdEl.value = text;
            // Trigger input event so any other listeners catch it
            bndIdEl.dispatchEvent(new Event('input', { bubbles: true }));
        }

        // 3. Auto-validate
        this.validateBundle(text);

        // 4. Play success sound
        this.playSuccessSound();

        // 5. Reset processing lock after short delay
        setTimeout(() => { this.isProcessingScan = false; }, 500);
    }

    _isValidScan(text) {
        if (!text || typeof text !== 'string') return false;

        const trimmed = text.trim();
        if (trimmed.length < 1 || trimmed.length > 50) return false;

        // ✅ Code 39 character set: A-Z, 0-9, space, -$%.+/
        // Adjust based on your actual bundle ID format
        const code39Pattern = /^[A-Z0-9\s\-\$%\.\+\/]{1,50}$/i;

        // For testing: allow any printable ASCII
        // return /^[\x20-\x7E]{1,50}$/.test(trimmed);

        return code39Pattern.test(trimmed);
    }
    _extractScanText(result) {
        try {
            if (typeof result === 'string') return result;
            if (result?.getText && typeof result.getText === 'function') return result.getText();
            if (result?.text) return result.text;
            if (result?.rawValue) return result.rawValue;
            return String(result);
        } catch (e) {
            console.error('[SCAN] Text extraction failed:', e);
            return '';
        }
    }
    _applyQrOverlay(videoElement) {
        if (!videoElement?.parentElement) return;

        const container = videoElement.parentElement;

        // Remove existing overlay
        container.querySelector('.zxing-qr-overlay')?.remove();

        // Ensure positioning context
        if (getComputedStyle(container).position === 'static') {
            container.style.position = 'relative';
        }

        const overlay = document.createElement('div');
        overlay.className = 'zxing-qr-overlay';

        const styles = {
            position: 'absolute',
            top: '50%',
            left: '50%',
            transform: 'translate(-50%, -50%)',
            width: '250px',
            height: '250px',
            border: '3px solid #3b82f6',
            borderRadius: '8px',
            boxShadow: '0 0 0 9999px rgba(0,0,0,0.5)',
            pointerEvents: 'none',
            zIndex: '10'
        };

        Object.assign(overlay.style, styles);
        container.appendChild(overlay);
    }
    closeScanner() {
        // Stop camera stream first
        if (this.zxingReader) {
            try {
                this.zxingReader.reset();
            } catch (e) {
                console.warn('[SCAN] Reader reset warning:', e);
            }
            this.zxingReader = null;
        }
        this.isScanning = false;

        // Hide modal
        const modal = this._domCache.scannerModal;
        if (modal) {
            modal.classList.add('hidden');
            modal.classList.remove('flex');
        }

        // Cleanup temp video element
        if (this._tempVideoElement?.parentNode) {
            this._tempVideoElement.parentNode.removeChild(this._tempVideoElement);
            this._tempVideoElement = null;
        }
    }

    _cleanupScannerResources() {
        if (this.scanDebounceTimer) {
            clearTimeout(this.scanDebounceTimer);
            this.scanDebounceTimer = null;
        }

        if (this.zxingReader) {
            try {
                this.zxingReader.reset();
            } catch (e) {
                console.warn('[CmtOffline] Reader reset warning:', e);
            }
            this.zxingReader = null;
        }

        // Clean up dynamically created video element
        if (this._tempVideoElement?.parentNode) {
            this._tempVideoElement.parentNode.removeChild(this._tempVideoElement);
            this._tempVideoElement = null;
            // Restore original #reader div reference if needed
            const original = document.getElementById('reader');
            if (original) this._domCache.reader = original;
        }

        this.isScanning = false;
    }

    _handleScannerError(err) {
        this.closeScanner();

        const errorMap = {
            'NotAllowedError': 'Camera permission denied. Enable camera access in browser settings.',
            'NotFoundError': 'No camera detected on this device.',
            'NotReadableError': 'Camera is busy. Close other apps using camera.',
            'OverconstrainedError': 'Camera resolution not supported. Try another device.',
            'StreamApiNotSupportedError': 'Camera API not supported in this browser.'
        };

        const message = errorMap[err.name] || 'Failed to initialize camera. Please try again.';
        alert(message);
        console.error(`[CmtOffline] ${err.name}:`, message);
    }

    onScanSuccess(decodedText) {
        if (!decodedText) return;

        this.closeScanner();
        const { bndId } = this._domCache;

        if (bndId) {
            bndId.value = decodedText;
            this.validateBundle(decodedText);
            setTimeout(() => { bndId.focus(); bndId.select(); }, 100);
        }
    }

    // ─────────────────────────────────────────────────────
    // BUSINESS LOGIC
    // ─────────────────────────────────────────────────────

    handleInputChange(e) {
        const value = e.target.value.trim();
        const { btnSave } = this._domCache;

        if (!value) {
            if (btnSave) btnSave.disabled = true;
            this.currentBundle = null;
            this.showStatus('', 'neutral');
        }
    }

    updateCurrentTime() {
        const { offlineTime } = this._domCache;
        if (offlineTime) {
            offlineTime.value = new Date().toTimeString().split(' ')[0];
        }
    }

    async validateBundle(bndId) {
        if (!bndId || !bndId.trim()) return;

        this.showLoading(true);
        this.showStatus('Validating bundle...', 'info');

        try {
            const response = await fetch(
                `/api/bundleapi/info/${encodeURIComponent(bndId)}`,
                {
                    method: 'GET',
                    headers: {
                        'Accept': 'application/json',
                        'RequestVerificationToken': this._getAntiForgeryToken()
                    },
                    cache: 'no-cache',
                    credentials: 'same-origin'
                }
            );

            const contentType = response.headers.get('content-type');
            if (!contentType || !contentType.includes('application/json')) {
                throw new Error('Server returned invalid response format');
            }

            const data = await response.json();

            if (!response.ok) {
                throw new Error(data.message || `Validation failed: ${response.status}`);
            }

            this.currentBundle = data;
            this.handleValidationResult(data);

        } catch (error) {
            console.error('[CmtOffline] Validation error:', error);
            const message = error instanceof Error ? error.message : 'Validation failed';
            this.showStatus(`✗ ${message}`, 'error');

            if (this._domCache.btnSave) {
                this._domCache.btnSave.disabled = true;
            }
            this.currentBundle = null;
        } finally {
            this.showLoading(false);
        }
    }

    handleValidationResult(data) {
        const { btnSave, cmtId } = this._domCache;

        if (cmtId) cmtId.value = data.cmtId || '';

        if (data && data.canOffline) {
            const preview = `✓ Valid: ${data.pmatn || 'N/A'} | Size: ${data.soSize || '-'} | Color: ${data.soColName || '-'} | Pieces: ${data.tpcs || '0'}`;
            this.showStatus(preview, 'success');
            if (btnSave) btnSave.disabled = false;
        } else {
            const msg = (data && data.statusMessage) || 'Bundle cannot be offlined';
            this.showStatus(`✗ ${msg}`, 'error');
            if (btnSave) btnSave.disabled = true;
        }
    }

    async performOffline() {
        const bundle = this.currentBundle;

        if (!bundle || !bundle.canOffline) {
            alert("Bundle cannot be offlined");
            return;
        }

        const { offlineDate, offlineTime, autoTag } = this._domCache;

        const request = {
            cmtId: bundle.cmtId,
            bndId: bundle.bndId,
            offlineDate: (offlineDate && offlineDate.value) || '',
            offlineTime: (offlineTime && offlineTime.value) || '',
            autoTagPrevious: (autoTag && autoTag.checked) || false
        };

        this.showLoading(true);

        try {
            const response = await fetch('/CmtOffline/PerformOffline', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': this._getAntiForgeryToken(),
                    'Accept': 'application/json'
                },
                body: JSON.stringify(request),
                cache: 'no-cache',
                credentials: 'same-origin'
            });

            const contentType = response.headers.get('content-type');
            if (!contentType || !contentType.includes('application/json')) {
                throw new Error('Invalid server response format');
            }

            const result = await response.json();

            if (result && result.success) {
                this.addBundleToHistory(bundle);
                this.showStatus('✓ Offline successful! Ready for next scan.', 'success');
                this.clearForNext();
                this.playSuccessSound();
            } else {
                const msg = (result && result.message) || 'Operation failed';
                alert(`Error: ${msg}`);
                this.showStatus(`✗ Failed: ${msg}`, 'error');
            }
        } catch (error) {
            console.error('[CmtOffline] Offline operation error:', error);
            alert("Failed to perform offline operation. Check connection and try again.");
            this.showStatus('✗ Network error', 'error');
        } finally {
            this.showLoading(false);
        }
    }

    _getAntiForgeryToken() {
        const token = document.querySelector('input[name="__RequestVerificationToken"]');
        return (token && token.value) || '';
    }

    // ─────────────────────────────────────────────────────
    // UI & HISTORY
    // ─────────────────────────────────────────────────────

    addBundleToHistory(bundle) {
        const cache = this._domCache;

        // Show sections with null-safe checks
        if (cache.emptyState) cache.emptyState.classList.add('hidden');
        if (cache.bundleTableBody) cache.bundleTableBody.classList.remove('hidden');
        if (cache.summaryStats) cache.summaryStats.classList.remove('hidden');
        if (cache.bundleHistorySection) cache.bundleHistorySection.classList.remove('hidden');

        // Update aggregates
        this.processedBundles.unshift(bundle);
        this.totalPieces += parseInt(bundle.tpcs) || 0;

        if (cache.totalBundles) cache.totalBundles.textContent = this.processedBundles.length;
        if (cache.totalPieces) cache.totalPieces.textContent = this.totalPieces.toLocaleString();
        if (cache.bundleCount) {
            cache.bundleCount.textContent = `${this.processedBundles.length} bundle${this.processedBundles.length !== 1 ? 's' : ''}`;
        }

        // Create and insert row
        const row = this._createHistoryRow(bundle);
        if (cache.bundleTableBody) {
            cache.bundleTableBody.insertBefore(row, cache.bundleTableBody.firstChild);
        }
    }

    _createHistoryRow(bundle) {
        const row = document.createElement('tr');
        row.className = 'hover:bg-gray-50 transition-colors duration-150 animate-fade-in';

        const cells = [
            { text: bundle.bndId, classes: 'px-6 py-4 whitespace-nowrap text-sm font-bold text-gray-900' },
            { text: bundle.floorId || '-', classes: 'px-6 py-4 whitespace-nowrap text-sm text-gray-600' },
            { text: bundle.lineId || '-', classes: 'px-6 py-4 whitespace-nowrap text-sm text-gray-600' },
            { text: bundle.pmatn || '-', classes: 'px-6 py-4 whitespace-nowrap text-sm text-gray-900 font-medium' },
            { text: bundle.soSize || '-', classes: 'px-6 py-4 whitespace-nowrap text-sm text-gray-600' },
            { type: 'badge', text: bundle.soColName || '-', classes: 'px-6 py-4 whitespace-nowrap text-sm text-gray-600' },
            { text: bundle.tpcs || '0', classes: 'px-6 py-4 whitespace-nowrap text-sm text-center font-bold text-blue-600' },
            { type: 'status', classes: 'px-6 py-4 whitespace-nowrap' }
        ];

        cells.forEach(cell => {
            const td = document.createElement('td');
            td.className = cell.classes;

            if (cell.type === 'badge') {
                const span = document.createElement('span');
                span.className = 'inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-gray-100 text-gray-800';
                span.textContent = cell.text;
                td.appendChild(span);
            } else if (cell.type === 'status') {
                const span = document.createElement('span');
                span.className = 'inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium bg-green-100 text-green-800';
                span.innerHTML = '<svg class="w-3 h-3 mr-1" fill="currentColor" viewBox="0 0 20 20" aria-hidden="true"><path fill-rule="evenodd" d="M16.707 5.293a1 1 0 010 1.414l-8 8a1 1 0 01-1.414 0l-4-4a1 1 0 011.414-1.414L8 12.586l7.293-7.293a1 1 0 011.414 0z" clip-rule="evenodd"/></svg>Success';
                td.appendChild(span);
            } else {
                td.textContent = cell.text;
            }
            row.appendChild(td);
        });

        return row;
    }

    clearForNext() {
        const cache = this._domCache;

        if (cache.bndId) cache.bndId.value = '';
        if (cache.cmtId) cache.cmtId.value = '';
        if (cache.btnSave) cache.btnSave.disabled = true;

        this.currentBundle = null;
        this.showStatus('', 'neutral');

        if (cache.bndId) setTimeout(() => { cache.bndId.focus(); cache.bndId.select(); }, 100);
    }

    resetForm() {
        if (this.processedBundles.length > 0 && !confirm('Clear all data and history?')) return;

        this.clearForNext();
        this.processedBundles = [];
        this.totalPieces = 0;

        const cache = this._domCache;
        if (cache.bundleHistorySection) cache.bundleHistorySection.classList.add('hidden');
        if (cache.summaryStats) cache.summaryStats.classList.add('hidden');
        if (cache.bundleTableBody) cache.bundleTableBody.innerHTML = '';

        this.updateEmptyState();
    }

    updateEmptyState() {
        const hasBundles = this.processedBundles.length > 0;
        const cache = this._domCache;

        if (cache.emptyState) cache.emptyState.classList.toggle('hidden', hasBundles);
        if (cache.bundleTableBody) cache.bundleTableBody.classList.toggle('hidden', !hasBundles);
    }

    // ─────────────────────────────────────────────────────
    // UTILITIES
    // ─────────────────────────────────────────────────────

    showLoading(show) {
        const { loadingOverlay } = this._domCache;
        if (!loadingOverlay) return;

        loadingOverlay.classList.toggle('hidden', !show);
        loadingOverlay.classList.toggle('flex', show);
    }

    showStatus(message, type) {
        const statusEl = this._domCache.bundleStatus;
        if (!statusEl) return;

        statusEl.textContent = message;
        statusEl.className = 'mt-2 text-sm font-medium min-h-6 transition-all duration-300';

        const typeClasses = {
            success: 'text-green-600',
            error: 'text-red-600',
            info: 'text-blue-600'
        };
        statusEl.classList.add(typeClasses[type] || 'text-gray-500');
    }

    playSuccessSound() {
        try {
            const AudioContext = window.AudioContext || window.webkitAudioContext;
            if (!AudioContext) return;

            const audioContext = new AudioContext();
            if (audioContext.state === 'suspended') {
                audioContext.resume().catch(() => { });
            }

            const oscillator = audioContext.createOscillator();
            const gainNode = audioContext.createGain();

            oscillator.connect(gainNode);
            gainNode.connect(audioContext.destination);

            oscillator.frequency.value = 800;
            oscillator.type = 'sine';
            gainNode.gain.setValueAtTime(0.1, audioContext.currentTime);
            gainNode.gain.exponentialRampToValueAtTime(0.01, audioContext.currentTime + 0.3);

            oscillator.start(audioContext.currentTime);
            oscillator.stop(audioContext.currentTime + 0.3);
        } catch (e) {
            console.debug('[CmtOffline] Audio skipped:', e);
        }
    }

    dispose() {
        if (this.timeInterval) {
            clearInterval(this.timeInterval);
            this.timeInterval = null;
        }
        this._cleanupScannerResources();
        this._domCache = {};
    }
}

// ─────────────────────────────────────────────────────
// STYLES (Scoped, No Conflicts)
// ─────────────────────────────────────────────────────

(function injectScopedStyles() {
    if (document.getElementById('cmt-offline-zxing-styles')) return;

    const style = document.createElement('style');
    style.id = 'cmt-offline-zxing-styles';

    const css = [
        '@keyframes cmtFadeIn { from { opacity: 0; transform: translateY(-8px); } to { opacity: 1; transform: translateY(0); } }',
        '.animate-fade-in { animation: cmtFadeIn 0.25s ease-out forwards; }',
        '#reader { width: 100%; max-width: 400px; height: auto; display: block; object-fit: cover; border-radius: 0.75rem; background: #000; margin: 0 auto; }',
        '@media (prefers-reduced-motion: reduce) { .animate-fade-in { animation: none; transition: none; } }',
        '@media (max-width: 640px) { #reader { max-width: 100%; } }'
    ].join('\n');

    style.textContent = css;
    document.head.appendChild(style);
})();

// ─────────────────────────────────────────────────────
// BOOTSTRAP
// ─────────────────────────────────────────────────────

document.addEventListener('DOMContentLoaded', () => {
    if (typeof ZXing === 'undefined' || !ZXing.BrowserQRCodeReader) {
        console.error(
            '[CmtOffline] ZXing library not loaded. Ensure this script loads AFTER:\n' +
            '<script src="https://unpkg.com/@@zxing/library@0.21.3"><\/script>'
        );
        const btnScan = document.getElementById('btnScan');
        if (btnScan) btnScan.disabled = true;
        return;
    }

    window.cmtOfflineApp = new CmtOfflineApp();
});