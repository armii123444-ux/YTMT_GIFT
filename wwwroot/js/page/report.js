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
    // TODO: เปลี่ยนเป็นเรียก API จริง
    async function loadEvents(year, month) {
        return [
            { id: 2, name: 'ของขวัญปีใหม่ 2570' },
            { id: 1, name: 'Test Gift' },
            { id: 3, name: 'วันเกิดพนักงาน' }
        ];
    }

    // TODO: เปลี่ยนเป็นเรียก API จริง ให้คืนค่าเป็นรูปแบบเดียวกับ mock
    async function loadData(year, month, eventId) {
        const depts = ['Production', 'QC', 'Warehouse', 'Maintenance', 'HR', 'IT'];
        const plan = {
            2: { name: 'ของขวัญปีใหม่ 2570', DAY: [60, 52], A: [48, 30], B: [45, 41], C: [40, 18] },
            1: { name: 'Test Gift',          DAY: [20, 20], A: [15, 9],  B: [12, 12], C: [10, 4] },
            3: { name: 'วันเกิดพนักงาน',      DAY: [8, 5] }
        };
        const list = [];
        let n = 1;
        Object.entries(plan).forEach(([id, p]) => {
            SHIFTS.forEach(s => {
                const [total, got] = p[s.key] || [0, 0];
                for (let i = 0; i < total; i++, n++) {
                    list.push({
                        eventId: Number(id), eventName: p.name,
                        empId: 'RP' + String(26000 + n).padStart(5, '0'),
                        name: `พนักงาน ทดสอบ ${n}`,
                        dept: depts[n % depts.length],
                        shift: s.key,
                        received: i < got,
                        receivedAt: i < got ? `2026-12-20T${String(8 + (i % 10)).padStart(2, '0')}:${String(i % 60).padStart(2, '0')}:00` : null
                    });
                }
            });
        });
        return list.filter(r => !eventId || r.eventId === Number(eventId));
    }

    // ===== คำนวณ =====
    const count = list => {
        const received = list.filter(r => r.received).length;
        return { total: list.length, received, remain: list.length - received };
    };

    function summarize(list) {
        const map = new Map();
        list.forEach(r => {
            if (!map.has(r.eventId)) map.set(r.eventId, { id: r.eventId, name: r.eventName, rows: [] });
            map.get(r.eventId).rows.push(r);
        });
        return [...map.values()].map(e => ({
            ...e,
            all: count(e.rows),
            byShift: Object.fromEntries(SHIFTS.map(s => [s.key, count(e.rows.filter(r => shiftOf(r.shift) === s))]))
        }));
    }

    const filterRows = (eventId, shift) => rows.filter(r =>
        (!eventId || r.eventId === Number(eventId)) && (!shift || shiftOf(r.shift)?.key === shift));

    // ===== Helpers =====
    const fmt = n => (n || 0).toLocaleString('th-TH');
    const pct = (a, b) => (b ? Math.round((a / b) * 1000) / 10 : 0);
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const fmtTime = iso => new Date(iso).toLocaleString('th-TH',
        { day: 'numeric', month: 'short', year: '2-digit', hour: '2-digit', minute: '2-digit' });

    // ช่องตัวเลขในตาราง: "รับแล้ว / ทั้งหมด" + ป้ายคงเหลือ (กดได้ทั้งคู่)
    function cell(c, eventId, shift) {
        if (!c.total) return '<span class="rpt-dash">-</span>';
        const data = `data-event="${eventId}" data-shift="${shift}"`;
        const remain = c.remain
            ? `<button type="button" class="rpt-link rpt-link--remain" ${data} data-status="remain">เหลือ ${fmt(c.remain)}</button>`
            : `<button type="button" class="rpt-link rpt-link--done" ${data} data-status="received">✔ ครบ</button>`;
        return `<div class="rpt-cell">
            <span class="rpt-cell-main">
                <button type="button" class="rpt-link rpt-link--received" ${data} data-status="received"
                        title="ดูรายชื่อคนที่รับแล้ว">${fmt(c.received)}</button>
                <span class="rpt-of">/ ${fmt(c.total)}</span>
            </span>
            <span class="rpt-mini-bar"><span style="width:${pct(c.received, c.total)}%"></span></span>
            ${remain}
        </div>`;
    }

    // ===== Render =====
    function renderStats() {
        const c = count(rows);
        $('#statTotal').text(fmt(c.total));
        $('#statReceived').text(fmt(c.received));
        $('#statRemain').text(fmt(c.remain));
        $('#statPercent').text(pct(c.received, c.total) + '%');
    }

    function renderChart() {
        $('#rptChartEmpty').prop('hidden', events.length > 0);
        if (chart) chart.destroy();
        chart = new Chart(document.getElementById('rptChart'), {
            type: 'bar',
            data: {
                labels: events.map(e => e.name),
                datasets: SHIFTS.map(s => ({
                    label: s.label,
                    data: events.map(e => e.byShift[s.key].received),
                    backgroundColor: s.color,
                    borderRadius: 6,
                    maxBarThickness: 48
                }))
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'bottom', labels: { usePointStyle: true } },
                    tooltip: {
                        callbacks: {
                            label: c => {
                                const x = events[c.dataIndex].byShift[SHIFTS[c.datasetIndex].key];
                                return ` ${c.dataset.label}: รับแล้ว ${fmt(x.received)} / ${fmt(x.total)} คน`;
                            }
                        }
                    }
                },
                scales: {
                    x: { grid: { display: false } },
                    y: { beginAtZero: true, ticks: { precision: 0 } }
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
            ${SHIFTS.map(s => `<td class="rpt-center">${cell(e.byShift[s.key], e.id, s.key)}</td>`).join('')}
            <td class="rpt-center">${cell(e.all, e.id, '')}</td>
        </tr>`).join(''));

        $('#rptFoot').html(`<tr>
            <td>รวมทั้งหมด</td>
            ${SHIFTS.map(s => `<td class="rpt-center">${cell(count(filterRows('', s.key)), '', s.key)}</td>`).join('')}
            <td class="rpt-center">${cell(count(rows), '', '')}</td>
        </tr>`);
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
        $('#tabReceived').text(fmt(c.received));
        $('#tabRemain').text(fmt(c.remain));
        $('.rpt-modal .rpt-tab').removeClass('is-active')
            .filter(`[data-status="${modal.status}"]`).addClass('is-active');

        const kw = modal.keyword.toLowerCase();
        const list = base
            .filter(r => (modal.status === 'received') === r.received)
            .filter(r => !kw || [r.empId, r.name, r.dept].some(v => String(v ?? '').toLowerCase().includes(kw)))
            .sort((a, b) => modal.status === 'received'
                ? String(a.receivedAt).localeCompare(String(b.receivedAt))
                : a.empId.localeCompare(b.empId));

        if (!list.length) {
            const msg = kw ? 'ไม่พบรายชื่อที่ค้นหา' : (modal.status === 'remain' ? '🎉 รับครบทุกคนแล้ว' : 'ยังไม่มีผู้รับ');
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
                    <td>${r.received
                        ? `<span class="rpt-status rpt-status--received">✅ ${fmtTime(r.receivedAt)}</span>`
                        : `<span class="rpt-status rpt-status--remain">⏳ ยังไม่รับ</span>`}</td>
                </tr>`;
            }).join(''));
        }
        $('#rptListFoot').text(`แสดง ${fmt(list.length)} จาก ${fmt(modal.status === 'received' ? c.received : c.remain)} รายการ`);
    }

    // ===== Events =====
    async function fillEvents() {
        const list = await loadEvents($('#rptYear').val(), $('#rptMonth').val());
        $('#rptEvent').html('<option value="">ทั้งหมด</option>' +
            list.map(e => `<option value="${e.id}">${esc(e.name)}</option>`).join(''));
    }

    async function search() {
        Swal.fire({ title: 'กำลังโหลดข้อมูล...', allowOutsideClick: false, didOpen: () => Swal.showLoading() });
        try {
            rows = await loadData($('#rptYear').val(), $('#rptMonth').val(), $('#rptEvent').val());
            events = summarize(rows);
            renderStats();
            renderChart();
            renderTable();
            Swal.close();
        } catch (err) {
            Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: 'โหลดข้อมูลรายงานไม่สำเร็จ' });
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
    $('#rptExport').on('click', () => Swal.fire('ยังไม่เปิดใช้งาน', 'จะเพิ่ม Export Excel หลังเชื่อม API', 'info'));

    // ===== Init =====
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    const thisYear = new Date().getFullYear();
    for (let y = thisYear; y >= thisYear - 4; y--) $('#rptYear').append(`<option value="${y}">${y + 543}</option>`);
    $('#rptMonth').val(String(new Date().getMonth() + 1));
    fillEvents().then(search);
})();