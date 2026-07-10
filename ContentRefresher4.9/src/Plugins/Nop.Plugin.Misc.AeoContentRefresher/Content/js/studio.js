/* ============================================================
   AEO Content Refresher — Content Studio JS
   Requires: common.js (prop, postJson, showAeoCrToast, escapeHtml, token)
   ============================================================ */

(function () {
    'use strict';

    var cfg = {};

    // ── State ─────────────────────────────────────────────────
    var state = {
        flags:            [],
        currentFlagIdx:   -1,
        undoStack:        [],
        variants:         [],
        selectedVariant:  null,
        activeView:       'pane-diff',
        generating:       false,
        publishing:       false,
        applyingVariant:  false,
        pendingVariantIdx: -1
    };

    // circumference for r=30 score rings
    var RING_CIRC = 2 * Math.PI * 30;

    // ── Bootstrap modal helpers ───────────────────────────────
    function showModal(id) {
        var el = document.getElementById(id);
        if (!el) return;
        if (typeof $ !== 'undefined' && $.fn && $.fn.modal) {
            $(el).modal('show');
        } else if (typeof bootstrap !== 'undefined' && bootstrap.Modal) {
            bootstrap.Modal.getOrCreateInstance(el).show();
        }
    }

    function hideModal(id) {
        var el = document.getElementById(id);
        if (!el) return;
        if (typeof $ !== 'undefined' && $.fn && $.fn.modal) {
            $(el).modal('hide');
        } else if (typeof bootstrap !== 'undefined' && bootstrap.Modal) {
            var m = bootstrap.Modal.getInstance(el);
            if (m) m.hide();
        } else {
            el.classList.remove('show');
            el.style.display = 'none';
            el.setAttribute('aria-hidden', 'true');
            document.body.classList.remove('modal-open');
            document.querySelectorAll('.modal-backdrop').forEach(function (b) { b.parentNode && b.parentNode.removeChild(b); });
        }
    }

    // ── GET JSON helper (GetRun is HttpGet) ───────────────────
    function getJson(url) {
        return fetch(url, {
            method: 'GET',
            headers: { 'RequestVerificationToken': window.token ? window.token() : '' }
        }).then(function (r) { return r.json(); });
    }

    // ── Init ─────────────────────────────────────────────────
    document.addEventListener('DOMContentLoaded', function () {
        cfg = window.AeoCrStudioConfig || {};
        loadRun();
        loadInsights(cfg.originalBody || '');
        bindViewTabs();
        bindSidebarTabs();
        bindVariantChips();
        bindGenerateBtn();
        bindPublish();
        bindApplyModal();
        bindModalDismissButtons();
        bindFlagBulkBtns();
        bindUndoBtn();
        bindKeyboard();
        bindKeysBtn();
        bindRefreshInsightsBtn();
        updateWordCount(cfg.originalBody || '');
        updateProgress();
    });

    // ── Load run data ─────────────────────────────────────────
    function loadRun() {
        getJson(cfg.getRunUrl + '?runId=' + cfg.runId)
            .then(function (res) {
                var flags = asArray(prop(res, 'flags'));
                state.flags = flags;
                renderFlagList(flags);
                updateBadge('tab-flags-badge', flags.length);
                updateProgress();
                var diffHtml = prop(res, 'diffHtml');
                if (diffHtml) {
                    var diffEl = document.getElementById('studio-diff-html');
                    if (diffEl) diffEl.innerHTML = diffHtml;
                }
            })
            .catch(function () {
                showAeoCrToast('error', 'Failed to load run data.');
            });
    }

    // ── Flag list ─────────────────────────────────────────────
    function renderFlagList(flags) {
        var list = document.getElementById('studio-flag-list');
        if (!list) return;

        if (!flags || flags.length === 0) {
            list.innerHTML = '<div class="aeocr-empty text-muted"><span class="aeocr-empty-icon">✅</span>No flags found for this run.</div>';
            return;
        }

        var parts = [];
        flags.forEach(function (f, i) {
            var phrase    = prop(f, 'phrase') || '(no phrase)';
            var category  = prop(f, 'category') || '';
            var decision  = prop(f, 'decision') || '';
            var suggestion = prop(f, 'editedSuggestion') || prop(f, 'suggestion') || '';
            var qScore    = parseInt(prop(f, 'qualityScore') || 0, 10);
            var scoreBand = qScore < 50 ? 'critical' : qScore < 75 ? 'watch' : 'healthy';
            var activeClass = (i === state.currentFlagIdx) ? ' active' : '';
            var decClass    = decision ? (' ' + decision.toLowerCase()) : '';

            var html = '<div class="aeocr-card aeocr-flag-item' + activeClass + decClass + '" data-idx="' + i + '" data-id="' + escapeHtml(String(prop(f, 'id') || '')) + '">';
            html += '<div class="aeocr-flag-card-head">';
            if (category) html += '<span class="aeocr-flag">' + escapeHtml(category) + '</span>';
            if (qScore > 0) html += '<span class="aeocr-score aeocr-score--' + scoreBand + '" title="Quality score">Q:' + qScore + '</span>';
            html += '</div>';
            html += '<div class="aeocr-flag-phrase">' + escapeHtml(phrase) + '</div>';
            if (suggestion) {
                var short = suggestion.length > 60 ? suggestion.substring(0, 60) + '…' : suggestion;
                html += '<div class="small text-muted mb-1" style="font-style:italic">"' + escapeHtml(short) + '"</div>';
            }
            html += decisionBadge(decision);
            html += '<div class="aeocr-flag-btns mt-1">';
            html += '<button type="button" class="aeocr-flag-btn accept" data-idx="' + i + '">✓ Accept</button>';
            html += '<button type="button" class="aeocr-flag-btn reject" data-idx="' + i + '">✗ Reject</button>';
            html += '<button type="button" class="aeocr-flag-btn edit" data-idx="' + i + '">Edit</button>';
            html += '</div>';
            html += '</div>';
            parts.push(html);
        });

        list.innerHTML = parts.join('');

        list.querySelectorAll('.aeocr-flag-item').forEach(function (el) {
            el.addEventListener('click', function (e) {
                if (e.target.closest('.aeocr-flag-btns')) return;
                selectFlag(parseInt(el.getAttribute('data-idx'), 10));
            });
        });

        list.querySelectorAll('.aeocr-flag-btn.accept').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                decideFlag(parseInt(btn.getAttribute('data-idx'), 10), 'Accepted');
            });
        });

        list.querySelectorAll('.aeocr-flag-btn.reject').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                decideFlag(parseInt(btn.getAttribute('data-idx'), 10), 'Rejected');
            });
        });

        list.querySelectorAll('.aeocr-flag-btn.edit').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                openEditModal(parseInt(btn.getAttribute('data-idx'), 10));
            });
        });
    }

    function decisionBadge(decision) {
        if (!decision) return '<span class="aeocr-pill aeocr-pill--pending">Pending</span>';
        var cls = decision.toLowerCase();
        if (decision === 'Accepted') return '<span class="aeocr-pill aeocr-pill--accepted">✓ Accepted</span>';
        if (decision === 'Rejected') return '<span class="aeocr-pill aeocr-pill--rejected">✗ Rejected</span>';
        return '<span class="aeocr-pill aeocr-pill--' + cls + '">' + escapeHtml(decision) + '</span>';
    }

    function selectFlag(idx) {
        state.currentFlagIdx = idx;
        document.querySelectorAll('.aeocr-flag-item').forEach(function (el) {
            el.classList.toggle('active', parseInt(el.getAttribute('data-idx'), 10) === idx);
        });
        var activeEl = document.querySelector('.aeocr-flag-item.active');
        if (activeEl) activeEl.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
        if (state.activeView === 'pane-side') populateSideBySide();
    }

    function decideFlag(idx, decision) {
        var flag = state.flags[idx];
        if (!flag) return;
        var flagId = prop(flag, 'id');
        var prevDecision = prop(flag, 'decision') || '';

        state.undoStack.push({ flagId: flagId, idx: idx, decision: prevDecision });
        flag.decision = decision;

        var item = document.querySelector('.aeocr-flag-item[data-idx="' + idx + '"]');
        if (item) {
            item.className = 'aeocr-card aeocr-flag-item ' + decision.toLowerCase();
            var statusEl = item.querySelector('.aeocr-pill');
            if (statusEl) statusEl.outerHTML = decisionBadge(decision);
        }

        postJson(cfg.updateFlagUrl, { flagId: flagId, decision: decision })
            .catch(function () { showAeoCrToast('error', 'Failed to save decision.'); });

        updateProgress();
        updateUndoBtn();
    }

    function openEditModal(idx) {
        var flag = state.flags[idx];
        if (!flag) return;
        var suggestion = prop(flag, 'editedSuggestion') || prop(flag, 'suggestion') || '';
        var newSug = window.prompt('Edit suggestion for "' + (prop(flag, 'phrase') || '') + '":', suggestion);
        if (newSug === null) return;

        var flagId = prop(flag, 'id');
        flag.editedSuggestion = newSug;
        flag.decision = 'Accepted';

        postJson(cfg.updateFlagUrl, { flagId: flagId, decision: 'Accepted', suggestionOverride: newSug })
            .then(function () {
                renderFlagList(state.flags);
                updateProgress();
            })
            .catch(function () { showAeoCrToast('error', 'Failed to save suggestion.'); });
    }

    // ── Progress strip ────────────────────────────────────────
    function updateProgress() {
        var flags    = state.flags;
        var accepted = flags.filter(function (f) { return prop(f, 'decision') === 'Accepted'; }).length;
        var rejected = flags.filter(function (f) { return prop(f, 'decision') === 'Rejected'; }).length;
        var reviewed = accepted + rejected;
        var total    = flags.length || cfg.flagsCount || 0;
        var pending  = total - reviewed;
        var pct      = total > 0 ? Math.round(reviewed / total * 100) : 0;

        setText('strip-reviewed', reviewed);
        setText('strip-total',    total);
        setText('strip-accepted', accepted);
        setText('strip-rejected', rejected);
        setText('strip-pending',  pending);

        var bar = document.getElementById('strip-bar');
        if (bar) bar.style.width = pct + '%';
    }

    // ── Bulk accept / reject ───────────────────────────────────
    function bindFlagBulkBtns() {
        ['flag-accept-all', 'flag-accept-all-2'].forEach(function (id) {
            var btn = document.getElementById(id);
            if (btn) btn.addEventListener('click', function () { bulkDecide('Accepted'); });
        });
        ['flag-reject-all', 'flag-reject-all-2'].forEach(function (id) {
            var btn = document.getElementById(id);
            if (btn) btn.addEventListener('click', function () { bulkDecide('Rejected'); });
        });
    }

    function bulkDecide(decision) {
        state.flags.forEach(function (f, idx) {
            if (!prop(f, 'decision')) decideFlag(idx, decision);
        });
    }

    // ── Undo ──────────────────────────────────────────────────
    function bindUndoBtn() {
        var btn = document.getElementById('studio-undo-btn');
        if (btn) btn.addEventListener('click', doUndo);
    }

    function doUndo() {
        if (state.undoStack.length === 0) return;
        var item = state.undoStack.pop();
        state.flags[item.idx].decision = item.decision || '';
        renderFlagList(state.flags);
        postJson(cfg.undoUrl, { flagId: item.flagId, previousDecision: item.decision || '' })
            .catch(function () {});
        updateProgress();
        updateUndoBtn();
    }

    function updateUndoBtn() {
        var btn = document.getElementById('studio-undo-btn');
        if (btn) btn.disabled = state.undoStack.length === 0;
    }

    // ── View tabs ─────────────────────────────────────────────
    function bindViewTabs() {
        document.querySelectorAll('.aeocr-view-tab').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var paneId = btn.getAttribute('data-pane');
                document.querySelectorAll('.aeocr-view-tab').forEach(function (b) {
                    b.classList.toggle('active', b === btn);
                    b.classList.toggle('is-active', b === btn);
                });
                switchViewPane(paneId);
            });
        });
    }

    function switchViewPane(paneId) {
        state.activeView = paneId;
        document.querySelectorAll('.aeocr-content-pane').forEach(function (p) {
            p.classList.toggle('active', p.id === paneId);
        });
        if (paneId === 'pane-side') populateSideBySide();
    }

    function populateSideBySide() {
        var origEl = document.getElementById('studio-side-original');
        var sugEl  = document.getElementById('studio-side-suggested');
        if (!origEl || !sugEl) return;

        origEl.innerHTML = cfg.originalBody || '';

        if (state.selectedVariant) {
            sugEl.innerHTML = state.selectedVariant.body || cfg.originalBody || '';
        } else {
            var flag = state.flags[state.currentFlagIdx];
            if (flag) {
                var phrase  = prop(flag, 'phrase') || '';
                var replace = prop(flag, 'editedSuggestion') || prop(flag, 'suggestion') || phrase;
                sugEl.innerHTML = (cfg.originalBody || '').split(phrase).join(
                    '<mark style="background:#bbf7d0;border-radius:2px">' + replace + '</mark>'
                );
            } else {
                sugEl.innerHTML = cfg.originalBody || '';
            }
        }
    }

    // ── Sidebar tabs ──────────────────────────────────────────
    function bindSidebarTabs() {
        document.querySelectorAll('.aeocr-sidebar-tab').forEach(function (btn) {
            btn.addEventListener('click', function () {
                switchSidebarTab(btn.getAttribute('data-tab'));
            });
        });
    }

    function switchSidebarTab(tabId) {
        document.querySelectorAll('.aeocr-sidebar-tab').forEach(function (btn) {
            btn.classList.toggle('active', btn.getAttribute('data-tab') === tabId);
        });
        document.querySelectorAll('.aeocr-sidebar-panel').forEach(function (panel) {
            panel.classList.toggle('active', panel.id === tabId);
        });
    }

    // ── Variant chips ──────────────────────────────────────────
    function bindVariantChips() {
        document.querySelectorAll('#variant-type-chips .aeocr-variant-chip').forEach(function (chip) {
            chip.setAttribute('role', 'button');
            chip.setAttribute('tabindex', '0');
            chip.addEventListener('click', function (e) {
                e.preventDefault();
                var cb = chip.querySelector('input[type="checkbox"]');
                if (!cb) return;
                cb.checked = !cb.checked;
                updateVariantChipState();
            });
            chip.addEventListener('keydown', function (e) {
                if (e.key !== 'Enter' && e.key !== ' ') return;
                e.preventDefault();
                chip.click();
            });
        });
        updateVariantChipState();
    }

    function getSelectedVariantTypes() {
        var types = [];
        document.querySelectorAll('#variant-type-chips input[type="checkbox"]:checked').forEach(function (cb) {
            types.push(cb.value);
        });
        return types;
    }

    function updateVariantChipState() {
        var selected = 0;
        document.querySelectorAll('#variant-type-chips .aeocr-variant-chip').forEach(function (chip) {
            var cb = chip.querySelector('input[type="checkbox"]');
            var on = !!(cb && cb.checked);
            if (on) selected++;
            chip.classList.toggle('checked', on);
            chip.classList.toggle('active', on);
            chip.setAttribute('aria-pressed', on ? 'true' : 'false');
        });

        var btn = document.getElementById('studio-generate-btn');
        if (btn && !state.generating) {
            btn.innerHTML = '<i class="fas fa-magic"></i> Generate' + (selected ? ' ' + selected : '');
            btn.title = selected
                ? 'Generate ' + selected + ' focused variant' + (selected === 1 ? '' : 's')
                : 'Select at least one variant type';
        }
    }

    // ── Generate variants ─────────────────────────────────────
    function asBool(value) {
        return value === true || value === 'true' || value === 'True';
    }

    function asArray(value) {
        return Array.isArray(value) ? value : [];
    }

    function normaliseScore(score) {
        score = score || {};
        return {
            seo: parseInt(prop(score, 'seo') || 0, 10),
            readability: parseInt(prop(score, 'readability') || 0, 10),
            aeo: parseInt(prop(score, 'aeo') || 0, 10),
            conversion: parseInt(prop(score, 'conversion') || 0, 10),
            brand: parseInt(prop(score, 'brand') || 0, 10),
            overall: parseInt(prop(score, 'overall') || 0, 10)
        };
    }

    function normaliseVariant(v) {
        var variantType = (prop(v, 'variantType') || 'variant').toLowerCase();
        var score = normaliseScore(prop(v, 'score'));
        if (!score.overall)
            score.overall = Math.round((score.seo + score.readability + score.aeo + score.conversion + score.brand) / 5);
        return {
            variantType: variantType,
            label: prop(v, 'label') || variantType,
            description: prop(v, 'description') || '',
            body: prop(v, 'body') || '',
            rationale: prop(v, 'rationale') || '',
            keyChanges: asArray(prop(v, 'keyChanges')),
            score: score
        };
    }

    function bindGenerateBtn() {
        var btn = document.getElementById('studio-generate-btn');
        if (btn) btn.addEventListener('click', generateVariants);
    }

    function generateVariants() {
        if (state.generating) return;
        state.generating = true;

        var types  = getSelectedVariantTypes();
        if (types.length === 0) {
            state.generating = false;
            showAeoCrToast('warning', 'Select at least one variant type.');
            updateVariantChipState();
            return;
        }
        var tone   = (document.getElementById('studio-tone')  || {}).value || cfg.tone;
        var style  = (document.getElementById('studio-style') || {}).value || cfg.stylePreset;
        var level  = (document.getElementById('studio-level') || {}).value || cfg.readingLevel;
        var btn    = document.getElementById('studio-generate-btn');

        if (btn) { btn.disabled = true; btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Generating…'; }

        showVariantSkeletons(types.length);
        switchSidebarTab('tab-variants');

        postJson(cfg.generateVariantsUrl, {
            runId: cfg.runId,
            variantTypes: types,
            tone: tone,
            style: style,
            readingLevel: level
        })
        .then(function (res) {
            state.generating = false;
            if (btn) { btn.disabled = false; btn.innerHTML = '<i class="fas fa-magic"></i> Generate'; }

            if (!res || !asBool(prop(res, 'success'))) {
                var message = (res && prop(res, 'error')) || 'Failed to generate variants.';
                showAeoCrToast('error', message);
                clearVariantCards(message);
                return;
            }

            var variants = asArray(prop(res, 'variants')).map(normaliseVariant);
            state.variants = variants;
            renderVariantCards(variants);
            previewBestVariant(variants);
        })
        .catch(function (ex) {
            state.generating = false;
            if (btn) { btn.disabled = false; btn.innerHTML = '<i class="fas fa-magic"></i> Generate'; }
            showAeoCrToast('error', 'Generation error: ' + (ex && ex.message ? ex.message : 'unknown'));
            clearVariantCards(ex && ex.message ? ex.message : 'Generation failed.');
        });
    }

    function showVariantSkeletons(count) {
        var container = document.getElementById('studio-variant-cards');
        if (!container) return;
        var html = '';
        for (var i = 0; i < count; i++) {
            html += '<div class="aeocr-variant-card loading aeocr-skeleton" style="min-height:90px">';
            html += '<div class="aeocr-variant-card-header"><div class="aeocr-skel-line short" style="height:10px;margin:0"></div></div>';
            html += '<div class="aeocr-card-body p-3"><div class="aeocr-skel-line wide"></div><div class="aeocr-skel-line med"></div></div>';
            html += '</div>';
        }
        container.innerHTML = html;
    }

    function clearVariantCards(message) {
        var c = document.getElementById('studio-variant-cards');
        if (c) c.innerHTML = '<div class="aeocr-empty text-muted"><span class="aeocr-empty-icon"><i class="fas fa-exclamation-circle"></i></span><strong>Generation did not complete.</strong><br><span>' + escapeHtml(message || 'Click Generate to try again.') + '</span></div>';
    }

    function renderVariantCards(variants) {
        var container = document.getElementById('studio-variant-cards');
        if (!container) return;

        if (!variants || variants.length === 0) {
            container.innerHTML = '<div class="aeocr-empty text-muted">No variants returned. Try again.</div>';
            return;
        }

        var parts = [];
        variants.forEach(function (v, i) {
            var vt      = v.variantType || 'variant';
            var label   = v.label || vt;
            var desc    = v.description || '';
            var overall = (v.score && v.score.overall != null) ? v.score.overall : '—';
            var changes = v.keyChanges || [];

            var html = '<div class="aeocr-variant-card aeocr-fade-in" data-idx="' + i + '">';
            html += '<div class="aeocr-variant-card-header">';
            html += '<span class="aeocr-variant-pill ' + escapeHtml(vt) + '">' + variantIconMarkup(vt) + ' ' + escapeHtml(label) + '</span>';
            html += '<span class="aeocr-variant-mini-score">' + overall + '</span>';
            html += '</div>';
            html += '<div class="aeocr-variant-desc">' + escapeHtml(desc) + '</div>';

            if (changes.length > 0) {
                html += '<div class="aeocr-variant-key-changes">';
                changes.slice(0, 3).forEach(function (c) {
                    html += '<span class="aeocr-change-tag">✓ ' + escapeHtml(c) + '</span>';
                });
                html += '</div>';
            }

            html += '<div class="aeocr-variant-actions">';
            html += '<button type="button" class="aeocr-btn aeocr-btn-sm variant-preview-btn" data-idx="' + i + '">Preview</button>';
            html += '<button type="button" class="aeocr-btn aeocr-btn-sm aeocr-btn-primary variant-apply-btn" data-idx="' + i + '">Apply &amp; Publish</button>';
            html += '</div>';
            html += '</div>';
            parts.push(html);
        });

        container.innerHTML = parts.join('');

        container.querySelectorAll('.aeocr-variant-card').forEach(function (card) {
            card.addEventListener('click', function (e) {
                if (e.target.closest('.aeocr-variant-actions')) return;
                previewVariant(parseInt(card.getAttribute('data-idx'), 10));
            });
        });

        container.querySelectorAll('.variant-preview-btn').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                previewVariant(parseInt(btn.getAttribute('data-idx'), 10));
            });
        });

        container.querySelectorAll('.variant-apply-btn').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                openApplyModal(parseInt(btn.getAttribute('data-idx'), 10));
            });
        });
    }

    function previewBestVariant(variants) {
        if (!variants || variants.length === 0) return;
        var bestIdx = 0;
        var bestScore = -1;
        variants.forEach(function (v, i) {
            var score = v && v.score ? (v.score.overall || 0) : 0;
            if (score > bestScore) {
                bestScore = score;
                bestIdx = i;
            }
        });
        previewVariant(bestIdx);
    }

    function variantIconMarkup(vt) {
        var map = {
            seo: '<i class="fas fa-search"></i>',
            readability: '<i class="fas fa-book-open"></i>',
            aeo: '<i class="fas fa-robot"></i>',
            conversion: '<i class="fas fa-bullseye"></i>',
            brand: '<i class="fas fa-sparkles"></i>'
        };
        return map[vt] || '<i class="fas fa-pen"></i>';
    }

    function variantIcon(vt) {
        var map = { seo: '🔍', readability: '📖', aeo: '🤖', conversion: '🎯', brand: '✨' };
        return map[vt] || '📝';
    }

    function previewVariant(idx) {
        idx = parseInt(idx, 10);
        if (isNaN(idx)) return;
        var v = state.variants[idx];
        if (!v) return;

        state.selectedVariant = v;

        document.querySelectorAll('.aeocr-variant-card').forEach(function (c) {
            c.classList.toggle('selected', parseInt(c.getAttribute('data-idx'), 10) === idx);
        });

        var previewEl = document.getElementById('studio-preview-html');
        if (previewEl) {
            previewEl.innerHTML = v.body || '<div class="aeocr-empty text-muted">This variant did not include previewable content.</div>';
            previewEl.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
        }

        if (v.score) updateScoreRings(v.score, v.label || v.variantType);

        // Switch to preview pane
        switchViewPane('pane-preview');
        document.querySelectorAll('.aeocr-view-tab').forEach(function (btn) {
            var on = btn.getAttribute('data-pane') === 'pane-preview';
            btn.classList.toggle('active', on);
            btn.classList.toggle('is-active', on);
        });

        loadInsights(v.body || '');
        updateWordCount(v.body || '');
        if (!v.body) showAeoCrToast('warning', 'Variant preview is empty.');
    }

    // ── Score rings ───────────────────────────────────────────
    function updateScoreRings(score, label) {
        var dims = ['seo', 'readability', 'aeo', 'conversion', 'brand', 'overall'];

        dims.forEach(function (dim) {
            var val = dim === 'overall'
                ? (score.overall != null ? score.overall : Math.round((score.seo + score.readability + score.aeo + score.conversion + score.brand) / 5))
                : (score[dim] != null ? score[dim] : 0);

            var valEl = document.getElementById('score-' + dim + '-val');
            if (valEl) animateNumber(valEl, parseInt(valEl.textContent || '0', 10), val, 500);

            var ring = document.querySelector('.aeocr-score-ring[data-dim="' + dim + '"] .ring-fill');
            if (ring) ring.style.strokeDashoffset = (RING_CIRC * (1 - val / 100)).toFixed(1);
        });

        var overallEl = document.getElementById('score-overall-val');
        if (overallEl) {
            var ov = score.overall != null ? score.overall
                : Math.round((score.seo + score.readability + score.aeo + score.conversion + score.brand) / 5);
            animateNumber(overallEl, parseInt(overallEl.textContent || '0', 10), ov, 600);
        }

        var labelEl = document.getElementById('score-variant-label');
        if (labelEl) labelEl.textContent = label || 'Selected variant';
    }

    function animateNumber(el, from, to, duration) {
        var start = null;
        function step(ts) {
            if (!start) start = ts;
            var prog = Math.min((ts - start) / duration, 1);
            el.textContent = Math.round(from + (to - from) * prog);
            if (prog < 1) requestAnimationFrame(step);
        }
        requestAnimationFrame(step);
    }

    // ── Insights ──────────────────────────────────────────────
    function bindRefreshInsightsBtn() {
        var btn = document.getElementById('studio-refresh-insights');
        if (!btn) return;
        btn.addEventListener('click', function () {
            var body = state.selectedVariant ? state.selectedVariant.body : (cfg.originalBody || '');
            loadInsights(body);
        });
    }

    function loadInsights(html) {
        var container = document.getElementById('studio-insights-list');
        if (!container) return;
        container.innerHTML = '<div class="aeocr-empty text-muted small">Analysing…</div>';

        postJson(cfg.scoreContentUrl, { html: html })
            .then(function (res) {
                var insights = asArray(res && prop(res, 'insights'));

                if (insights.length === 0) {
                    container.innerHTML = '<div class="aeocr-empty text-muted small">No issues detected — content looks good.</div>';
                } else {
                    var parts = [];
                    insights.forEach(function (ins) {
                        var severity = prop(ins, 'severity') || 'info';
                        var icon = severityIcon(severity);
                        var html2 = '<div class="aeocr-insight-item ' + escapeHtml(severity) + '">';
                        html2 += '<span class="aeocr-insight-icon">' + icon + '</span>';
                        html2 += '<div><div>' + escapeHtml(prop(ins, 'message') || '') + '</div>';
                        if (prop(ins, 'tip')) html2 += '<div class="aeocr-insight-tip">' + escapeHtml(prop(ins, 'tip')) + '</div>';
                        html2 += '</div></div>';
                        parts.push(html2);
                    });
                    container.innerHTML = parts.join('');
                }

                if (res && prop(res, 'score')) {
                    updateScoreRings(normaliseScore(prop(res, 'score')), state.selectedVariant ? (state.selectedVariant.label || '') : 'Current');
                }
            })
            .catch(function () {
                container.innerHTML = '<div class="aeocr-empty text-muted small">Could not load insights.</div>';
            });
    }

    function severityIcon(severity) {
        return { error: '🔴', warning: '🟡', info: 'ℹ️', success: '✅' }[severity] || '•';
    }

    // ── Publish (flag-level) ───────────────────────────────────
    function bindPublish() {
        var btn = document.getElementById('studio-publish-btn');
        if (btn) btn.addEventListener('click', openPublishModal);

        var confirmBtn = document.getElementById('pub-confirm-btn');
        if (confirmBtn) confirmBtn.addEventListener('click', doPublish);
    }

    function openPublishModal() {
        var accepted = state.flags.filter(function (f) { return prop(f, 'decision') === 'Accepted'; }).length;
        var rejected = state.flags.filter(function (f) { return prop(f, 'decision') === 'Rejected'; }).length;
        var pending  = state.flags.length - accepted - rejected;

        var summary = document.getElementById('pub-summary');
        if (summary) {
            summary.innerHTML =
                '<div class="variant-label mb-1">Publish accepted flag suggestions</div>' +
                '<div class="text-muted">' +
                '<strong class="text-success">' + accepted + '</strong> accepted &nbsp;·&nbsp; ' +
                '<strong class="text-danger">' + rejected + '</strong> rejected &nbsp;·&nbsp; ' +
                '<strong>' + pending + '</strong> pending' +
                '</div>';
        }
        showModal('studio-publish-modal');
    }

    function doPublish() {
        if (state.publishing) return;
        state.publishing = true;

        var btn = document.getElementById('pub-confirm-btn');
        if (btn) { btn.disabled = true; btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Publishing…'; }

        var notesEl   = document.getElementById('pub-run-notes');
        var addNoteEl = document.getElementById('pub-add-note');
        var bumpEl    = document.getElementById('pub-bump-date');

        postJson(cfg.publishUrl, {
            runId:             cfg.runId,
            runNotes:          notesEl   ? notesEl.value   : '',
            addUpdatedNote:    addNoteEl ? addNoteEl.checked : true,
            updateContentDate: bumpEl    ? bumpEl.checked   : true
        })
        .then(function (res) {
            state.publishing = false;
            if (btn) { btn.disabled = false; btn.innerHTML = '<i class="fas fa-cloud-upload-alt"></i> Publish now'; }
            hideModal('studio-publish-modal');

            if (!res || !asBool(prop(res, 'success'))) {
                showAeoCrToast('error', 'Publish failed. Please try again.');
                return;
            }
            showAeoCrToast('success', 'Changes published successfully!');
            setTimeout(function () { window.location.href = cfg.dashboardUrl; }, 1200);
        })
        .catch(function () {
            state.publishing = false;
            if (btn) { btn.disabled = false; btn.innerHTML = '<i class="fas fa-cloud-upload-alt"></i> Publish now'; }
            hideModal('studio-publish-modal');
            showAeoCrToast('error', 'Publish failed. Please try again.');
        });
    }

    // ── Apply variant modal ────────────────────────────────────
    function bindApplyModal() {
        var confirmBtn = document.getElementById('apply-confirm-btn');
        if (confirmBtn) confirmBtn.addEventListener('click', doApplyVariant);
    }

    function bindModalDismissButtons() {
        document.querySelectorAll('[data-bs-dismiss="modal"], [data-dismiss="modal"]').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                var modal = btn.closest('.modal');
                if (!modal || !modal.id) return;
                e.preventDefault();
                hideModal(modal.id);
            });
        });
    }

    function openApplyModal(idx) {
        var v = state.variants[idx];
        if (!v) return;
        state.pendingVariantIdx = idx;

        var summary = document.getElementById('apply-summary');
        if (summary) {
            var score = v.score || {};
            summary.innerHTML =
                '<div class="variant-label">' + variantIconMarkup(v.variantType) + ' ' + escapeHtml(v.label || v.variantType) + '</div>' +
                '<div class="text-muted small mb-2">' + escapeHtml(v.description || '') + '</div>' +
                '<div class="aeocr-score-comparison">' +
                scoreDimHtml('SEO', score.seo) +
                scoreDimHtml('Read', score.readability) +
                scoreDimHtml('AEO', score.aeo) +
                scoreDimHtml('Conv', score.conversion) +
                scoreDimHtml('Brand', score.brand) +
                '</div>';
        }
        showModal('studio-apply-modal');
    }

    function scoreDimHtml(label, val) {
        return '<div class="aeocr-score-dim">' +
            '<div class="aeocr-score-dim-value">' + (val != null ? val : '—') + '</div>' +
            '<div class="aeocr-score-dim-label">' + label + '</div>' +
            '</div>';
    }

    function doApplyVariant() {
        var idx = state.pendingVariantIdx;
        var v   = state.variants[idx];
        if (!v || state.applyingVariant) return;
        state.applyingVariant = true;

        var btn = document.getElementById('apply-confirm-btn');
        if (btn) { btn.disabled = true; btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Applying…'; }

        var notesEl  = document.getElementById('apply-notes');
        var addEl    = document.getElementById('apply-add-note');
        var bumpEl   = document.getElementById('apply-bump-date');

        postJson(cfg.applyVariantUrl, {
            runId:          cfg.runId,
            body:           v.body || '',
            runNotes:       notesEl ? notesEl.value : '',
            addUpdatedNote: addEl   ? addEl.checked   : true,
            bumpDate:       bumpEl  ? bumpEl.checked  : true
        })
        .then(function (res) {
            state.applyingVariant = false;
            if (btn) { btn.disabled = false; btn.innerHTML = '<i class="fas fa-check"></i> Apply & Publish'; }
            hideModal('studio-apply-modal');

            if (!res || !asBool(prop(res, 'success'))) {
                showAeoCrToast('error', prop(res, 'error') || 'Apply failed. Please try again.');
                return;
            }
            showAeoCrToast('success', 'Variant applied and published!');
            setTimeout(function () { window.location.href = cfg.dashboardUrl; }, 1200);
        })
        .catch(function (ex) {
            state.applyingVariant = false;
            if (btn) { btn.disabled = false; btn.innerHTML = '<i class="fas fa-check"></i> Apply & Publish'; }
            hideModal('studio-apply-modal');
            var message = (ex && ex.data && prop(ex.data, 'error')) || (ex && ex.message) || 'Apply failed. Please try again.';
            showAeoCrToast('error', message);
        });
    }

    // ── Quick-edit floating toolbar ───────────────────────────
    document.addEventListener('DOMContentLoaded', function () {
        initQuickToolbar();
    });

    function initQuickToolbar() {
        var toolbar = document.getElementById('aeocr-quick-toolbar');
        if (!toolbar) return;

        document.addEventListener('mouseup', function (e) {
            if (toolbar.contains(e.target)) return;

            var sel = window.getSelection();
            if (!sel || sel.isCollapsed || !sel.toString().trim()) {
                toolbar.classList.remove('visible');
                return;
            }

            var range     = sel.getRangeAt(0);
            var container = range.commonAncestorContainer;
            var node      = container.nodeType === 3 ? container.parentElement : container;
            var pane      = node.closest('#pane-diff, #pane-original, #pane-preview');
            if (!pane) { toolbar.classList.remove('visible'); return; }

            var rect   = range.getBoundingClientRect();
            var left   = rect.left + window.scrollX + rect.width / 2 - 180;
            var top    = rect.top  + window.scrollY - 46;
            toolbar.style.left = Math.max(8, left) + 'px';
            toolbar.style.top  = Math.max(8, top)  + 'px';
            toolbar.classList.add('visible');
        });

        document.addEventListener('mousedown', function (e) {
            if (!toolbar.contains(e.target)) toolbar.classList.remove('visible');
        });

        toolbar.querySelectorAll('.aeocr-quick-btn').forEach(function (btn) {
            btn.addEventListener('mousedown', function (e) { e.preventDefault(); });
            btn.addEventListener('click', function () {
                var action = btn.getAttribute('data-action');
                var sel    = window.getSelection();
                if (!sel || !sel.toString().trim()) return;

                var selectedText = sel.toString();
                var range = sel.getRangeAt(0);

                btn.disabled = true;
                var orig = btn.textContent;
                btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i>';

                var tone = (document.getElementById('studio-tone') || {}).value || cfg.tone;

                postJson(cfg.quickEditUrl, { text: selectedText, action: action, tone: tone })
                    .then(function (res) {
                        btn.disabled = false;
                        btn.textContent = orig;
                        toolbar.classList.remove('visible');

                        if (!res || !asBool(prop(res, 'success')) || !prop(res, 'result')) {
                            showAeoCrToast('error', 'Quick edit failed.');
                            return;
                        }

                        // Replace selected text in the DOM
                        var sel2 = window.getSelection();
                        if (sel2 && !sel2.isCollapsed) {
                            var r = sel2.getRangeAt(0);
                            r.deleteContents();
                            r.insertNode(document.createTextNode(prop(res, 'result')));
                            sel2.removeAllRanges();
                        }
                        showAeoCrToast('success', 'Text updated.');
                    })
                    .catch(function () {
                        btn.disabled = false;
                        btn.textContent = orig;
                        toolbar.classList.remove('visible');
                        showAeoCrToast('error', 'Quick edit failed.');
                    });
            });
        });
    }

    // ── Keyboard shortcuts ─────────────────────────────────────
    function bindKeyboard() {
        document.addEventListener('keydown', function (e) {
            var tag = document.activeElement && document.activeElement.tagName;
            if (tag === 'INPUT' || tag === 'TEXTAREA' || (document.activeElement && document.activeElement.isContentEditable)) return;

            if (e.key === 'j' || e.key === 'ArrowDown') { e.preventDefault(); navigateFlag(1); }
            else if (e.key === 'k' || e.key === 'ArrowUp') { e.preventDefault(); navigateFlag(-1); }
            else if (e.key === 'a' && !e.ctrlKey && !e.metaKey) {
                e.preventDefault();
                if (state.currentFlagIdx >= 0) decideFlag(state.currentFlagIdx, 'Accepted');
            } else if (e.key === 'r' && !e.ctrlKey && !e.metaKey) {
                e.preventDefault();
                if (state.currentFlagIdx >= 0) decideFlag(state.currentFlagIdx, 'Rejected');
            } else if (e.key === 'e' && !e.ctrlKey && !e.metaKey) {
                e.preventDefault();
                if (state.currentFlagIdx >= 0) openEditModal(state.currentFlagIdx);
            } else if (e.key === 'u' && !e.ctrlKey && !e.metaKey) {
                e.preventDefault();
                doUndo();
            } else if (e.key === 'g' && !e.ctrlKey && !e.metaKey) {
                e.preventDefault();
                generateVariants();
            } else if (e.key >= '1' && e.key <= '5' && !e.ctrlKey) {
                var idx = parseInt(e.key, 10) - 1;
                if (state.variants[idx]) previewVariant(idx);
            } else if (e.key === '?') {
                showModal('studio-keys-modal');
            } else if (e.ctrlKey && e.key === 'Enter') {
                e.preventDefault();
                openPublishModal();
            } else if (e.key === 'Escape') {
                hideModal('studio-keys-modal');
                hideModal('studio-publish-modal');
                hideModal('studio-apply-modal');
                var toolbar = document.getElementById('aeocr-quick-toolbar');
                if (toolbar) toolbar.classList.remove('visible');
            }
        });
    }

    function navigateFlag(dir) {
        var len = state.flags.length;
        if (!len) return;
        var next = state.currentFlagIdx + dir;
        if (next < 0) next = len - 1;
        if (next >= len) next = 0;
        selectFlag(next);
        switchSidebarTab('tab-flags');
    }

    function bindKeysBtn() {
        var btn = document.getElementById('studio-keys-btn');
        if (btn) btn.addEventListener('click', function () { showModal('studio-keys-modal'); });
    }

    // ── Word count ────────────────────────────────────────────
    function updateWordCount(html) {
        var el = document.getElementById('studio-word-count');
        if (!el) return;
        var text  = html.replace(/<[^>]+>/g, ' ');
        var words = text.trim().split(/\s+/).filter(function (w) { return w.length > 0; });
        el.textContent = words.length + ' words';
    }

    // ── DOM helpers ───────────────────────────────────────────
    function setText(id, val) {
        var el = document.getElementById(id);
        if (el) el.textContent = val;
    }

    function updateBadge(id, val) {
        var el = document.getElementById(id);
        if (el) el.textContent = val;
    }

}());
