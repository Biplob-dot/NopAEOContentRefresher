// AEO Content Refresher — Review (Suggestion Studio)
(function () {
    'use strict';

    var cfg   = {};
    var state = {
        flags:        [],
        currentIndex: -1,
        undoStack:    []
    };

    function showModal(id) {
        var el = document.getElementById(id);
        if (!el) return;
        if (typeof $ !== 'undefined' && $.fn && $.fn.modal) { $(el).modal('show'); }
        else if (typeof bootstrap !== 'undefined' && bootstrap.Modal) { bootstrap.Modal.getOrCreateInstance(el).show(); }
    }
    function hideModal(id) {
        var el = document.getElementById(id);
        if (!el) return;
        if (typeof $ !== 'undefined' && $.fn && $.fn.modal) { $(el).modal('hide'); }
        else if (typeof bootstrap !== 'undefined' && bootstrap.Modal) { var m = bootstrap.Modal.getInstance(el); if (m) m.hide(); }
    }

    // ── Init ──────────────────────────────────────────────────────────────
    document.addEventListener('DOMContentLoaded', function () {
        cfg = window.AeoCrReviewConfig || {};
        loadRun();
        wireViewToggle();
        wireKeyboard();
        wirePublishModal();
        wireUndoBtn();
        wireAcceptRejectAll();
        wireKeyboardHelpBtn();
    });

    // ── Load run data ─────────────────────────────────────────────────────
    function loadRun() {
        fetch(cfg.getRunUrl + '?runId=' + cfg.runId)
            .then(function (r) { return r.json(); })
            .then(function (data) {
                state.flags = data.flags || data.Flags || [];
                renderFlagList();
                refreshProgress();
                var diffEl = document.getElementById('aeocr-diff-html');
                if (diffEl) {
                    removeSkeleton(diffEl);
                    if (data.diffHtml || data.DiffHtml) {
                        diffEl.innerHTML = data.diffHtml || data.DiffHtml;
                        wireInlineDiffClicks();
                    }
                }
                removeSkeleton(document.getElementById('aeocr-flag-list'));
                removeSkeleton(document.getElementById('aeocr-side-original'));
                removeSkeleton(document.getElementById('aeocr-side-suggested'));
                removeSkeleton(document.getElementById('aeocr-preview-content'));
            })
            .catch(function () {
                showAeoCrToast('error', 'Failed to load run data.');
            });
    }

    // ── Flag list (side panel) ────────────────────────────────────────────
    function renderFlagList() {
        var list = document.getElementById('aeocr-flag-list');
        if (!list) return;
        list.innerHTML = '';
        if (!state.flags.length) {
            list.innerHTML = '<div class="aeocr-empty-state text-muted p-3">No flags for this run.</div>';
            return;
        }
        state.flags.forEach(function (flag, idx) {
            var decision = prop(flag, 'decision') || 'pending';
            var card     = document.createElement('div');
            card.className = 'aeocr-flag-card' + (idx === state.currentIndex ? ' aeocr-flag-card--active' : '')
                + ' aeocr-flag-card--' + decision;
            card.dataset.idx = idx;
            card.innerHTML =
                '<div class="aeocr-flag-phrase">' + escapeHtml(prop(flag, 'phrase') || '(no phrase)') + '</div>'
                + '<div class="aeocr-flag-suggestion">' + escapeHtml(prop(flag, 'editedSuggestion') || prop(flag, 'suggestion') || '') + '</div>'
                + '<div class="aeocr-flag-actions">'
                + '<button type="button" class="btn btn-xs btn-outline-success aeocr-accept-flag" data-flag-id="' + prop(flag, 'id') + '" data-idx="' + idx + '">A Accept</button>'
                + '<button type="button" class="btn btn-xs btn-outline-danger aeocr-reject-flag ms-1" data-flag-id="' + prop(flag, 'id') + '" data-idx="' + idx + '">R Reject</button>'
                + '<button type="button" class="btn btn-xs btn-outline-secondary aeocr-edit-flag ms-1" data-flag-id="' + prop(flag, 'id') + '" data-idx="' + idx + '">E Edit</button>'
                + '<button type="button" class="btn btn-xs btn-outline-secondary aeocr-variant-flag ms-1" data-flag-id="' + prop(flag, 'id') + '" data-idx="' + idx + '">V Variants</button>'
                + '</div>'
                + (prop(flag, 'qualityScore') ? '<div class="aeocr-flag-score">Quality: ' + prop(flag, 'qualityScore') + '/100</div>' : '');
            list.appendChild(card);
        });

        list.querySelectorAll('.aeocr-accept-flag').forEach(function (btn) {
            btn.addEventListener('click', function () { setDecision(parseInt(this.dataset.idx, 10), 'accept'); });
        });
        list.querySelectorAll('.aeocr-reject-flag').forEach(function (btn) {
            btn.addEventListener('click', function () { setDecision(parseInt(this.dataset.idx, 10), 'reject'); });
        });
        list.querySelectorAll('.aeocr-edit-flag').forEach(function (btn) {
            btn.addEventListener('click', function () { openEditInline(parseInt(this.dataset.idx, 10)); });
        });
        list.querySelectorAll('.aeocr-variant-flag').forEach(function (btn) {
            btn.addEventListener('click', function () { openVariants(parseInt(this.dataset.idx, 10)); });
        });
        list.querySelectorAll('.aeocr-flag-card').forEach(function (card) {
            card.addEventListener('click', function (e) {
                if (e.target.closest('button')) return;
                navigateTo(parseInt(card.dataset.idx, 10));
            });
        });

        if (state.currentIndex < 0 && state.flags.length) navigateTo(0);
    }

    function setDecision(idx, decision, skipUndo) {
        var flag   = state.flags[idx];
        var flagId = prop(flag, 'id');
        var prev   = prop(flag, 'decision') || 'pending';
        if (!skipUndo) state.undoStack.push({ flagId: flagId, idx: idx, previousDecision: prev });
        flag.decision = decision;
        renderFlagList();
        refreshProgress();
        var undoBtn = document.getElementById('aeocr-undo-btn');
        if (undoBtn) undoBtn.disabled = state.undoStack.length === 0;

        postJson(cfg.updateFlagUrl, { FlagId: flagId, Decision: decision })
            .catch(function () { showAeoCrToast('error', 'Failed to save decision.'); });
    }

    function openEditInline(idx) {
        var flag   = state.flags[idx];
        var card   = document.querySelector('.aeocr-flag-card[data-idx="' + idx + '"]');
        if (!card) return;
        var current = prop(flag, 'editedSuggestion') || prop(flag, 'suggestion') || '';
        var sugEl = card.querySelector('.aeocr-flag-suggestion');
        if (!sugEl) return;
        sugEl.innerHTML =
            '<textarea class="form-control form-control-sm aeocr-edit-textarea" rows="3">' + escapeHtml(current) + '</textarea>'
            + '<button type="button" class="btn btn-xs btn-success mt-1 aeocr-edit-save">Save</button>'
            + '<button type="button" class="btn btn-xs btn-secondary mt-1 ms-1 aeocr-edit-cancel">Cancel</button>';
        sugEl.querySelector('.aeocr-edit-save').addEventListener('click', function () {
            var val = sugEl.querySelector('.aeocr-edit-textarea').value;
            flag.editedSuggestion = val;
            postJson(cfg.updateFlagUrl, { FlagId: prop(flag, 'id'), Decision: 'accept', SuggestionOverride: val })
                .then(function () { flag.decision = 'accept'; renderFlagList(); })
                .catch(function () { showAeoCrToast('error', 'Save failed.'); });
        });
        sugEl.querySelector('.aeocr-edit-cancel').addEventListener('click', function () { renderFlagList(); });
    }

    function openVariants(idx) {
        var flag   = state.flags[idx];
        var flagId = prop(flag, 'id');
        postJson(cfg.variantsUrl, { FlagId: flagId, Count: 3 })
            .then(function (res) {
                var variants = Array.isArray(res) ? res : (res.variants || res.Variants || []);
                if (!variants.length) { showAeoCrToast('info', 'No variants available.'); return; }
                var html = '<div class="aeocr-variants-overlay">';
                html += '<div class="aeocr-variants-box"><h6>Variants for flag #' + flagId + '</h6>';
                variants.forEach(function (v, vi) {
                    html += '<div class="aeocr-variant-card mb-2">'
                        + '<div class="small">' + escapeHtml(prop(v, 'suggestion')) + '</div>'
                        + '<button type="button" class="btn btn-xs btn-outline-success mt-1 aeocr-select-variant" data-variant-id="' + prop(v, 'id') + '" data-idx="' + idx + '">Use this</button>'
                        + '</div>';
                });
                html += '<button type="button" class="btn btn-sm btn-secondary mt-2 aeocr-close-variants">Close</button>';
                html += '</div></div>';
                var overlay = document.createElement('div');
                overlay.innerHTML = html;
                document.body.appendChild(overlay.firstChild);
                document.querySelector('.aeocr-close-variants').addEventListener('click', function () {
                    var ov = document.querySelector('.aeocr-variants-overlay');
                    if (ov) ov.remove();
                });
                document.querySelectorAll('.aeocr-select-variant').forEach(function (btn) {
                    btn.addEventListener('click', function () {
                        var variantId = parseInt(btn.dataset.variantId, 10);
                        var vidx      = parseInt(btn.dataset.idx, 10);
                        postJson(cfg.selectVariantUrl, { FlagId: flagId, VariantId: variantId })
                            .then(function (r) {
                                state.flags[vidx].editedSuggestion = prop(r, 'suggestion') || '';
                                state.flags[vidx].decision = 'accept';
                                var ov = document.querySelector('.aeocr-variants-overlay');
                                if (ov) ov.remove();
                                renderFlagList();
                                refreshProgress();
                            })
                            .catch(function () { showAeoCrToast('error', 'Variant select failed.'); });
                    });
                });
            })
            .catch(function () { showAeoCrToast('error', 'Failed to load variants.'); });
    }

    // ── Navigation ────────────────────────────────────────────────────────
    function navigateTo(idx) {
        if (idx < 0 || idx >= state.flags.length) return;
        state.currentIndex = idx;
        document.querySelectorAll('.aeocr-flag-card').forEach(function (c) {
            c.classList.toggle('aeocr-flag-card--active', parseInt(c.dataset.idx, 10) === idx);
        });
        var card = document.querySelector('.aeocr-flag-card[data-idx="' + idx + '"]');
        if (card) card.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
    }

    // ── Accept / Reject all ───────────────────────────────────────────────
    function wireAcceptRejectAll() {
        var acceptAll = document.getElementById('aeocr-accept-all');
        var rejectAll = document.getElementById('aeocr-reject-all');
        if (acceptAll) acceptAll.addEventListener('click', function () {
            state.flags.forEach(function (f, i) { if ((prop(f, 'decision') || 'pending') === 'pending') setDecision(i, 'accept'); });
        });
        if (rejectAll) rejectAll.addEventListener('click', function () {
            state.flags.forEach(function (f, i) { if ((prop(f, 'decision') || 'pending') === 'pending') setDecision(i, 'reject'); });
        });
    }

    // ── Progress strip ────────────────────────────────────────────────────
    function refreshProgress() {
        var accepted = state.flags.filter(function (f) { return prop(f, 'decision') === 'accept'; }).length;
        var rejected = state.flags.filter(function (f) { return prop(f, 'decision') === 'reject'; }).length;
        var reviewed = accepted + rejected;
        var pending  = state.flags.length - reviewed;
        setText('strip-reviewed', reviewed);
        setText('strip-accepted', accepted);
        setText('strip-rejected', rejected);
        setText('strip-pending',  pending || '—');
    }

    function setText(id, val) {
        var el = document.getElementById(id);
        if (el) el.textContent = val;
    }

    // ── Inline diff mark clicks ───────────────────────────────────────────
    function wireInlineDiffClicks() {
        document.querySelectorAll('mark.aeocr-edit').forEach(function (mark) {
            var accept = mark.querySelector('.aeocr-accept');
            var reject = mark.querySelector('.aeocr-reject');
            var flagId = parseInt(mark.dataset.flagId, 10);
            if (accept) accept.addEventListener('click', function (e) {
                e.preventDefault();
                var idx = state.flags.findIndex(function (f) { return prop(f, 'id') === flagId; });
                if (idx >= 0) setDecision(idx, 'accept');
                mark.classList.add('aeocr-mark--accepted');
            });
            if (reject) reject.addEventListener('click', function (e) {
                e.preventDefault();
                var idx = state.flags.findIndex(function (f) { return prop(f, 'id') === flagId; });
                if (idx >= 0) setDecision(idx, 'reject');
                mark.classList.add('aeocr-mark--rejected');
            });
        });
    }

    // ── View mode toggle ─────────────────────────────────────────────────
    function wireViewToggle() {
        var btns  = document.querySelectorAll('.aeocr-view-btn');
        var panes = document.querySelectorAll('.aeocr-view-pane');
        btns.forEach(function (btn) {
            btn.addEventListener('click', function () {
                btns.forEach(function (b) { b.classList.remove('active'); });
                this.classList.add('active');
                var mode = this.dataset.mode;
                panes.forEach(function (pane) {
                    var active = pane.id === 'pane-' + mode;
                    pane.classList.toggle('active', active);
                    pane.classList.toggle('d-none', !active);
                });
                if (mode === 'side') populateSideBySide();
                if (mode === 'preview') populatePreview();
            });
        });
    }

    function populateSideBySide() {
        var flag = state.flags[state.currentIndex];
        if (!flag) return;
        var orig = document.getElementById('aeocr-side-original');
        var sugg = document.getElementById('aeocr-side-suggested');
        if (orig) { removeSkeleton(orig); orig.textContent = prop(flag, 'phrase') || ''; }
        if (sugg) { removeSkeleton(sugg); sugg.textContent = prop(flag, 'editedSuggestion') || prop(flag, 'suggestion') || ''; }
    }

    function populatePreview() {
        var flag   = state.flags[state.currentIndex];
        var pane   = document.getElementById('aeocr-preview-content');
        if (!pane) return;
        removeSkeleton(pane);
        if (!flag) { pane.textContent = 'No flag selected.'; return; }
        pane.innerHTML = '<p class="text-muted small">Preview after accepting flag #' + prop(flag, 'id') + ':</p>'
            + '<blockquote>' + escapeHtml(prop(flag, 'editedSuggestion') || prop(flag, 'suggestion') || '') + '</blockquote>';
    }

    // ── Undo ─────────────────────────────────────────────────────────────
    function wireUndoBtn() {
        var btn = document.getElementById('aeocr-undo-btn');
        if (!btn) return;
        btn.addEventListener('click', doUndo);
    }

    function doUndo() {
        if (!state.undoStack.length) return;
        var entry = state.undoStack.pop();
        var flag  = state.flags[entry.idx];
        if (!flag) return;
        flag.decision = entry.previousDecision;
        renderFlagList();
        refreshProgress();
        postJson(cfg.undoUrl, { FlagId: entry.flagId, PreviousDecision: entry.previousDecision })
            .catch(function () { showAeoCrToast('error', 'Undo failed on server.'); });
        var btn = document.getElementById('aeocr-undo-btn');
        if (btn) btn.disabled = state.undoStack.length === 0;
    }

    // ── Publish modal ─────────────────────────────────────────────────────
    function wirePublishModal() {
        var pubBtn = document.getElementById('aeocr-publish-btn');
        if (pubBtn) pubBtn.addEventListener('click', function () {
            var accepted = state.flags.filter(function (f) { return prop(f, 'decision') === 'accept'; }).length;
            var rejected = state.flags.filter(function (f) { return prop(f, 'decision') === 'reject'; }).length;
            var pending  = state.flags.length - accepted - rejected;
            var sumEl    = document.getElementById('aeocr-publish-summary');
            if (sumEl) sumEl.innerHTML =
                '<strong>' + accepted + '</strong> accepted &nbsp;·&nbsp;'
                + '<strong>' + rejected + '</strong> rejected &nbsp;·&nbsp;'
                + '<strong>' + pending  + '</strong> pending';
            showModal('aeocr-publish-modal');
        });

        var confirmBtn = document.getElementById('aeocr-publish-confirm');
        if (confirmBtn) confirmBtn.addEventListener('click', function () {
            var notes    = document.getElementById('aeocr-run-notes') ? document.getElementById('aeocr-run-notes').value : '';
            var addNote  = document.getElementById('pub-add-note') ? document.getElementById('pub-add-note').checked : true;
            var bumpDate = document.getElementById('pub-bump-date') ? document.getElementById('pub-bump-date').checked : true;
            confirmBtn.disabled = true;
            confirmBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Publishing…';
            postJson(cfg.publishUrl, {
                RunId: cfg.runId,
                RunNotes: notes,
                AddUpdatedNote: addNote,
                UpdateContentDate: bumpDate
            }).then(function (res) {
                if (res.success !== false) {
                    showAeoCrToast('success', 'Published successfully.');
                    setTimeout(function () { window.location.href = cfg.dashboardUrl; }, 1200);
                } else {
                    showAeoCrToast('error', res.message || 'Publish failed.');
                }
            }).catch(function () {
                showAeoCrToast('error', 'Network error during publish.');
            }).finally(function () {
                confirmBtn.disabled = false;
                confirmBtn.innerHTML = '<i class="fas fa-cloud-upload-alt"></i> Publish now';
                hideModal('aeocr-publish-modal');
            });
        });
    }

    // ── Keyboard shortcuts ────────────────────────────────────────────────
    function wireKeyboard() {
        document.addEventListener('keydown', function (e) {
            if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA' || e.target.isContentEditable) return;
            switch (e.key) {
                case 'j': case 'ArrowDown': e.preventDefault(); navigateTo(state.currentIndex + 1); break;
                case 'k': case 'ArrowUp':   e.preventDefault(); navigateTo(state.currentIndex - 1); break;
                case 'a': setDecision(state.currentIndex, 'accept'); break;
                case 'r': setDecision(state.currentIndex, 'reject'); break;
                case 'e': openEditInline(state.currentIndex); break;
                case 'v': openVariants(state.currentIndex); break;
                case 'u': doUndo(); break;
                case '?': showModal('aeocr-keys-modal'); break;
                case 'Escape':
                    hideModal('aeocr-keys-modal');
                    hideModal('aeocr-publish-modal');
                    var ov = document.querySelector('.aeocr-variants-overlay');
                    if (ov) ov.remove();
                    break;
            }
            if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
                e.preventDefault();
                document.getElementById('aeocr-publish-btn')?.click();
            }
        });
    }

    function wireKeyboardHelpBtn() {
        var btn = document.getElementById('aeocr-keyboard-help');
        if (btn) btn.addEventListener('click', function () { showModal('aeocr-keys-modal'); });
    }

}());
