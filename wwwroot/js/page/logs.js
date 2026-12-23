$(function () {
    'use strict';
    const API_LOGS =  'api/logs/fetch';
    const API_HEADERS = 'api/logs/headers';
    const DEFAULT_DAYS = 30;

    let allLogs = [];
    let currentLevel = '';

    const $body = $('#logBody');
    const $pager = $('#logPager');
    const $info = $('#logInfo');

    // ===== Helpers =====
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const fmt = n => Number(n || 0).toLocaleString('th-TH');
    const pad = n => String(n).padStart(2, '0');

    // yyyy-MM-dd ตามเวลาเครื่อง (ไม่ใช้ toISOString เพราะเป็น UTC)
    const toInputDate = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;

    // "2026-12-23 14:01:22" → { date: "23/12/2026", time: "14:01:22" }
    function splitDate(s) {
        if (!s) return { date: '-', time: '' };
        const [d, t] = s.split(' ');
        const [y, m, day] = d.split('-');
        return { date: `${day}/${m}/${y}`, time: t || '' };
    }

    // อนุญาตเฉพาะลิงก์ http(s) หรือ path ภายในระบบ
    function safeLink(url) {
        const u = String(url || '').trim();
        return /^(https?:\/\/|\/)/i.test(u) ? u : '';
    }

    function initial(name) {
        const n = String(name || '').trim();
        return n ? esc(n.charAt(0).toUpperCase()) : '?';
    }

    // ===== โหลดหัวข้อใส่ dropdown =====
    function loadHeaders() {
        $.ajax({ url: BASE_URL + API_HEADERS, type: 'GET' })
            .done(list => {
                const $sel = $('#logHeader');
                const current = $sel.val();
                $sel.find('option:not(:first)').remove();
                (list || []).forEach(h => $sel.append(`<option value="${esc(h)}">${esc(h)}</option>`));
                $sel.val(current);
            });
    }

    // ===== โหลด logs ตามตัวกรอง =====
    function loadLogs() {
        const params = {
            dateFrom: $('#logDateFrom').val() || '',
            dateTo: $('#logDateTo').val() || '',
            header: $('#logHeader').val() || '',
            keyword: ($('#logSearch').val() || '').trim()
        };

        $body.html('<tr><td colspan="7" class="log-empty">⏳ กำลังโหลดข้อมูล...</td></tr>');
        $('#logSearchBtn').prop('disabled', true);

        $.ajax({ url: BASE_URL + API_LOGS, type: 'GET', data: params })
            .done(list => {
                allLogs = list || [];
                updateLevelCounts();
                render();
            })
            .fail(xhr => {
                allLogs = [];
                updateLevelCounts();
                render();
                Swal.fire('ผิดพลาด', xhr.responseJSON?.message || 'โหลดข้อมูลไม่สำเร็จ', 'error');
            })
            .always(() => $('#logSearchBtn').prop('disabled', false));
    }

    // ===== ตัวเลขบนปุ่มระดับ =====
    function updateLevelCounts() {
        const c = { INFO: 0, WARNING: 0, ERROR: 0 };
        allLogs.forEach(l => { c[l.level] = (c[l.level] || 0) + 1; });
        $('#lvAll').text(fmt(allLogs.length));
        $('#lvInfo').text(fmt(c.INFO));
        $('#lvWarning').text(fmt(c.WARNING));
        $('#lvError').text(fmt(c.ERROR));
    }

    // ===== แสดงตาราง + คั่นหน้า =====
    function rowHtml(l, no) {
        const d = splitDate(l.recDate);
        const lv = (l.level || 'INFO').toLowerCase();
        const rowCls = lv === 'info' ? '' : `log-row--${lv}`;
        const actCls = lv === 'info' ? '' : `log-action--${lv}`;
        const name = l.recByName || l.recBy || '-';
        const showId = l.recBy && l.recByName && l.recBy !== l.recByName;
        const link = safeLink(l.link);

        return `<tr class="${rowCls}">
            <td class="log-no">${no}</td>
            <td class="log-date">${d.date}<span class="log-time">${d.time}</span></td>
            <td class="log-head-name">${esc(l.header || '-')}</td>
            <td><span class="log-action ${actCls}">${esc(l.action || '-')}</span></td>
            <td><div class="log-detail" title="คลิกเพื่อดูทั้งหมด">${esc(l.detail || '-')}</div></td>
            <td>
                <span class="log-user" title="${esc(l.recBy)}">
                    <span class="log-user-avatar">${initial(name)}</span>
                    <span>${esc(name)}${showId ? `<span class="log-time">${esc(l.recBy)}</span>` : ''}</span>
                </span>
            </td>
            <td class="log-center">
                ${link
                    ? `<a class="log-link" href="${esc(link)}" target="_blank" rel="noopener" title="${esc(link)}">🔗</a>`
                    : '<span class="log-link log-link--none">—</span>'}
            </td>
        </tr>`;
    }

    function render() {
        const list = currentLevel ? allLogs.filter(l => l.level === currentLevel) : allLogs;
        const pageSize = Number($('#logPageSize').val()) || 20;

        if ($pager.data('pagination')) $pager.pagination('destroy');

        if (!list.length) {
            $body.html('<tr><td colspan="7" class="log-empty">📭 ไม่พบข้อมูล</td></tr>');
            $info.text('แสดง 0 รายการ');
            return;
        }

        $pager.pagination({
            dataSource: list,
            pageSize: pageSize,
            callback: function (dataOfPage, pagination) {
                const start = (pagination.pageNumber - 1) * pagination.pageSize;
                $body.html(dataOfPage.map((l, i) => rowHtml(l, start + i + 1)).join(''));
                $info.text(`แสดง ${fmt(start + 1)}–${fmt(start + dataOfPage.length)} จาก ${fmt(list.length)} รายการ`);
            }
        });
    }

    // ===== ค่าเริ่มต้น =====
    function setDefaultDates() {
        const to = new Date();
        const from = new Date();
        from.setDate(from.getDate() - DEFAULT_DAYS);
        $('#logDateFrom').val(toInputDate(from));
        $('#logDateTo').val(toInputDate(to));
    }

    // ===== Events =====
    $('#logSearchBtn').on('click', loadLogs);

    $('#logSearch').on('keydown', function (e) {
        if (e.key === 'Enter') { e.preventDefault(); loadLogs(); }
    });

    $('#logHeader, #logDateFrom, #logDateTo').on('change', loadLogs);

    $('#logResetBtn').on('click', function () {
        $('#logSearch').val('');
        $('#logHeader').val('');
        setDefaultDates();
        currentLevel = '';
        $('.log-level').removeClass('is-active').filter('[data-level=""]').addClass('is-active');
        loadLogs();
    });

    $('.log-levels').on('click', '.log-level', function () {
        $('.log-level').removeClass('is-active');
        $(this).addClass('is-active');
        currentLevel = $(this).data('level') || '';
        render();
    });

    $('#logPageSize').on('change', render);

    $body.on('click', '.log-detail', function () {
        $(this).toggleClass('is-open');
    });

    // ===== Start =====
    setDefaultDates();
    loadHeaders();
    loadLogs();
});