(function () {
    // ลำดับและสีของกะ (key ต้องตรงกับค่าที่ API ส่งมา)
    const SHIFTS = [
        { key: 'DAY', label: 'Day',  color: '#4fa3a7' },
        { key: 'A',   label: 'กะ A', color: '#f5b942' },
        { key: 'B',   label: 'กะ B', color: '#ff8a80' },
        { key: 'C',   label: 'กะ C', color: '#9b8ce0' }
    ];
    const shiftOf = k => SHIFTS.find(s => s.key === String(k ?? '').trim().toUpperCase());

    let chart = null;
    let rows = [];        // [{ eventId, eventName, empId, name, dept, shift, received, receivedAt }]
    let events = [];      // ผลจาก summarize()
    const modal = { eventId: '', shift: '', status: 'received', keyword: '' };

    // ===== ข้อมูล =====
    // [{ id, name }]
    async function loadEvents(year, month) {
        return await $.ajax({ url: BASE_URL + 'api/report/events', type: 'GET', data: { year, month }, cache: false });
    }

    // { events: [{ id, name, recDate, schedules: { DAY, A, B, C } }],
    //   rows:   [{ eventId, eventName, empId, name, dept, shift, received, receivedAt }] }
    async function loadData(year, month, eventId) {
        return await $.ajax({ url: BASE_URL + 'api/report/data', type: 'GET', data: { year, month, eventId }, cache: false });
    }

    // ===== คำนวณ =====
    const count = list => {
        const c = { total: list.length, received: 0, pending: 0, unreg: 0 };
        list.forEach(r => {
            if (r.status === 2) c.received++;
            else if (r.status === 1) c.pending++;
            else c.unreg++;
        });
        c.remain = c.total - c.received;
        return c;
    };

    const STATUS_FILTER = {
        all:      () => true,
        received: r => r.status === 2,
        pending:  r => r.status === 1,
        unreg:    r => r.status === 0
    };

    function summarize(eventList, list) {
        return eventList.map(ev => {
            const evRows = list.filter(r => r.eventId === ev.id);
            return {
                id: ev.id,
                name: ev.name,
                schedules: ev.schedules || {},
                rows: evRows,
                all: count(evRows),
                byShift: Object.fromEntries(SHIFTS.map(s => [s.key, count(evRows.filter(r => shiftOf(r.shift) === s))]))
            };
        });
    }

    const filterRows = (eventId, shift) => rows.filter(r =>
        (!eventId || r.eventId === Number(eventId)) && (!shift || shiftOf(r.shift)?.key === shift));

    // ===== Helpers =====
    const fmt = n => (n || 0).toLocaleString('th-TH');
    const pct = (a, b) => (b ? Math.round((a / b) * 1000) / 10 : 0);
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const fmtTime = iso => new Date(iso).toLocaleString('th-TH',
        { day: 'numeric', month: 'short', year: '2-digit', hour: '2-digit', minute: '2-digit' });
    const fmtDay = d => new Date(d).toLocaleDateString('th-TH', { day: 'numeric', month: 'short', year: '2-digit' });
    const dateTag = d => d ? `<span class="rpt-cell-date" title="วันแจกของ">📅 ${fmtDay(d)}</span>` : '';

    // ช่องตัวเลขในตาราง: "รับแล้ว / ทั้งหมด" + ป้ายคงเหลือ (กดได้ทั้งคู่) + วันแจกของของกะ
    function cell(c, eventId, shift, date) {
        if (!c.total) return `<div class="rpt-cell"><span class="rpt-dash">-</span>${dateTag(date)}</div>`;
        const data = `data-event="${eventId}" data-shift="${shift}"`;
        const link = (status, cls, text, title) =>
            `<button type="button" class="rpt-link ${cls}" ${data} data-status="${status}" title="${title}">${text}</button>`;
        const tags = c.remain
            ? [c.pending ? link('pending', 'rpt-link--remain', `⏳ ${fmt(c.pending)}`, 'ลงทะเบียนแล้ว ยังไม่รับ') : '',
               c.unreg ? link('unreg', 'rpt-link--unreg', `❌ ${fmt(c.unreg)}`, 'ยังไม่ลงทะเบียน') : ''].join('')
            : link('received', 'rpt-link--done', '✔ ครบ', 'รับครบทุกคน');
        return `<div class="rpt-cell">
            <span class="rpt-cell-main">
                ${link('received', 'rpt-link--received', fmt(c.received), 'ดูรายชื่อคนที่รับแล้ว')}
                ${link('all', 'rpt-of', '/ ' + fmt(c.total), 'ดูรายชื่อทั้งหมด')}
            </span>
            <span class="rpt-mini-bar"><span style="width:${pct(c.received, c.total)}%"></span></span>
            <span class="rpt-cell-tags">${tags}</span>
            ${dateTag(date)}
        </div>`;
    }

    // ===== Render =====
    function renderStats() {
        const c = count(rows);
        // $('#statTotal').text(fmt(c.total));
        $('#statReceived').text(fmt(c.received));
        $('#statRemain').text(fmt(c.pending));
        $('#statPercent').text(pct(c.received, c.total) + '%');
        $('#statUnreg').text(fmt(c.unreg));
        
        const evCount = new Set(rows.map(r => r.eventId)).size;
        const empCount = new Set(rows.map(r => String(r.empId ?? '').trim())).size;
        $('#statTotalLabel').text(evCount > 1 ? 'สิทธิ์ทั้งหมด' : 'พนักงานทั้งหมด');
        $('#statTotal').text(fmt(empCount));
        $('#statTotalSub').text(evCount > 1 ? `ยอดสิทธิ์รวม ${fmt(c.total)} สิทธิ์ (จาก ${fmt(evCount)} กิจกรรม)` : '');
    }

    // แปลง #rrggbb เป็นสีจาง ใช้กับส่วน "ยังไม่รับ"
    const fade = (hex, a) => {
        const n = parseInt(hex.slice(1), 16);
        return `rgba(${n >> 16}, ${(n >> 8) & 255}, ${n & 255}, ${a})`;
    };

    // ตัดชื่อกิจกรรมยาว ๆ เป็นหลายบรรทัด เพื่อไม่ให้ป้ายแกน X ทับกัน
    const wrapLabel = (text, max = 18) => {
        const lines = [];
        String(text ?? '').split(' ').forEach(w => {
            const last = lines[lines.length - 1];
            if (last !== undefined && (last + ' ' + w).length <= max) lines[lines.length - 1] = last + ' ' + w;
            else lines.push(w);
        });
        return lines;
    };

    function renderChart() {
        $('#rptChartEmpty').prop('hidden', events.length > 0);
        if (chart) chart.destroy();

        const PARTS = [
            { part: 'received', suffix: '',                  bg: c => c,             extra: {} },
            { part: 'pending',  suffix: ' (ยังไม่รับ)',       bg: c => fade(c, 0.45), extra: {} },
            { part: 'unreg',    suffix: ' (ยังไม่ลงทะเบียน)', bg: c => fade(c, 0.12),
              extra: { borderWidth: 1.5, borderDash: [4, 3], borderRadius: { topLeft: 6, topRight: 6 }, borderSkipped: 'bottom' } }
        ];

        // แต่ละกะมี 2 dataset ซ้อนกันในแท่งเดียว (stack = key ของกะ): รับแล้ว (สีเข้ม) + ยังไม่รับ (สีจาง)
         const datasets = SHIFTS.flatMap(s => PARTS.map(p => ({
            label: s.label + p.suffix, shiftKey: s.key, part: p.part, stack: s.key,
            data: events.map(e => e.byShift[s.key][p.part]),
            backgroundColor: p.bg(s.color), borderColor: s.color, borderWidth: 0,
            maxBarThickness: 48,
            ...p.extra
        })));

        chart = new Chart(document.getElementById('rptChart'), {
            type: 'bar',
            data: { labels: events.map(e => wrapLabel(e.name)), datasets },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'nearest', intersect: true },
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: {
                            usePointStyle: true,
                            // แสดง legend กะละ 1 อัน + คำอธิบายสีจาง 1 อัน
                            generateLabels: c => [
                                ...SHIFTS.map(s => ({
                                    text: s.label, fillStyle: s.color, strokeStyle: s.color, pointStyle: 'circle',
                                    hidden: !c.isDatasetVisible(c.data.datasets.findIndex(d => d.shiftKey === s.key)),
                                    shiftKey: s.key
                                })),
                                { text: 'สีกลาง = ยังไม่รับ', fillStyle: 'rgba(150,150,150,0.45)', strokeStyle: '#999',
                                  pointStyle: 'rect', shiftKey: null },
                                { text: 'สีจาง = ยังไม่ลงทะเบียน', fillStyle: 'rgba(150,150,150,0.12)', strokeStyle: '#999',
                                  lineDash: [4, 3], pointStyle: 'rect', shiftKey: null }
                            ]
                        },
                        // กด legend แล้วซ่อน/แสดงทั้ง 2 ส่วนของกะนั้นพร้อมกัน
                        onClick: (e, item, legend) => {
                            if (!item.shiftKey) return;
                            const c = legend.chart;
                            c.data.datasets.forEach((d, i) => {
                                if (d.shiftKey === item.shiftKey) c.setDatasetVisibility(i, !c.isDatasetVisible(i));
                            });
                            c.update();
                        }
                    },
                    tooltip: {
                        displayColors: false,
                        padding: 12,
                        bodySpacing: 6,
                        callbacks: {
                            // แสดงครบทุกสถานะของกะนั้น ไม่ว่าจะชี้ส่วนไหนของแท่ง
                            title: items => {
                                const ds = items[0].dataset;
                                const sh = SHIFTS.find(s => s.key === ds.shiftKey).label;
                                return `${events[items[0].dataIndex].name} · ${sh}`;
                            },
                            label: c => {
                                const x = events[c.dataIndex].byShift[c.dataset.shiftKey];
                                return [
                                    `✅ รับของแล้ว ${fmt(x.received)} คน`,
                                    `⏳ ลงทะเบียนแล้ว ยังไม่รับของ ${fmt(x.pending)} คน`,
                                    `❌ ยังไม่ลงทะเบียน ${fmt(x.unreg)} คน`
                                ];
                            },
                            footer: items => {
                                const x = events[items[0].dataIndex].byShift[items[0].dataset.shiftKey];
                                return `รวม ${fmt(x.total)} คน (รับแล้ว ${pct(x.received, x.total)}%)`;
                            }
                        }
                    }
                },
                scales: {
                    x: { stacked: true, grid: { display: false }, ticks: { maxRotation: 0, autoSkip: false } },
                    y: { stacked: true, beginAtZero: true, ticks: { precision: 0 } }
                }
            }
        });
    }

    function renderTable() {
        const cols = SHIFTS.length + 2;
        $('#rptHead').html(`<tr>
            <th>กิจกรรม</th>
            ${SHIFTS.map(s => `<th class="rpt-center"><span class="rpt-shift-head" style="--shift:${s.color}">${esc(s.label)}</span></th>`).join('')}
            <th class="rpt-center">รวม</th></tr>`);

        if (!events.length) {
            $('#rptBody').html(`<tr><td class="rpt-table-empty" colspan="${cols}">ไม่มีข้อมูลในช่วงเวลาที่เลือก</td></tr>`);
            $('#rptFoot').empty();
            return;
        }

        $('#rptBody').html(events.map(e => `<tr>
            <td class="rpt-event-name">${esc(e.name)}</td>
            ${SHIFTS.map(s => `<td class="rpt-center">${cell(e.byShift[s.key], e.id, s.key, e.schedules[s.key])}</td>`).join('')}
            <td class="rpt-center">${cell(e.all, e.id, '')}</td>
        </tr>`).join(''));

        // $('#rptFoot').html(`<tr>
        //     <td>รวมทั้งหมด</td>
        //     ${SHIFTS.map(s => `<td class="rpt-center">${cell(count(filterRows('', s.key)), '', s.key)}</td>`).join('')}
        //     <td class="rpt-center">${cell(count(rows), '', '')}</td>
        // </tr>`);
    }

    // ===== Modal รายชื่อ =====
    function openList(eventId, shift, status) {
        Object.assign(modal, { eventId, shift, status, keyword: '' });
        const ev = events.find(e => e.id === Number(eventId));
        const sh = SHIFTS.find(s => s.key === shift);
        $('#rptListTitle').text(ev ? ev.name : 'ทุกกิจกรรม');
        $('#rptListSub').text(`กะ: ${sh ? sh.label : 'ทุกกะ'}`);
        $('#rptListSearch').val('');
        renderList();
        bootstrap.Modal.getOrCreateInstance(document.getElementById('rptListModal')).show();
    }

    function renderList() {
        const base = filterRows(modal.eventId, modal.shift);
        const c = count(base);
        $('#tabAll').text(fmt(c.total));
        $('#tabReceived').text(fmt(c.received));
        $('#tabRemain').text(fmt(c.pending));
        $('#tabUnreg').text(fmt(c.unreg));
        $('.rpt-modal .rpt-tab').removeClass('is-active')
            .filter(`[data-status="${modal.status}"]`).addClass('is-active');

        const kw = modal.keyword.toLowerCase();
        const list = base
            .filter(STATUS_FILTER[modal.status] || STATUS_FILTER.all)
            .filter(r => !kw || [r.empId, r.name, r.dept].some(v => String(v ?? '').toLowerCase().includes(kw)))
            .sort((a, b) => modal.status === 'received'
                ? String(a.receivedAt).localeCompare(String(b.receivedAt))
                : (b.status - a.status) || String(a.empId).localeCompare(String(b.empId)));

        if (!list.length) {
            const msg = kw ? 'ไม่พบรายชื่อที่ค้นหา' : {
                all:      'ไม่มีรายชื่อพนักงาน',
                received: 'ยังไม่มีผู้รับ',
                pending:  '🎉 ผู้ลงทะเบียนรับครบแล้ว',
                unreg:    '🎉 ลงทะเบียนครบทุกคนแล้ว'
            }[modal.status];
            $('#rptListBody').html(`<tr><td class="rpt-table-empty" colspan="6">${msg}</td></tr>`);
        } else {
            $('#rptListBody').html(list.map((r, i) => {
                const s = shiftOf(r.shift);
                return `<tr>
                    <td class="rpt-center">${i + 1}</td>
                    <td>${esc(r.empId)}</td>
                    <td>${esc(r.name)}</td>
                    <td>${esc(r.dept)}</td>
                    <td class="rpt-center"><span class="rpt-shift-tag" style="background:${s?.color ?? '#999'}">${esc(s?.label ?? r.shift)}</span></td>
                    <td>${r.status === 2
                        ? `<span class="rpt-status rpt-status--received">✅ ${r.receivedAt ? fmtTime(r.receivedAt) : 'รับแล้ว'}</span>`
                        : r.status === 1
                            ? `<span class="rpt-status rpt-status--remain">⏳ ยังไม่รับ</span>`
                            : `<span class="rpt-status rpt-status--unreg">❌ ยังไม่ลงทะเบียน</span>`}</td>
                </tr>`;
            }).join(''));
        }
        const totalOfTab = { all: c.total, received: c.received, pending: c.pending, unreg: c.unreg }[modal.status];
        $('#rptListFoot').text(`แสดง ${fmt(list.length)} จาก ${fmt(totalOfTab)} รายการ`);
    }

    // ===== Events =====
    async function fillEvents() {
        let list = [];
        try {
            list = await loadEvents($('#rptYear').val(), $('#rptMonth').val());
        } catch (xhr) {
            Swal.fire({ icon: 'error', title: 'โหลดรายการกิจกรรมไม่สำเร็จ', text: xhr.responseJSON?.message || xhr.statusText || 'เกิดข้อผิดพลาด' });
        }
        $('#rptEvent').html('<option value="">ทั้งหมด</option>' +
            list.map(e => `<option value="${e.id}">${esc(e.name)}</option>`).join(''));
    }

    async function search() {
        Swal.fire({ title: 'กำลังโหลดข้อมูล...', allowOutsideClick: false, didOpen: () => Swal.showLoading() });
        try {
            const data = await loadData($('#rptYear').val(), $('#rptMonth').val(), $('#rptEvent').val());
            rows = (data.rows || []).map(r => ({ ...r, status: Number(r.status) || 0 }));
            events = summarize(data.events || [], rows);
            renderStats();
            renderChart();
            renderTable();
            Swal.close();
        } catch (err) {
            console.error(err);
            const msg = err?.responseJSON?.message
                || err?.message
                || (err?.status !== undefined ? `HTTP ${err.status} ${err.statusText || ''}` : '')
                || 'เกิดข้อผิดพลาด';
            Swal.fire({ icon: 'error', title: 'โหลดข้อมูลรายงานไม่สำเร็จ', text: msg });
        }
    }

    $(document).on('click', '.rpt-table--summary .rpt-link', function () {
        const $b = $(this);
        openList(String($b.data('event') ?? ''), String($b.data('shift') ?? ''), $b.data('status'));
    });

    $('.rpt-modal .rpt-tab').on('click', function () {
        modal.status = $(this).data('status');
        renderList();
    });

    let timer;
    $('#rptListSearch').on('input', function () {
        clearTimeout(timer);
        timer = setTimeout(() => { modal.keyword = this.value.trim(); renderList(); }, 300);
    });

    $('#rptYear, #rptMonth').on('change', fillEvents);
    $('#rptSearch').on('click', search);
    

    // ดึงชื่อไฟล์จาก Content-Disposition (รองรับชื่อภาษาไทยใน filename*)
    function fileNameFrom(header, fallback) {
        if (!header) return fallback;
        const utf8 = /filename\*=UTF-8''([^;]+)/i.exec(header);
        if (utf8) return decodeURIComponent(utf8[1]);
        const plain = /filename="?([^";]+)"?/i.exec(header);
        return plain ? plain[1] : fallback;
    }

    async function exportExcel() {
        if (!rows.length) {
            Swal.fire('ไม่มีข้อมูล', 'กรุณากดค้นหาข้อมูลก่อน Export', 'info');
            return;
        }

        Swal.fire({
            title: 'กำลัง Export Excel...',
            text: 'กรุณารอสักครู่',
            allowOutsideClick: false,
            allowEscapeKey: false,
            didOpen: () => Swal.showLoading()
        });

        const url = BASE_URL + 'api/report/export?' + $.param({
            year: $('#rptYear').val(),
            month: $('#rptMonth').val(),
            eventId: $('#rptEvent').val()
        });

        try {
            const res = await fetch(url, { method: 'GET', credentials: 'same-origin', cache: 'no-store' });

            if (!res.ok) {
                let msg = res.statusText || ('HTTP ' + res.status);
                try { msg = (await res.json()).message || msg; } catch (e) { /* ไม่ใช่ JSON */ }
                throw new Error(msg);
            }

            const type = res.headers.get('Content-Type') || '';
            if (!type.includes('spreadsheetml')) {
                // เช่น session หมดแล้วโดน redirect ไปหน้า login
                throw new Error('ไฟล์ที่ได้รับไม่ใช่ Excel (session อาจหมดอายุ กรุณาเข้าสู่ระบบใหม่)');
            }

            const blob = await res.blob();
            const fileName = fileNameFrom(res.headers.get('Content-Disposition'), 'Report.xlsx');
            const link = document.createElement('a');
            link.href = URL.createObjectURL(blob);
            link.download = fileName;
            document.body.appendChild(link);
            link.click();
            link.remove();
            setTimeout(() => URL.revokeObjectURL(link.href), 1000);

            Swal.fire({ icon: 'success', title: 'Export เสร็จแล้ว', text: fileName, timer: 2500, showConfirmButton: false });
        } catch (err) {
            Swal.fire({ icon: 'error', title: 'Export ล้มเหลว', text: err.message || 'เกิดข้อผิดพลาด' });
        }
    }

    $('#rptExport').on('click', exportExcel);

    // ===== Init =====
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    const thisYear = new Date().getFullYear();
    for (let y = thisYear; y >= thisYear - 4; y--) $('#rptYear').append(`<option value="${y}">${y + 543}</option>`);
    $('#rptMonth').val(String(new Date().getMonth() + 1));
    fillEvents().then(search);
})();