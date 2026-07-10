// AEO Content Refresher — Configure page
(function () {
    'use strict';

    var cfg     = {};
    var STORAGE = 'aeocr-config-tab';

    document.addEventListener('DOMContentLoaded', function () {
        cfg = window.AeoCrConfigConfig || {};
        wireConfigureTabs();
        aeocrInitScanSignals(cfg);
        wireModelCatalog();
        wireTestPrompt();
        wirePreviewPrompt();
        maskApiKeys();
    });

    // ── v4 tab nav (aeocr-tabs) ───────────────────────────────────────────
    function wireConfigureTabs() {
        var nav = document.getElementById('aeocr-config-nav');
        if (!nav) return;

        function activate(target) {
            if (!target || target.charAt(0) !== '#') return;
            nav.querySelectorAll('.aeocr-tab').forEach(function (tab) {
                var on = tab.dataset.target === target;
                tab.classList.toggle('is-active', on);
                tab.setAttribute('aria-selected', on ? 'true' : 'false');
            });
            document.querySelectorAll('.aeocr-config-tab-content .tab-pane').forEach(function (pane) {
                var show = '#' + pane.id === target;
                pane.classList.toggle('show', show);
                pane.classList.toggle('active', show);
            });
            sessionStorage.setItem(STORAGE, target);
        }

        nav.querySelectorAll('.aeocr-tab').forEach(function (tab) {
            tab.addEventListener('click', function (e) {
                e.preventDefault();
                activate(tab.dataset.target);
            });
        });

        var hash = window.location.hash;
        if (hash) activate(hash);
        else {
            var saved = sessionStorage.getItem(STORAGE);
            if (saved) activate(saved);
        }
    }

    // ── Model catalog ─────────────────────────────────────────────────────
    function wireModelCatalog() {
        var catalogEl = document.getElementById('aeocr-model-catalog');
        if (!catalogEl) return;
        var catalog = {};
        try { catalog = JSON.parse(catalogEl.textContent || '{}'); } catch (e) {}

        var providerSel = document.getElementById('aeocr-provider') || document.querySelector('[id$="_Provider"]');
        var modelSel    = document.getElementById('aeocr-llm-model') || document.querySelector('[id$="_LlmModel"]');
        if (!providerSel || !modelSel) return;

        function repopulate(provider, selected) {
            var models    = (catalog.models && catalog.models[provider]) || [];
            var defaultId = (catalog.defaults && catalog.defaults[provider]) || '';
            modelSel.innerHTML = '';
            models.forEach(function (m) {
                var opt = document.createElement('option');
                opt.value = m.id;
                opt.textContent = m.label;
                modelSel.appendChild(opt);
            });
            if (selected) modelSel.value = selected;
            if (!modelSel.value && defaultId) modelSel.value = defaultId;
        }

        providerSel.addEventListener('change', function () { repopulate(this.value, null); });
    }

    // ── Test prompt ───────────────────────────────────────────────────────
    function wireTestPrompt() {
        var btn = document.getElementById('aeocr-test-prompt-btn');
        if (!btn || !cfg.testPromptUrl) return;
        btn.addEventListener('click', function () {
            var resultBox = document.getElementById('aeocr-test-prompt-result');
            var resultText = resultBox && resultBox.querySelector('.aeocr-test-result-box');
            var skeleton = document.getElementById('aeocr-test-skeleton');
            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Testing…';
            if (resultBox) resultBox.classList.remove('d-none');
            if (skeleton) skeleton.classList.remove('d-none');
            if (resultText) { resultText.textContent = ''; resultText.classList.add('d-none'); }

            postJson(cfg.testPromptUrl, {})
                .then(function (res) {
                    if (resultText) {
                        resultText.classList.remove('d-none');
                        resultText.textContent = res.response || res.message || JSON.stringify(res);
                    }
                })
                .catch(function (e) {
                    if (resultText) {
                        resultText.classList.remove('d-none');
                        resultText.textContent = 'Error: ' + (e.message || 'unknown');
                    }
                })
                .finally(function () {
                    if (skeleton) skeleton.classList.add('d-none');
                    btn.disabled = false;
                    btn.innerHTML = '<i class="fas fa-flask"></i> Test prompt with current model';
                });
        });
    }

    // ── Preview composed prompt ───────────────────────────────────────────
    function wirePreviewPrompt() {
        var btn = document.getElementById('aeocr-preview-prompt-btn');
        if (!btn || !cfg.previewPromptUrl) return;
        btn.addEventListener('click', function () {
            var panel    = document.getElementById('aeocr-prompt-preview-panel');
            var textEl   = document.getElementById('aeocr-prompt-preview-text');
            var activeTA = document.querySelector('#aeocr-prompt-nav .nav-link.active');
            var tabHref  = activeTA ? activeTA.getAttribute('href') : '#prompt-blog';
            var ctMap    = { '#prompt-blog': 'BlogPost', '#prompt-news': 'NewsItem', '#prompt-topic': 'Topic', '#prompt-product': 'Product' };
            var ct       = ctMap[tabHref] || 'BlogPost';

            btn.disabled = true;
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span>';
            postJson(cfg.previewPromptUrl, { ContentType: ct })
                .then(function (res) {
                    if (panel) panel.classList.remove('d-none');
                    if (textEl) textEl.textContent = res.prompt || res.Prompt || '';
                })
                .catch(function () { showAeoCrToast('error', 'Preview failed.'); })
                .finally(function () {
                    btn.disabled = false;
                    btn.innerHTML = '<i class="fas fa-eye"></i> Preview composed prompt';
                });
        });
    }

    // ── Mask existing API keys ────────────────────────────────────────────
    function maskApiKeys() {
        document.querySelectorAll('.aeocr-api-key-input').forEach(function (inp) {
            if (inp.value && inp.value.length > 4) {
                inp.placeholder = '••••' + inp.value.slice(-4);
                inp.value = '';
            }
        });
    }

}());
