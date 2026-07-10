// AEO Content Refresher — shared utilities (loaded on every plugin page)
(function (global) {
    'use strict';

    function prop(obj, name) {
        if (!obj) return '';
        var pascal = name.charAt(0).toUpperCase() + name.slice(1);
        return obj[name] != null ? obj[name] : (obj[pascal] != null ? obj[pascal] : '');
    }

    function token() {
        var el = document.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    function postJson(url, body) {
        return fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': token()
            },
            body: JSON.stringify(body)
        }).then(function (r) {
            return r.json().then(function (data) {
                if (!r.ok) {
                    var err = new Error(prop(data, 'message') || 'Request failed');
                    err.status = r.status;
                    err.data = data;
                    throw err;
                }
                return data;
            });
        });
    }

    function escapeHtml(t) {
        return String(t || '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;');
    }

    // ── Toast ──
    var _toastContainer = null;
    function _ensureToastContainer() {
        if (_toastContainer) return _toastContainer;
        _toastContainer = document.createElement('div');
        _toastContainer.className = 'aeocr-toast-container';
        document.body.appendChild(_toastContainer);
        return _toastContainer;
    }

    function showAeoCrToast(type, message) {
        var container = _ensureToastContainer();
        var toast = document.createElement('div');
        toast.className = 'aeocr-toast aeocr-toast--' + (type || 'info');
        toast.innerHTML = '<span class="aeocr-toast__msg">' + escapeHtml(message) + '</span>'
            + '<button class="aeocr-toast__close" aria-label="Close">&times;</button>';
        container.appendChild(toast);
        toast.querySelector('.aeocr-toast__close').addEventListener('click', function () {
            _dismissToast(toast);
        });
        // Auto-dismiss after 4 s
        setTimeout(function () { _dismissToast(toast); }, 4000);
    }

    function _dismissToast(toast) {
        toast.classList.add('aeocr-toast--out');
        setTimeout(function () { toast.parentNode && toast.parentNode.removeChild(toast); }, 300);
    }

    // ── Confirm dialog ──
    function showAeoCrConfirm(message, onConfirm) {
        var overlay = document.createElement('div');
        overlay.className = 'aeocr-confirm-overlay';
        overlay.innerHTML =
            '<div class="aeocr-confirm-box">'
            + '<p class="aeocr-confirm-msg">' + escapeHtml(message) + '</p>'
            + '<div class="aeocr-confirm-btns">'
            + '<button class="btn btn-secondary btn-sm" data-action="cancel">Cancel</button>'
            + '<button class="btn btn-primary btn-sm ms-2" data-action="ok">OK</button>'
            + '</div></div>';
        document.body.appendChild(overlay);
        overlay.addEventListener('click', function (e) {
            var action = e.target.dataset.action;
            if (!action) return;
            document.body.removeChild(overlay);
            if (action === 'ok' && typeof onConfirm === 'function') onConfirm();
        });
    }

    // ── Skeleton helpers ──
    function removeSkeleton(el) {
        if (el) el.classList.remove('aeocr-skeleton');
    }

    function getJson(url) {
        return fetch(url, { headers: { 'RequestVerificationToken': token() } }).then(function (r) { return r.json(); });
    }

    function aeocrFormatCountdown(totalSeconds) {
        var s = Math.max(0, parseInt(totalSeconds, 10) || 0);
        var h = Math.floor(s / 3600);
        var m = Math.floor((s % 3600) / 60);
        if (h > 0) return h + 'h ' + m + 'm';
        return m + 'm';
    }

    function aeocrInitTabs(containerSelector, onChange) {
        var container = document.querySelector(containerSelector);
        if (!container) return;
        container.querySelectorAll('.aeocr-tab').forEach(function (tab) {
            tab.addEventListener('click', function () { activateTab(tab); });
            tab.addEventListener('keydown', function (e) {
                var tabs = Array.prototype.slice.call(container.querySelectorAll('.aeocr-tab'));
                var idx = tabs.indexOf(tab);
                if (e.key === 'ArrowRight' && idx < tabs.length - 1) { e.preventDefault(); activateTab(tabs[idx + 1]); tabs[idx + 1].focus(); }
                if (e.key === 'ArrowLeft' && idx > 0) { e.preventDefault(); activateTab(tabs[idx - 1]); tabs[idx - 1].focus(); }
            });
        });

        function activateTab(tab) {
            container.querySelectorAll('.aeocr-tab').forEach(function (t) {
                var on = t === tab;
                t.classList.toggle('is-active', on);
                t.setAttribute('aria-selected', on ? 'true' : 'false');
            });
            if (typeof onChange === 'function') {
                var view = tab.dataset.matrixView || tab.dataset.view || tab.textContent.trim().toLowerCase();
                onChange(view);
            }
        }
    }

    function aeocrInitScanSignals(cfg) {
        var saveTimer = null;
        if (!cfg || !cfg.scanSignalsUrl) return;

        function load() {
            getJson(cfg.scanSignalsUrl).then(function (data) {
                render(prop(data, 'signals') || data.signals || []);
            });
        }

        function normaliseSignal(s) {
            return {
                id: prop(s, 'id'),
                name: prop(s, 'name') || 'Unnamed signal',
                description: prop(s, 'description') || '',
                category: prop(s, 'category') || 'General',
                enabled: prop(s, 'enabled') === true || prop(s, 'enabled') === 'true',
                weight: parseInt(prop(s, 'weight') || '5', 10),
                thresholdKind: prop(s, 'thresholdKind') || 'none',
                threshold: prop(s, 'threshold')
            };
        }

        function render(signals) {
            var container = document.getElementById('aeocr-signals-rows');
            if (!container) return;
            var readOnly = container.dataset.readonly === 'true';
            var html = '';
            var lastCat = '';
            signals.map(normaliseSignal).forEach(function (s) {
                if (s.category !== lastCat) {
                    html += '<div class="aeocr-sig-cat">' + escapeHtml(s.category) + '</div>';
                    lastCat = s.category;
                }
                var thresh = s.thresholdKind === 'none' || !s.thresholdKind
                    ? '—'
                    : (s.thresholdKind === 'days' ? '&gt; <input type="number" data-id="' + s.id + '" data-field="threshold" value="' + (s.threshold || '') + '" ' + (readOnly ? 'disabled' : '') + '> d'
                        : s.thresholdKind === 'words' ? '&lt; <input type="number" data-id="' + s.id + '" data-field="threshold" value="' + (s.threshold || '') + '" ' + (readOnly ? 'disabled' : '') + '> w'
                        : '&lt; <input type="number" data-id="' + s.id + '" data-field="threshold" value="' + (s.threshold || '') + '" ' + (readOnly ? 'disabled' : '') + '> ch');
                html += '<div class="aeocr-sig-row" data-signal-id="' + s.id + '">' +
                    '<label class="aeocr-toggle"><input type="checkbox" data-id="' + s.id + '" data-field="enabled" ' + (s.enabled ? 'checked' : '') + ' ' + (readOnly ? 'disabled' : '') + '><span class="tr"></span></label>' +
                    '<div class="aeocr-sig-name">' + escapeHtml(s.name) + '<small>' + escapeHtml(s.description) + '</small></div>' +
                    '<div class="aeocr-weight"><input type="range" min="1" max="10" value="' + s.weight + '" data-id="' + s.id + '" data-field="weight" ' + (readOnly ? 'disabled' : '') + '><span>Weight ' + s.weight + '</span></div>' +
                    '<div class="aeocr-thresh">' + thresh + '</div></div>';
            });
            html += '<div class="aeocr-sig-save" id="aeocr-signals-save-state">' + (readOnly ? 'Read only' : 'Changes save automatically') + '</div>';
            container.innerHTML = html;
            if (!readOnly && cfg.canConfigure !== false) {
                container.querySelectorAll('input').forEach(function (inp) {
                    inp.addEventListener('input', function () {
                        if (inp.dataset.field === 'weight') inp.parentElement.querySelector('span').textContent = 'Weight ' + inp.value;
                        clearTimeout(saveTimer);
                        saveTimer = setTimeout(save, 600);
                    });
                    inp.addEventListener('change', function () {
                        clearTimeout(saveTimer);
                        save();
                    });
                });
            }
        }

        function save() {
            if (!cfg.saveScanSignalsUrl) return;
            var saveState = document.getElementById('aeocr-signals-save-state');
            if (saveState) saveState.textContent = 'Saving...';
            var rows = document.querySelectorAll('#aeocr-signals-rows .aeocr-sig-row');
            var signals = [];
            rows.forEach(function (row) {
                var id = row.dataset.signalId;
                signals.push({
                    id: id,
                    enabled: row.querySelector('[data-field="enabled"]').checked,
                    weight: parseInt(row.querySelector('[data-field="weight"]').value, 10),
                    threshold: parseInt(row.querySelector('[data-field="threshold"]')?.value || '0', 10) || null
                });
            });
            postJson(cfg.saveScanSignalsUrl, { signals: signals }).then(function () {
                if (saveState) saveState.textContent = 'Saved';
            }).catch(function () {
                if (saveState) saveState.textContent = 'Could not save';
                showAeoCrToast('error', 'Scan signals could not be saved');
            });
        }

        load();
    }

    // Expose globals used by page scripts
    global.getJson           = getJson;
    global.aeocrFormatCountdown = aeocrFormatCountdown;
    global.aeocrInitTabs     = aeocrInitTabs;
    global.aeocrInitScanSignals = aeocrInitScanSignals;
    global.prop            = prop;
    global.token           = token;
    global.postJson        = postJson;
    global.escapeHtml      = escapeHtml;
    global.showAeoCrToast  = showAeoCrToast;
    global.showAeoCrConfirm = showAeoCrConfirm;
    global.removeSkeleton  = removeSkeleton;

}(window));
