// ▲ v4 — Content Freshness Console
(function () {
    'use strict';

    var cfg = {};
    var allCandidates = [];
    var matrixData = { points: [], byType: [], byAge: [] };
    var stats = {};
    var pendingRuns = {};
    var activeFilters = { type: 'all', severity: [] };
    var entityFilter = null;

    function boot() {
        cfg = window.AeoCrDashboardConfig || {};
        init();
    }

    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', boot);
    else
        boot();

    function init() {
        if (!cfg.statsUrl) {
            console.error('AeoCrDashboardConfig.statsUrl is missing');
            return;
        }
        loadStats();
        loadMatrix();
        loadScanLast();
        loadPendingRuns();
        loadPresets();
        aeocrInitScanSignals(cfg);
        aeocrInitTabs('#aeocr-matrix-tabs', onMatrixTab);
        wireScan();
        wireFilters();
        wireBulk();
        wireSignalsPanel();
        wirePresets();
        document.addEventListener('click', closeRowMenus);
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape') closeRowMenus(); });
        document.getElementById('aeocr-empty-scan-btn')?.addEventListener('click', doScan);
    }

    function p(obj, name) { return window.prop ? window.prop(obj, name) : (obj[name] || obj[name.charAt(0).toUpperCase() + name.slice(1)]); }

    function getJson(url) {
        return fetch(url, {
            headers: { 'RequestVerificationToken': window.token ? window.token() : '' },
            credentials: 'same-origin'
        }).then(function (r) {
            if (!r.ok)
                throw new Error('HTTP ' + r.status);
            return r.json();
        });
    }

    function loadStats() {
        getJson(cfg.statsUrl).then(function (data) {
            stats = data;
            renderStats(data);
            updateReconcileBanner();
        }).catch(function () { showAeoCrToast('error', 'Failed to load KPIs'); });
    }

    function renderStats(data) {
        ['kpi-health', 'kpi-attention', 'kpi-refreshed', 'kpi-spend'].forEach(function (id) {
            removeSkeleton(document.getElementById(id));
        });

        var monitored = p(data, 'monitoredCount') || 0;
        document.getElementById('aeocr-monitored-count').textContent = monitored;

        var health = p(data, 'healthScore') || 0;
        document.getElementById('kpi-health-val').textContent = health;
        var bands = p(data, 'healthBands') || {};
        var bar = document.getElementById('kpi-health-bar');
        bar.innerHTML = '';
        [['healthy', 'var(--aeocr-green)'], ['watch', 'var(--aeocr-amber)'], ['critical', 'var(--aeocr-red)']].forEach(function (pair) {
            var w = bands[pair[0]] || bands[pair[0].charAt(0).toUpperCase() + pair[0].slice(1)] || 0;
            if (w > 0) {
                var seg = document.createElement('span');
                seg.style.width = w + '%';
                seg.style.background = pair[1];
                bar.appendChild(seg);
            }
        });
        var trend = p(data, 'healthTrendPoints') || 0;
        document.getElementById('kpi-health-trend').textContent = trend >= 0 ? '\u25B2 ' + trend + ' pts vs last month' : trend + ' pts vs last month';

        document.getElementById('kpi-attention-val').textContent = p(data, 'needsAttentionCount') || 0;
        document.getElementById('kpi-attention-pills').innerHTML =
            '<span class="aeocr-pill aeocr-pill--red">' + (p(data, 'criticalCount') || 0) + ' critical</span>' +
            '<span class="aeocr-pill aeocr-pill--amber">' + (p(data, 'watchCount') || 0) + ' watch</span>';

        document.getElementById('kpi-refreshed-val').textContent = p(data, 'refreshedLast30d') || 0;
        var rd = p(data, 'refreshedTrendDelta') || 0;
        document.getElementById('kpi-refreshed-meta').innerHTML =
            '<span class="aeocr-trend-up">\u25B2 ' + rd + '</span> vs prior 30d · ' + (p(data, 'inReviewCount') || 0) + ' in review';

        document.getElementById('kpi-spend-val').textContent = '$' + Number(p(data, 'estimatedSpendUsd') || 0).toFixed(2);
        var avg = p(data, 'avgCostPerRefreshUsd') || 0;
        var budget = p(data, 'withinBudget') ? 'within budget' : 'over budget';
        document.getElementById('kpi-spend-meta').textContent = '~$' + Number(avg).toFixed(2) + ' / refresh · ' + budget;

        renderScanMeta(data);
    }

    function renderScanMeta(data) {
        var last = p(data, 'lastScanCompletedOnUtc');
        var nextSec = p(data, 'nextScanSeconds');
        var meta = document.getElementById('aeocr-scanmeta');
        var lastTxt = last ? formatRelative(new Date(last)) : 'Never';
        var nextTxt = nextSec != null ? aeocrFormatCountdown(nextSec) : '—';
        meta.innerHTML = 'Last scan <b>' + escapeHtml(lastTxt) + '</b><br>next auto-scan in <b>' + escapeHtml(nextTxt) + '</b>';

        var dot = document.getElementById('aeocr-status-dot');
        var status = p(data, 'scanStatus') || 'green';
        dot.className = 'aeocr-status-dot' + (status === 'amber' ? ' aeocr-status-dot--amber' : status === 'red' ? ' aeocr-status-dot--red' : '');
    }

    function updateReconcileBanner() {
        var banner = document.getElementById('aeocr-reconcile-banner');
        var needs = p(stats, 'needsAttentionCount') || 0;
        if (needs <= 0) {
            banner.classList.add('d-none');
            return;
        }
        var filtered = getFilteredCandidates().length;
        banner.classList.remove('d-none');
        banner.innerHTML = '<span>\u2139\uFE0F</span><span>Numbers reconcile: <b>' + (p(stats, 'monitoredCount') || 0) + ' monitored</b> \u2192 ' +
            '<b>' + needs + ' need attention</b> (' + (p(stats, 'criticalCount') || 0) + ' critical + ' + (p(stats, 'watchCount') || 0) + ' watch) \u2192 ' +
            '<b>after filters, ' + filtered + ' shown below</b>.</span>';
    }

    function loadMatrix() {
        if (!cfg.matrixUrl) return;
        getJson(cfg.matrixUrl).then(function (data) {
            matrixData.points = p(data, 'points') || [];
            matrixData.byType = p(data, 'byType') || [];
            matrixData.byAge = p(data, 'byAge') || [];
            renderMatrixBubbles();
        });
    }

    function onMatrixTab(view) {
        var bubble = document.getElementById('aeocr-matrix-bubble');
        var alt = document.getElementById('aeocr-matrix-alt');
        if (view === 'bubble') {
            bubble.classList.remove('d-none');
            alt.classList.add('d-none');
            renderMatrixBubbles();
        } else {
            bubble.classList.add('d-none');
            alt.classList.remove('d-none');
            renderMatrixBars(view === 'type' ? matrixData.byType : matrixData.byAge, view);
        }
    }

    function scoreBand(score) {
        if (score < 40) return 'red';
        if (score < 70) return 'amber';
        return 'green';
    }

    function stableNumber(value, fallback) {
        var n = Number(value);
        return Number.isFinite(n) ? n : (fallback || 0);
    }

    function getCandidateKey(c) {
        return c.contentType + '-' + c.entityId;
    }

    function renderMatrixBubbles() {
        var plot = document.getElementById('aeocr-matrix-plot');
        if (!plot) return;
        plot.querySelectorAll('.aeocr-bubble').forEach(function (b) { b.remove(); });
        var tip = document.getElementById('aeocr-matrix-tip');
        var points = matrixData.points || [];
        if (!points.length) return;
        var rect = plot.getBoundingClientRect();
        var width = rect.width || plot.clientWidth || 800;
        var height = rect.height || plot.clientHeight || 300;
        var pad = 22;
        var maxVisits = Math.max.apply(null, points.map(function (x) { return stableNumber(p(x, 'monthlyVisits'), 0); }).concat([1]));
        var maxLog = Math.log10(maxVisits + 1);
        var placed = [];

        function findSpot(x, y, size) {
            var radius = size / 2 + 3;
            var minX = pad + radius;
            var maxX = width - pad - radius;
            var minY = pad + radius;
            var maxY = height - pad - radius;
            x = Math.min(maxX, Math.max(minX, x));
            y = Math.min(maxY, Math.max(minY, y));

            function clearAt(cx, cy) {
                return placed.every(function (b) {
                    var dx = cx - b.x;
                    var dy = cy - b.y;
                    return Math.sqrt(dx * dx + dy * dy) >= radius + b.r;
                });
            }

            if (clearAt(x, y)) return { x: x, y: y };

            for (var ring = 1; ring <= 12; ring++) {
                var distance = ring * 8;
                for (var step = 0; step < 16; step++) {
                    var angle = (Math.PI * 2 / 16) * step;
                    var cx = Math.min(maxX, Math.max(minX, x + Math.cos(angle) * distance));
                    var cy = Math.min(maxY, Math.max(minY, y + Math.sin(angle) * distance));
                    if (clearAt(cx, cy)) return { x: cx, y: cy };
                }
            }

            return { x: x, y: y };
        }

        points
            .slice()
            .sort(function (a, b) { return stableNumber(p(b, 'monthlyVisits'), 0) - stableNumber(p(a, 'monthlyVisits'), 0); })
            .forEach(function (pt) {
            var score = stableNumber(p(pt, 'healthScore'), 0);
            var visits = stableNumber(p(pt, 'monthlyVisits'), 0);
            var stale = Math.min(1, Math.max(0, stableNumber(p(pt, 'staleness'), 0)));
            var trafficNorm = maxLog > 0 ? Math.log10(visits + 1) / maxLog : 0;
            var impact = Math.min(1, Math.max(0, stableNumber(p(pt, 'revenueImpact'), trafficNorm)));
            var size = 18 + Math.round(impact * 18);
            var desiredX = pad + stale * (width - pad * 2);
            var desiredY = height - pad - trafficNorm * (height - pad * 2);
            var spot = findSpot(desiredX, desiredY, size);
            placed.push({ x: spot.x, y: spot.y, r: size / 2 + 3 });

            var el = document.createElement('div');
            el.className = 'aeocr-bubble aeocr-bubble--' + scoreBand(score);
            el.style.left = spot.x + 'px';
            el.style.top = spot.y + 'px';
            el.style.width = el.style.height = size + 'px';
            el.textContent = score;
            el.tabIndex = 0;
            el.setAttribute('role', 'button');
            el.setAttribute('aria-label', (p(pt, 'title') || 'Entity') + ', health ' + score + ', ' + visits + ' visits per month');
            el.dataset.entityType = p(pt, 'entityType');
            el.dataset.entityId = p(pt, 'entityId');

            el.addEventListener('mouseenter', function (e) {
                tip.innerHTML = '<b>' + escapeHtml(p(pt, 'title')) + '</b><br>' +
                    visits + ' visits/mo · health ' + score +
                    '<div class="tip-flags">' + escapeHtml(p(pt, 'flagsSummary') || '') + '</div>';
                tip.classList.add('is-visible');
            });
            el.addEventListener('mousemove', function (e) {
                var rect = plot.getBoundingClientRect();
                tip.style.left = (e.clientX - rect.left) + 'px';
                tip.style.top = (e.clientY - rect.top) + 'px';
            });
            el.addEventListener('mouseleave', function () { tip.classList.remove('is-visible'); });
            el.addEventListener('click', function () { filterToEntity(p(pt, 'entityType'), p(pt, 'entityId')); });
            el.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); filterToEntity(p(pt, 'entityType'), p(pt, 'entityId')); return; }
                var bubbles = Array.prototype.slice.call(plot.querySelectorAll('.aeocr-bubble'));
                var idx = bubbles.indexOf(el);
                if (e.key === 'ArrowRight' && idx < bubbles.length - 1) { e.preventDefault(); bubbles[idx + 1].focus(); }
                if (e.key === 'ArrowLeft' && idx > 0) { e.preventDefault(); bubbles[idx - 1].focus(); }
            });
            plot.appendChild(el);
        });
    }

    function renderMatrixBars(rows, mode) {
        var alt = document.getElementById('aeocr-matrix-alt');
        alt.innerHTML = '';
        (rows || []).forEach(function (row) {
            var label = mode === 'type' ? p(row, 'contentType') : p(row, 'bucket');
            var h = p(row, 'healthy') || 0;
            var w = p(row, 'watch') || 0;
            var c = p(row, 'critical') || 0;
            var total = h + w + c || 1;
            var div = document.createElement('div');
            div.className = 'aeocr-matrix-bar-row';
            div.innerHTML = '<span class="aeocr-matrix-bar-label">' + escapeHtml(label) + '</span>' +
                '<div class="aeocr-matrix-bar-track">' +
                '<span style="width:' + (h / total * 100) + '%;background:var(--aeocr-green)"></span>' +
                '<span style="width:' + (w / total * 100) + '%;background:var(--aeocr-amber)"></span>' +
                '<span style="width:' + (c / total * 100) + '%;background:var(--aeocr-red)"></span></div>';
            alt.appendChild(div);
        });
    }

    function filterToEntity(type, id) {
        entityFilter = { contentType: type, entityId: Number(id) };
        renderCandidates();
        var row = document.querySelector('[data-row-key="' + type + '-' + id + '"]');
        if (row) {
            row.scrollIntoView({ behavior: 'smooth', block: 'center' });
            row.classList.add('is-highlight');
            setTimeout(function () { row.classList.remove('is-highlight'); }, 2000);
        }
    }

    function loadScanLast() {
        getJson(cfg.scanLastUrl).then(function (data) {
            allCandidates = (p(data, 'results') || []).map(normalizeCandidate);
            if (!allCandidates.length && cfg.candidatesUrl) {
                return getJson(cfg.candidatesUrl).then(function (catalog) {
                    allCandidates = (p(catalog, 'results') || catalog || []).map(normalizeCandidate);
                    renderCandidates();
                    updateChipCounts();
                });
            }
            renderCandidates();
            updateChipCounts();
        }).catch(function () {
            if (cfg.candidatesUrl) {
                getJson(cfg.candidatesUrl).then(function (catalog) {
                    allCandidates = (p(catalog, 'results') || catalog || []).map(normalizeCandidate);
                    renderCandidates();
                    updateChipCounts();
                });
            }
        });
    }

    function loadPendingRuns() {
        if (!cfg.pendingRunsUrl) return;
        getJson(cfg.pendingRunsUrl).then(function (data) {
            pendingRuns = {};
            (data || []).forEach(function (r) {
                pendingRuns[p(r, 'contentType') + '-' + p(r, 'entityId')] = r;
            });
        });
    }

    function normalizeCandidate(c) {
        var flagChips = p(c, 'flagChips');
        if (!Array.isArray(flagChips)) flagChips = [];
        return {
            raw: c,
            contentType: p(c, 'contentType') || '',
            entityId: stableNumber(p(c, 'entityId'), 0),
            title: p(c, 'title') || p(c, 'urlPath') || p(c, 'adminEditUrl') || 'Untitled content',
            adminEditUrl: p(c, 'adminEditUrl') || '',
            contentField: p(c, 'contentField') || '',
            lastDate: p(c, 'lastDate') || '',
            healthScore: stableNumber(p(c, 'healthScore') || p(c, 'qualityScore'), 0),
            qualityScore: stableNumber(p(c, 'qualityScore'), 0),
            urlPath: p(c, 'urlPath') || extractPath(p(c, 'adminEditUrl')),
            monthlyVisits: stableNumber(p(c, 'monthlyVisits'), 0),
            flagChips: flagChips,
            flagsCount: stableNumber(p(c, 'flagsCount'), 0),
            priorityScore: stableNumber(p(c, 'priorityScore'), 0),
            neverReviewed: p(c, 'neverReviewed') === true || p(c, 'neverReviewed') === 'true'
        };
    }

    function extractPath(url) {
        if (!url) return '';
        try {
            return new URL(url, window.location.origin).pathname;
        } catch (e) {
            return url;
        }
    }

    function getFilteredCandidates() {
        return allCandidates.filter(function (c) {
            if (entityFilter && (c.contentType !== entityFilter.contentType || c.entityId !== entityFilter.entityId))
                return false;
            if (activeFilters.type !== 'all' && c.contentType !== activeFilters.type)
                return false;
            if (activeFilters.severity.indexOf('critical') >= 0 && scoreBand(c.healthScore) !== 'red')
                return false;
            if (activeFilters.severity.indexOf('high-traffic') >= 0 && (c.monthlyVisits || 0) < 1000)
                return false;
            if (activeFilters.severity.indexOf('never-reviewed') >= 0 && !c.neverReviewed)
                return false;
            return true;
        });
    }

    function renderCandidates() {
        var filtered = getFilteredCandidates();
        var empty = document.getElementById('aeocr-empty-candidates');
        var table = document.getElementById('aeocr-candidates-table');
        var tbody = document.getElementById('aeocr-candidates-tbody');
        var needs = p(stats, 'needsAttentionCount') || filtered.length;

        document.getElementById('aeocr-candidates-hint').textContent =
            filtered.length + ' of ' + needs + ' shown · sorted by priority';

        if (!filtered.length) {
            empty.classList.remove('d-none');
            table.classList.add('d-none');
            if (!allCandidates.length) {
                empty.innerHTML = '<p class="mb-3">No stale candidates found.</p>' +
                    '<button type="button" id="aeocr-empty-scan-btn" class="aeocr-btn aeocr-btn-primary"><i class="fas fa-sync-alt me-1"></i>Run scan now</button>';
                document.getElementById('aeocr-empty-scan-btn')?.addEventListener('click', doScan);
            } else {
                empty.innerHTML = '<p class="mb-3">No candidates match the current filters.</p>';
            }
            updateReconcileBanner();
            return;
        }
        empty.classList.add('d-none');
        table.classList.remove('d-none');
        tbody.innerHTML = '';

        filtered.forEach(function (c) {
            var key = getCandidateKey(c);
            var pending = pendingRuns[key];
            var chips = (c.flagChips || []).slice(0, 3).map(function (f) {
                var sev = (p(f, 'severity') || 'amber').toLowerCase();
                return '<span class="aeocr-flag aeocr-flag--' + (sev === 'red' ? 'red' : 'amber') + '">' + escapeHtml(p(f, 'text')) + '</span>';
            }).join('');
            var extra = (c.flagChips || []).length > 3 ? '<span class="aeocr-flag aeocr-flag--more">+' + ((c.flagChips.length) - 3) + '</span>' : '';
            var band = scoreBand(c.healthScore);
            var primaryLabel = band === 'green' && pending ? 'Review' : 'Refresh';
            var tr = document.createElement('tr');
            tr.dataset.rowKey = key;
            tr.dataset.candidateIndex = String(allCandidates.indexOf(c));
            tr.innerHTML =
                '<td><input type="checkbox" class="aeocr-cb rowcb" aria-label="Select ' + escapeHtml(c.title) + '"></td>' +
                '<td><div class="aeocr-t-title">' + escapeHtml(c.title) + '</div><div class="aeocr-t-url">' + escapeHtml(c.urlPath || '') + '</div></td>' +
                '<td><span class="aeocr-type-tag">' + escapeHtml(formatType(c.contentType)) + '</span></td>' +
                '<td><span class="aeocr-metric">' + (c.monthlyVisits || '—') + '<small>visits/mo</small></span></td>' +
                '<td><span class="aeocr-score aeocr-score--' + band + '">' + c.healthScore + '</span></td>' +
                '<td><div class="aeocr-flags">' + chips + extra + '</div></td>' +
                '<td><div class="aeocr-actions">' +
                '<button type="button" class="aeocr-act aeocr-act-primary" data-action="refresh">' + primaryLabel + '</button>' +
                '<button type="button" class="aeocr-act" data-action="snooze" title="Snooze"><i class="fas fa-pause"></i></button>' +
                '<div class="aeocr-row-menu-wrap"><button type="button" class="aeocr-act" data-action="menu" title="More" aria-expanded="false"><i class="fas fa-ellipsis-h"></i></button>' +
                '<div class="aeocr-row-menu" role="menu">' +
                '<button type="button" data-menu-action="review">Review</button>' +
                '<button type="button" data-menu-action="edit">Edit in nopCommerce</button>' +
                '<button type="button" data-menu-action="reviewed">Mark reviewed</button>' +
                '<button type="button" data-menu-action="dismiss">Dismiss</button>' +
                '</div></div></div></td>';
            tr.querySelector('[data-action="refresh"]').addEventListener('click', function () {
                if (pending) window.location = cfg.reviewUrlBase + '?runId=' + p(pending, 'runId');
                else checkCostAndRefresh([c]);
            });
            tr.querySelector('[data-action="snooze"]').addEventListener('click', function () { snoozeOne(c); });
            tr.querySelector('[data-action="menu"]').addEventListener('click', function (e) {
                e.stopPropagation();
                toggleRowMenu(tr);
            });
            tr.querySelectorAll('[data-menu-action]').forEach(function (btn) {
                btn.addEventListener('click', function () {
                    closeRowMenus();
                    handleRowMenu(btn.dataset.menuAction, c, pending);
                });
            });
            tr.querySelector('.rowcb').addEventListener('change', updateBulkBar);
            tbody.appendChild(tr);
        });

        document.getElementById('aeocr-check-all').onchange = function (e) {
            tbody.querySelectorAll('.rowcb').forEach(function (cb) { cb.checked = e.target.checked; });
            updateBulkBar();
        };
        updateReconcileBanner();
    }

    function closeRowMenus() {
        document.querySelectorAll('.aeocr-row-menu-wrap.is-open').forEach(function (wrap) {
            wrap.classList.remove('is-open');
            wrap.querySelector('[data-action="menu"]')?.setAttribute('aria-expanded', 'false');
        });
    }

    function toggleRowMenu(row) {
        var wrap = row.querySelector('.aeocr-row-menu-wrap');
        var wasOpen = wrap.classList.contains('is-open');
        closeRowMenus();
        wrap.classList.toggle('is-open', !wasOpen);
        wrap.querySelector('[data-action="menu"]')?.setAttribute('aria-expanded', !wasOpen ? 'true' : 'false');
    }

    function handleRowMenu(action, candidate, pending) {
        if (action === 'review') {
            if (pending) window.location = cfg.reviewUrlBase + '?runId=' + p(pending, 'runId');
            else checkCostAndRefresh([candidate]);
            return;
        }
        if (action === 'edit') {
            if (candidate.adminEditUrl) window.location = candidate.adminEditUrl;
            else showAeoCrToast('info', 'No edit link is available for this item');
            return;
        }
        if (action === 'reviewed') {
            bulkMarkReviewed([candidate]);
            return;
        }
        if (action === 'dismiss') {
            bulkDismiss([candidate]);
        }
    }

    function formatType(t) {
        var map = { Product: 'Product', BlogPost: 'Guide', NewsItem: 'News', Topic: 'Topic' };
        return map[t] || t;
    }

    function updateChipCounts() {
        document.querySelectorAll('[data-count]').forEach(function (el) {
            var key = el.dataset.count;
            var n = key === 'all' ? allCandidates.length : allCandidates.filter(function (c) { return c.contentType === key; }).length;
            el.textContent = n;
        });
    }

    function wireFilters() {
        document.querySelectorAll('#aeocr-filterbar .aeocr-chip[data-filter]').forEach(function (chip) {
            chip.addEventListener('click', function () {
                var filter = chip.dataset.filter;
                var val = chip.dataset.value;
                if (filter === 'type') {
                    document.querySelectorAll('[data-filter="type"]').forEach(function (c) { c.classList.remove('is-active'); });
                    chip.classList.add('is-active');
                    activeFilters.type = val;
                    entityFilter = null;
                } else if (filter === 'severity') {
                    chip.classList.toggle('is-active');
                    activeFilters.severity = [];
                    document.querySelectorAll('[data-filter="severity"].is-active').forEach(function (c) {
                        activeFilters.severity.push(c.dataset.value);
                    });
                }
                try { sessionStorage.setItem('aeocr-dashboard-filters', JSON.stringify({ activeFilters: activeFilters, entityFilter: entityFilter })); } catch (e) { }
                renderCandidates();
            });
        });
        try {
            var saved = JSON.parse(sessionStorage.getItem('aeocr-dashboard-filters') || 'null');
            if (saved && saved.activeFilters) activeFilters = saved.activeFilters;
        } catch (e) { }
    }

    function wireScan() {
        document.getElementById('aeocr-scan-btn')?.addEventListener('click', doScan);
    }

    function doScan() {
        var btn = document.getElementById('aeocr-scan-btn');
        btn.disabled = true;
        btn.textContent = 'Scanning…';
        postJson(cfg.scanUrl, { selectedContentTypes: [], olderThanDays: null }).then(function (data) {
            allCandidates = (p(data, 'results') || []).map(normalizeCandidate);
            renderCandidates();
            updateChipCounts();
            loadStats();
            loadMatrix();
            showAeoCrToast('success', 'Scan complete — ' + allCandidates.length + ' candidates');
        }).catch(function () { showAeoCrToast('error', 'Scan failed'); })
            .finally(function () {
                btn.disabled = false;
                btn.innerHTML = '<i class="fas fa-sync-alt me-1"></i>Run scan now';
            });
    }

    function wireBulk() {
        ['bulk-refresh', 'bulk-snooze', 'bulk-reviewed', 'bulk-dismiss'].forEach(function (id) {
            document.getElementById(id)?.addEventListener('click', function () {
                var selected = getSelected();
                if (!selected.length) return;
                if (id === 'bulk-refresh') checkCostAndRefresh(selected);
                else if (id === 'bulk-snooze') selected.forEach(snoozeOne);
                else if (id === 'bulk-reviewed') bulkMarkReviewed(selected);
                else if (id === 'bulk-dismiss') bulkDismiss(selected);
            });
        });
    }

    function getSelected() {
        var selected = [];
        document.querySelectorAll('#aeocr-candidates-tbody tr').forEach(function (tr) {
            if (!tr.querySelector('.rowcb')?.checked) return;
            var idx = parseInt(tr.dataset.candidateIndex, 10);
            var filtered = getFilteredCandidates();
            var c = filtered.find(function (x) { return (x.contentType + '-' + x.entityId) === tr.dataset.rowKey; });
            if (c) selected.push(c);
        });
        return selected;
    }

    function updateBulkBar() {
        var n = document.querySelectorAll('.rowcb:checked').length;
        document.getElementById('aeocr-selcount').textContent = n;
        document.getElementById('aeocr-bulkbar').classList.toggle('is-visible', n > 0);
    }

    function snoozeOne(c) {
        postJson(cfg.snoozeUrl, { contentType: c.contentType, entityId: c.entityId, days: 30 })
            .then(function () {
                showAeoCrToast('success', 'Snoozed 30 days');
                removeCandidates([c]);
                loadStats();
            }).catch(function () { showAeoCrToast('error', 'Could not snooze item'); });
    }

    function bulkMarkReviewed(list) {
        Promise.all(list.map(function (c) {
            return postJson(cfg.markReviewedUrl, { contentType: c.contentType, entityId: c.entityId });
        })).then(function () {
            showAeoCrToast('success', 'Marked reviewed');
            removeCandidates(list);
            loadStats();
        }).catch(function () { showAeoCrToast('error', 'Could not mark reviewed'); });
    }

    function bulkDismiss(list) {
        Promise.all(list.map(function (c) {
            return postJson(cfg.dismissUrl, { contentType: c.contentType, entityId: c.entityId });
        })).then(function () {
            showAeoCrToast('success', 'Dismissed');
            removeCandidates(list);
            loadStats();
        }).catch(function () { showAeoCrToast('error', 'Could not dismiss item'); });
    }

    function removeCandidates(list) {
        allCandidates = allCandidates.filter(function (c) {
            return !list.some(function (x) { return x.entityId === c.entityId && x.contentType === c.contentType; });
        });
        document.getElementById('aeocr-check-all').checked = false;
        updateBulkBar();
        renderCandidates();
        updateChipCounts();
    }

    function checkCostAndRefresh(candidates) {
        postJson(cfg.estimateCostUrl, candidates).then(function (est) {
            var cost = p(est, 'estimatedCostUsd') || 0;
            var threshold = p(est, 'confirmThresholdUsd') || 5;
            if (cost >= threshold) {
                document.getElementById('aeocr-cost-estimate').textContent = '$' + cost.toFixed(2);
                document.getElementById('aeocr-cost-tokens').textContent = (p(est, 'totalTokens') || 0) + ' tokens est.';
                var modal = new bootstrap.Modal(document.getElementById('aeocr-cost-modal'));
                document.getElementById('aeocr-cost-confirm').onclick = function () {
                    modal.hide();
                    doRefresh(candidates);
                };
                modal.show();
            } else doRefresh(candidates);
        });
    }

    function doRefresh(candidates) {
        var i = 0;
        function next() {
            if (i >= candidates.length) return;
            var c = candidates[i++];
            postJson(cfg.refreshUrl + '?mode=review', c).then(function (res) {
                if (p(res, 'runId')) window.location = cfg.reviewUrlBase + '?runId=' + p(res, 'runId');
                else next();
            });
        }
        next();
    }

    function wirePresets() {
        document.getElementById('aeocr-presets-toggle')?.addEventListener('click', function () {
            document.getElementById('aeocr-presets-dropdown').classList.toggle('is-open');
        });
    }

    function loadPresets() {
        if (!cfg.loadPresetsUrl) return;
        getJson(cfg.loadPresetsUrl).then(function (data) {
            var list = p(data, 'presets') || data || [];
            var dd = document.getElementById('aeocr-presets-dropdown');
            dd.innerHTML = '';
            (list.length ? list : []).forEach(function (pr) {
                var btn = document.createElement('button');
                btn.type = 'button';
                btn.textContent = p(pr, 'name');
                btn.addEventListener('click', function () {
                    try {
                        var f = JSON.parse(p(pr, 'filtersJson') || '{}');
                        if (f.activeFilters) activeFilters = f.activeFilters;
                        renderCandidates();
                    } catch (e) { }
                    dd.classList.remove('is-open');
                });
                dd.appendChild(btn);
            });
        });
    }

    function wireSignalsPanel() {
        var disc = document.getElementById('aeocr-signals-disc');
        var grid = document.getElementById('aeocr-signals-grid');
        var arrow = document.getElementById('aeocr-signals-arrow');
        var collapsed = localStorage.getItem('aeocr-scan-signals-collapsed') === '1';
        function setCollapsed(isCol) {
            grid.classList.toggle('is-collapsed', isCol);
            disc.setAttribute('aria-expanded', isCol ? 'false' : 'true');
            arrow.innerHTML = isCol
                ? 'Product signals <i class="fas fa-chevron-right ms-1" style="font-size:10px"></i>'
                : 'Product signals <i class="fas fa-chevron-down ms-1" style="font-size:10px"></i>';
        }
        if (collapsed) setCollapsed(true);
        function toggleSignals() {
            var isCol = !grid.classList.contains('is-collapsed');
            setCollapsed(isCol);
            localStorage.setItem('aeocr-scan-signals-collapsed', isCol ? '1' : '0');
        }
        disc?.addEventListener('click', toggleSignals);
        disc?.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); toggleSignals(); }
        });
    }

    function formatRelative(d) {
        var diff = (Date.now() - d.getTime()) / 1000;
        if (diff < 3600) return Math.round(diff / 60) + ' min ago';
        if (diff < 86400) return Math.round(diff / 3600) + 'h ago';
        return d.toLocaleDateString();
    }

    function escapeHtml(t) { return window.escapeHtml ? window.escapeHtml(t) : String(t || ''); }
})();
