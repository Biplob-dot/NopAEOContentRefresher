(function () {

    function token() {

        return $('input[name="__RequestVerificationToken"]').val();

    }



    function postJson(url, body) {

        return $.ajax({

            url: url,

            method: 'POST',

            contentType: 'application/json',

            data: JSON.stringify(body),

            headers: { RequestVerificationToken: token() }

        });

    }



    function prop(obj, name) {

        if (!obj) return '';

        var pascal = name.charAt(0).toUpperCase() + name.slice(1);

        return obj[name] ?? obj[pascal] ?? '';

    }



    function escapeHtml(t) {

        return $('<div/>').text(t || '').html();

    }



    $(document).ready(function () {

        if ($('#aeocr-candidates').length) {

            loadScanLast();

        }



        if ($('#aeocr-review').length) {

            loadReview();

        }



        $('#aeocr-scan').on('click', function () {

            var types = [];

            $('#aeocr-content-types input:checked').each(function () { types.push($(this).val()); });

            $.post('/Admin/AeoContentRefresher/Scan', {

                __RequestVerificationToken: token(),

                'SelectedContentTypes': types,

                OlderThanDays: $('#aeocr-older-days').val(),

                Mode: $('#aeocr-mode').val()

            }).done(function (res) {

                renderCandidates(res.results || []);

            });

        });



        $('#aeocr-clear-scan').on('click', function () {

            $.post('/Admin/AeoContentRefresher/ScanClear', { __RequestVerificationToken: token() })

                .done(function () { renderCandidates([]); });

        });



        $('#aeocr-select-all').on('change', function () {

            $('#aeocr-candidates tbody input[type=checkbox]').prop('checked', this.checked);

        });



        $('#aeocr-refresh-selected').on('click', function () {

            var mode = $('#aeocr-mode').val();

            if (mode === 'auto' && !sessionStorage.getItem('aeocr-auto-confirmed')) {

                if (!confirm('Auto mode will apply AI suggestions without review. Continue?')) return;

                sessionStorage.setItem('aeocr-auto-confirmed', '1');

            }

            var rows = $('#aeocr-candidates tbody tr').not('.aeocr-empty');

            refreshSequential(rows, 0, mode);

        });



        $(document).on('click', '.aeocr-refresh-one', function () {

            refreshOne(readCandidate($(this).closest('tr')), $('#aeocr-mode').val());

        });



        $(document).on('click', '.aeocr-accept', function (e) {

            e.preventDefault();

            updateFlagFromMark($(this).closest('mark.aeocr-edit'), 'accept');

        });



        $(document).on('click', '.aeocr-reject', function (e) {

            e.preventDefault();

            var $mark = $(this).closest('mark.aeocr-edit');

            $mark.addClass('aeocr-rejected');

            updateFlagFromMark($mark, 'reject');

        });



        $('#aeocr-accept-all').on('click', function () {

            $('#aeocr-diff mark.aeocr-edit').each(function () {

                updateFlagFromMark($(this), 'accept');

            });

        });



        $('#aeocr-reject-all').on('click', function () {

            $('#aeocr-diff mark.aeocr-edit').each(function () {

                $(this).addClass('aeocr-rejected');

                updateFlagFromMark($(this), 'reject');

            });

        });



        $('#aeocr-publish').on('click', function () {

            var runId = $('#aeocr-review').data('run-id');

            $.post('/Admin/AeoContentRefresher/PublishRun', { runId: runId, __RequestVerificationToken: token() })

                .done(function () { window.location.href = '/Admin/AeoContentRefresher/Log'; });

        });

    });



    function loadScanLast() {

        $.get('/Admin/AeoContentRefresher/ScanLast').done(function (res) {

            if (res.results && res.results.length) renderCandidates(res.results);

        });

    }



    function loadReview() {

        var runId = $('#aeocr-review').data('run-id');

        var $diff = $('#aeocr-diff');

        if ($diff.text().trim().length > 0) return;



        $.get('/Admin/AeoContentRefresher/GetRun', { runId: runId }).done(function (data) {

            var html = data.diffHtml || data.DiffHtml || '';

            if (!html && data.run) {

                html = data.run.originalBody || data.run.OriginalBody || '';

            }

            if (!html) {

                $diff.html('<p class="text-muted p-3">No content to display. This run may have no flags or an empty body.</p>');

                return;

            }

            $diff.html(html);

        });

    }



    function readCandidate($row) {

        return {

            EntityId: parseInt($row.attr('data-entity-id'), 10),

            ContentType: $row.attr('data-content-type') || '',

            LanguageId: parseInt($row.attr('data-language-id'), 10) || 0,

            ContentField: $row.attr('data-content-field') || 'Body',

            Title: $row.attr('data-title') || ''

        };

    }



    function renderCandidates(list) {

        var $tb = $('#aeocr-candidates tbody').empty();

        if (!list || !list.length) {

            $tb.append('<tr class="aeocr-empty"><td colspan="6" class="text-center text-muted">No candidates found.</td></tr>');

            return;

        }



        list.forEach(function (c) {

            var lastDate = prop(c, 'lastDate');

            if (lastDate && typeof lastDate === 'string' && lastDate.indexOf('T') > 0) {

                lastDate = lastDate.split('T')[0];

            }



            var $tr = $('<tr></tr>')

                .attr('data-entity-id', prop(c, 'entityId'))

                .attr('data-content-type', prop(c, 'contentType'))

                .attr('data-language-id', prop(c, 'languageId'))

                .attr('data-content-field', prop(c, 'contentField') || 'Body')

                .attr('data-title', prop(c, 'title'));



            $tr.append('<td><input type="checkbox" class="aeocr-row-check" /></td>');

            $tr.append('<td>' + escapeHtml(prop(c, 'title')) + '</td>');

            $tr.append('<td>' + escapeHtml(prop(c, 'contentType')) + '</td>');

            $tr.append('<td>' + escapeHtml(prop(c, 'contentField')) + '</td>');

            $tr.append('<td>' + escapeHtml(lastDate) + '</td>');

            $tr.append('<td><button type="button" class="btn btn-sm btn-primary aeocr-refresh-one">Refresh</button> ' +

                '<a href="' + escapeHtml(prop(c, 'adminEditUrl')) + '" target="_blank">Edit</a></td>');

            $tb.append($tr);

        });

    }



    function refreshSequential(rows, index, mode) {

        if (index >= rows.length) return;

        var $row = $(rows[index]);

        if (!$row.find('.aeocr-row-check').is(':checked')) {

            refreshSequential(rows, index + 1, mode);

            return;

        }

        refreshOne(readCandidate($row), mode).always(function () {

            refreshSequential(rows, index + 1, mode);

        });

    }



    function refreshOne(candidate, mode) {

        if (!candidate.EntityId || !candidate.ContentType) {

            alert('Invalid candidate row. Run Scan again.');

            return $.Deferred().reject().promise();

        }



        return postJson('/Admin/AeoContentRefresher/Refresh?mode=' + encodeURIComponent(mode), candidate)

            .done(function (res) {

                var runId = res.runId || res.RunId;

                if (runId) window.location.href = '/Admin/AeoContentRefresher/Review?runId=' + runId;

            })

            .fail(function (xhr) {

                if (xhr.status === 409) alert(xhr.responseJSON?.message || 'Already in progress');

                else alert(xhr.responseJSON?.message || 'Refresh failed');

            });

    }



    function updateFlagFromMark($mark, decision) {

        var runId = $('#aeocr-review').data('run-id');

        $.get('/Admin/AeoContentRefresher/GetRun', { runId: runId }).done(function (data) {

            var flags = data.flags || data.Flags || [];

            var flagKey = $mark.data('flag-id');

            var flag = flags.find(function (f) {

                return (f.flagKey || f.FlagKey) === flagKey;

            });

            if (!flag) return;

            $.post('/Admin/AeoContentRefresher/UpdateFlag', {

                flagId: flag.id || flag.Id,

                decision: decision,

                __RequestVerificationToken: token()

            });

        });

    }

})();


