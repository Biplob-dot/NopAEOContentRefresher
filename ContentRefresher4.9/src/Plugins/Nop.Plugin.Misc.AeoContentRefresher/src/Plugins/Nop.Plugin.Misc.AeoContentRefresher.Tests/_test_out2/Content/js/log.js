// AEO Content Refresher — Refresh History (Log)
(function () {
    'use strict';

    var cfg = window.AeoCrLogConfig || {};

    document.addEventListener('DOMContentLoaded', function () {
        wireFilterChips();
        wireClearFilters();
        wireRunDetail();
        wireRevert();
        wireEscClose();
    });

    var STATUS_MAP = {
        'AwaitingReview': ['awaiting-review', '⏳ Awaiting Review'],
        'Completed':      ['completed',        '✓ Completed'],
        'AutoApplied':    ['auto-applied',     '⚡ Auto Applied'],
        'Processing':     ['processing',       '⟳ Processing'],
        'Failed':         ['failed',           '✗ Failed']
    };

    window.renderAeocrType = function (data) {
        var labels = { BlogPost: 'Blog', NewsItem: 'News', Topic: 'Topic', Product: 'Product' };
        var label = labels[data] || (data || '—');
        return '<span class="aeocr-type-tag">' + escapeHtml(label) + '</span>';
    };

    window.renderAeocrStatus = function (data) {
        var m = STATUS_MAP[data];
        if (!m) return '<span class="aeocr-pill">' + escapeHtml(data || '—') + '</span>';
        return '<span class="aeocr-pill aeocr-pill--' + m[0] + '">' + m[1] + '</span>';
    };

    window.renderAeocrFlags = function (data) {
        if (!data) return '<span class="text-muted">—</span>';
        var cls = data > 10 ? 'critical' : data > 5 ? 'watch' : 'healthy';
        return '<span class="aeocr-score aeocr-score--' + cls + '">' + data + '</span>';
    };

    window.renderAeocrCost = function (data) {
        if (!data || data === 0) return '<span class="text-muted">—</span>';
        return '<span class="aeocr-cost">$' + parseFloat(data).toFixed(4) + '</span>';
    };

    window.renderAeocrActions = function (data, type, row) {
        var btns = '';
        if (row.Status === 'AwaitingReview') {
            btns += '<a class="aeocr-btn aeocr-btn-sm aeocr-btn-primary me-1" href="' + cfg.reviewBase + '?runId=' + row.Id + '" title="Open in Review Studio"><i class="fas fa-eye"></i></a>';
        }
        btns += '<button type="button" class="aeocr-btn aeocr-btn-sm me-1 aeocr-expand-run" data-run-id="' + row.Id + '" title="View details"><i class="fas fa-info-circle"></i></button>';
        if (row.Status === 'Completed') {
            btns += '<button type="button" class="aeocr-btn aeocr-btn-sm aeocr-btn-danger aeocr-revert-btn" data-run-id="' + row.Id + '" title="Revert published changes"><i class="fas fa-undo"></i></button>';
        }
        return btns;
    };

    function wireFilterChips() {
        document.querySelectorAll('.aeocr-chip[data-filter]').forEach(function (btn) {
            btn.addEventListener('click', function () {
                var filter = this.dataset.filter;
                document.querySelectorAll('.aeocr-chip[data-filter="' + filter + '"]').forEach(function (b) {
                    b.classList.remove('is-active');
                });
                this.classList.add('is-active');
                var hiddenId = filter === 'status' ? 'StatusFilter' : 'ContentTypeFilter';
                var hidden = document.getElementById(hiddenId);
                if (hidden) hidden.value = this.dataset.value;
                triggerSearch();
            });
        });
    }

    function wireClearFilters() {
        var clearBtn = document.getElementById('aeocr-clear-filters');
        if (!clearBtn) return;
        clearBtn.addEventListener('click', function () {
            document.querySelectorAll('.aeocr-chip[data-filter]').forEach(function (b) {
                b.classList.toggle('is-active', b.dataset.value === '');
            });
            ['StatusFilter', 'ContentTypeFilter', 'DateFromUtc', 'DateToUtc'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.value = '';
            });
            triggerSearch();
        });
    }

    function triggerSearch() {
        var btn = document.getElementById('search-runs');
        if (btn) btn.click();
    }

    function wireRunDetail() {
        document.addEventListener('click', function (e) {
            var btn = e.target.closest('.aeocr-expand-run');
            if (!btn) return;
            var runId = btn.dataset.runId;
            var detailEl = document.getElementById('aeocr-run-detail');
            if (!detailEl) return;

            var offcanvas = bootstrap.Offcanvas.getOrCreateInstance(detailEl);
            document.getElementById('aeocr-detail-title').textContent = 'Run #' + runId;
            document.getElementById('aeocr-detail-body').innerHTML =
                '<div class="aeocr-skeleton py-5 text-center"><div class="spinner-border spinner-border-sm text-muted"></div><div class="text-muted small mt-2">Loading…</div></div>';
            offcanvas.show();

            getJson(cfg.getRunUrl + '?runId=' + runId)
                .then(function (data) {
                    if (!data.success) {
                        document.getElementById('aeocr-detail-body').innerHTML = '<div class="aeocr-info-banner aeocr-info-banner--danger m-3">Failed to load run details.</div>';
                        return;
                    }
                    renderRunDetail(data.run || {}, data.flags || []);
                })
                .catch(function () {
                    document.getElementById('aeocr-detail-body').innerHTML = '<div class="aeocr-info-banner aeocr-info-banner--danger m-3">Network error loading run details.</div>';
                });
        });
    }

    function renderRunDetail(run, flags) {
        var status    = prop(run, 'status') || '—';
        var mode      = prop(run, 'mode') || '—';
        var tone      = prop(run, 'tone') || '—';
        var style     = prop(run, 'stylePreset') || '—';
        var level     = prop(run, 'readingLevel') || '—';
        var cost      = parseFloat(prop(run, 'estimatedCostUsd') || 0);
        var duration  = parseInt(prop(run, 'durationMs') || 0, 10);
        var runNotes  = prop(run, 'runNotes') || '';
        var createdAt = prop(run, 'createdOnUtc') || '';
        var completed = prop(run, 'completedOnUtc') || '';
        var custId    = prop(run, 'customerId');
        var triggered = custId ? 'Customer #' + custId : 'Scheduled Task';
        var statusEntry = STATUS_MAP[status] || ['', status];

        var html = '<div class="aeocr-card aeocr-card--flat mb-3">';
        html += '<div class="aeocr-run-meta">';
        html += metaItem('Status', '<span class="aeocr-pill aeocr-pill--' + statusEntry[0] + '">' + statusEntry[1] + '</span>');
        html += metaItem('Mode', escapeHtml(mode));
        html += metaItem('Triggered by', escapeHtml(triggered));
        html += metaItem('Est. Cost', cost > 0 ? '$' + cost.toFixed(4) : '—');
        html += metaItem('Tone', escapeHtml(tone));
        html += metaItem('Style', escapeHtml(style + ' / ' + level));
        if (duration > 0) html += metaItem('Duration', (duration / 1000).toFixed(1) + 's');
        if (createdAt) html += metaItem('Created', formatUtcDate(createdAt));
        if (completed) html += metaItem('Completed', formatUtcDate(completed));
        html += '</div></div>';

        if (runNotes) {
            html += '<div class="aeocr-info-banner mb-3"><i class="fas fa-sticky-note me-1"></i>' + escapeHtml(runNotes) + '</div>';
        }

        html += '<div class="aeocr-card aeocr-card--flat"><div class="aeocr-card-h"><h3 class="aeocr-card-title">Flags (' + flags.length + ')</h3></div>';
        if (!flags.length) {
            html += '<p class="text-muted small px-3 pb-3">No flags recorded for this run.</p>';
        } else {
            html += '<table class="aeocr-table aeocr-flags-mini"><thead><tr><th>Phrase</th><th>Category</th><th>Decision</th><th>Score</th></tr></thead><tbody>';
            flags.forEach(function (f) {
                var phrase   = prop(f, 'phrase') || '—';
                var category = prop(f, 'category') || '';
                var decision = (prop(f, 'decision') || 'Pending').toLowerCase();
                var score    = prop(f, 'qualityScore') || '—';
                var decCls   = { accepted: 'accepted', rejected: 'rejected', pending: 'pending', keptwithno: 'kept' }[decision] || 'pending';
                html += '<tr>';
                html += '<td class="aeocr-flag-phrase-cell" title="' + escapeHtml(phrase) + '">' + escapeHtml(phrase) + '</td>';
                html += '<td><span class="aeocr-flag">' + escapeHtml(category) + '</span></td>';
                html += '<td><span class="aeocr-pill aeocr-pill--' + decCls + '">' + capitalize(decision) + '</span></td>';
                html += '<td class="text-muted">' + escapeHtml(String(score)) + '</td>';
                html += '</tr>';
            });
            html += '</tbody></table>';
        }
        html += '</div>';
        document.getElementById('aeocr-detail-body').innerHTML = html;
    }

    function metaItem(label, value) {
        return '<div class="aeocr-run-meta-item">'
            + '<span class="aeocr-run-meta-label">' + escapeHtml(label) + '</span>'
            + '<span class="aeocr-run-meta-value">' + value + '</span>'
            + '</div>';
    }

    function wireRevert() {
        var pendingRevertId = null;
        document.addEventListener('click', function (e) {
            var btn = e.target.closest('.aeocr-revert-btn');
            if (!btn) return;
            pendingRevertId = btn.dataset.runId;
            document.getElementById('aeocr-revert-run-id').textContent = '#' + pendingRevertId;
            bootstrap.Modal.getOrCreateInstance(document.getElementById('aeocr-revert-modal')).show();
        });

        var revertConfirm = document.getElementById('aeocr-revert-confirm');
        if (!revertConfirm) return;
        revertConfirm.addEventListener('click', function () {
            if (!pendingRevertId) return;
            var btn = this;
            btn.disabled = true;
            btn.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Reverting…';
            postJson(cfg.revertUrl, { runId: parseInt(pendingRevertId, 10) })
                .then(function (d) {
                    bootstrap.Modal.getInstance(document.getElementById('aeocr-revert-modal')).hide();
                    showAeoCrToast(d.success ? 'success' : 'error', d.message || (d.success ? 'Reverted successfully.' : 'Revert failed.'));
                    if (d.success) triggerSearch();
                })
                .catch(function () {
                    showAeoCrToast('error', 'Network error during revert.');
                })
                .finally(function () {
                    btn.disabled = false;
                    btn.innerHTML = '<i class="fas fa-undo me-1"></i>Revert';
                });
        });
    }

    function wireEscClose() {
        document.addEventListener('keydown', function (e) {
            if (e.key !== 'Escape') return;
            var detailEl = document.getElementById('aeocr-run-detail');
            if (!detailEl || !detailEl.classList.contains('show')) return;
            bootstrap.Offcanvas.getInstance(detailEl)?.hide();
        });
    }

    function formatUtcDate(utcStr) {
        try {
            var d = new Date(utcStr);
            return d.toLocaleDateString() + ' ' + d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
        } catch (e) { return utcStr; }
    }

    function capitalize(s) {
        return s ? s.charAt(0).toUpperCase() + s.slice(1) : s;
    }
}());
