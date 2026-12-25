(function () {

        // ลำดับและสีของกะ (ให้ตรงกับหน้า Report)
    const SHIFTS = [
        { key: 'DAY', label: 'Day',  color: '#4fa3a7' },
        { key: 'A',   label: 'กะ A', color: '#f5b942' },
        { key: 'B',   label: 'กะ B', color: '#ff8a80' },
        { key: 'C',   label: 'กะ C', color: '#9b8ce0' }
    ];
    const shiftOf = k => SHIFTS.find(s => s.key === String(k ?? '').trim().toUpperCase());

    const STATUS = {
        1: { text: 'ยังไม่รับของ', icon: '⏳', cls: 'ans-status--wait' },
        2: { text: 'รับของแล้ว',   icon: '✅', cls: 'ans-status--done' }
    };
    let eventList = [];
    const detail = { event: null, questions: [], schedules: [], rows: [], status: '', shift: '', keyword: '' };

    // ===== ข้อมูล (mock) =====
    // TODO: เปลี่ยนเป็น $.get('/Answer/GetEvents')
    async function loadEvents() {
         return await $.ajax({ url: BASE_URL + 'api/answer/events', type: 'GET', cache: false });
    }

    async function reloadEvents() {
        $('#ansEventBody').html('<tr><td class="ans-empty" colspan="7">กำลังโหลด...</td></tr>');
        try {
            eventList = await loadEvents();
        } catch (xhr) {
            eventList = [];
            Swal.fire({ icon: 'error', title: 'โหลดรายการกิจกรรมไม่สำเร็จ', text: xhr.responseJSON?.message || xhr.statusText || 'เกิดข้อผิดพลาด' });
        }
        renderEvents();
    }

    // TODO: เปลี่ยนเป็น $.get('/Answer/GetDetail', { eventId })
    // รูปแบบ: { questions: [{ id, no, text }],
    //          schedules: [{ shift: 'DAY', date: '2026-12-20', startTime: '08:00', endTime: '17:00' }],
    //          rows: [{ empId, empName, shiftNew, status, answers: { [questionId]: 'คำตอบ' } }] }
    async function loadDetail(eventId) {
        return await $.ajax({ url: BASE_URL + 'api/answer/detail', type: 'GET', data: { eventId }, cache: false });
    }

    // ===== Helpers =====
    const fmt = n => (n || 0).toLocaleString('th-TH');
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const fmtDate = d => d ? new Date(d).toLocaleDateString('th-TH', { day: 'numeric', month: 'short', year: 'numeric' }) : '-';
    const fmtDay = d => new Date(d).toLocaleDateString('th-TH', { weekday: 'short', day: 'numeric', month: 'short', year: '2-digit' });
    const shiftTag = k => {
        const s = shiftOf(k);
        return s ? `<span class="ans-shift-tag" style="background:${s.color}">${s.label}</span>`
                 : `<span class="ans-no-answer">${esc(k) || '—'}</span>`;
    };

    // ===== ตารางกิจกรรม =====
    function renderEvents() {
        const kw = $('#ansEventSearch').val().trim().toLowerCase();
        const list = eventList.filter(e => !kw || (e.name || '').toLowerCase().includes(kw));
        const $tbody = $('#ansEventBody');
        const $pager = $('#ansEventPager');

        if ($pager.data('pagination')) $pager.pagination('destroy');

        if (!list.length) {
            $tbody.html('<tr><td class="ans-empty" colspan="7">ไม่พบกิจกรรม</td></tr>');
            return;
        }

        $pager.pagination({
            dataSource: list,
            pageSize: 10,
            callback: function (dataOfPage, pagination) {
                $tbody.html(dataOfPage.map((e, index) => {
                    const no = (pagination.pageNumber - 1) * pagination.pageSize + index + 1;
                    return `<tr>
                        <td class="ans-center">${no}</td>
                        <td class="ans-event-name">${esc(e.name)}</td>
                        <td class="ans-date">${fmtDate(e.recDate)}</td>
                        <td class="ans-center"><span class="ans-pill">${fmt(e.questionCount)} ข้อ</span></td>
                        <td class="ans-center"><span class="ans-pill ans-pill--gold">${fmt(e.registered)}</span></td>
                        <td class="ans-center"><span class="ans-pill ans-pill--green">${fmt(e.received)}</span></td>
                        <td class="ans-center">
                            <button type="button" class="ans-btn ans-btn--view" data-id="${e.id}">👁️ ดูคำตอบ</button>
                        </td>
                    </tr>`;
                }).join(''));
            }
        });
    }

    // ===== Modal รายละเอียด =====
    async function openDetail(eventId) {
        const ev = eventList.find(e => e.id === eventId);
        Swal.fire({ title: 'กำลังโหลดข้อมูล...', allowOutsideClick: false, didOpen: () => Swal.showLoading() });
        try {
            const data = await loadDetail(eventId);
            Object.assign(detail, {
                event: ev, questions: data.questions || [], schedules: data.schedules || [], rows: data.rows || [],
                status: '', shift: '', keyword: ''
            });
            Swal.close();
        }catch (xhr) {
            Swal.fire({ icon: 'error', title: 'โหลดคำตอบไม่สำเร็จ', text: xhr.responseJSON?.message || xhr.statusText || 'เกิดข้อผิดพลาด' });
            return;
        }

        $('#ansDetailTitle').text(ev.name);
        $('#ansDetailSub').text(`สร้างเมื่อ ${fmtDate(ev.recDate)} · คำถาม ${detail.questions.length} ข้อ`);
        $('#ansDetailSearch').val('');

        $('#ansQuestions').html(detail.questions.length
            ? detail.questions.map(q => `<span class="ans-q"><span class="ans-q-no">Q${q.no}</span>${esc(q.text)}${q.required ? '<span class="ans-q-req" title="ต้องตอบ">*</span>' : ''}</span>`).join('')
            : '<span class="ans-foot">กิจกรรมนี้ไม่มีคำถาม</span>');

        $('#ansDetailHead').html(`<tr>
            <th class="ans-center">#</th>
            <th class="ans-col-sticky">รหัสพนักงาน</th>
            <th>ชื่อ - นามสกุล</th>
            <th class="ans-center">กะ</th>
            <th class="ans-center">สถานะ</th>
            ${detail.questions.map(q => `<th class="ans-col-q" title="${esc(q.text)}"><span class="ans-q-head"><span class="ans-q-no">Q${q.no}</span>${esc(q.text)}</span></th>`).join('')}
        </tr>`);

        renderDetail();
        bootstrap.Modal.getOrCreateInstance(document.getElementById('ansDetailModal')).show();
    }

    // แถบตารางวันแจกของแต่ละกะ + จำนวนคนรับแล้ว/ลงทะเบียน (กดเพื่อกรองตามกะ)
    function renderSchedules() {
        const sch = Object.fromEntries(detail.schedules.map(x => [String(x.shift).toUpperCase(), x]));
        $('#ansSchedules').html(SHIFTS.map(s => {
            const x = sch[s.key];
            const rows = detail.rows.filter(r => shiftOf(r.shiftNew) === s);
            const done = rows.filter(r => r.status === 2).length;
            const time = x?.startTime ? `🕘 ${esc(x.startTime)}${x.endTime ? ' - ' + esc(x.endTime) : ''} น.` : '';
            return `<button type="button" class="ans-sch ${detail.shift === s.key ? 'is-active' : ''} ${x ? '' : 'is-none'}"
                            data-shift="${s.key}" style="--shift:${s.color}" title="กดเพื่อกรองเฉพาะ ${s.label}">
                <span class="ans-sch-head">${shiftTag(s.key)}<span class="ans-sch-count">✅ ${fmt(done)} / ${fmt(rows.length)}</span></span>
                <span class="ans-sch-date">${x?.date ? '📅 ' + fmtDay(x.date) : 'ไม่มีรอบแจก'}</span>
                ${time ? `<span class="ans-sch-time">${time}</span>` : ''}
            </button>`;
        }).join(''));
    }

    function renderDetail() {
        renderSchedules();
        const all = detail.shift ? detail.rows.filter(r => shiftOf(r.shiftNew)?.key === detail.shift) : detail.rows;
        $('#ansCntAll').text(fmt(all.length));
        $('#ansCntWait').text(fmt(all.filter(r => r.status === 1).length));
        $('#ansCntDone').text(fmt(all.filter(r => r.status === 2).length));
        $('.ans-modal .ans-tab').removeClass('is-active').filter(`[data-status="${detail.status}"]`).addClass('is-active');

        const kw = detail.keyword.toLowerCase();
        const list = all
            .filter(r => !detail.status || r.status === Number(detail.status))
            .filter(r => !kw || [r.empId, r.empName, shiftOf(r.shiftNew)?.label ?? r.shiftNew, ...Object.values(r.answers || {})]
                .some(v => String(v ?? '').toLowerCase().includes(kw)));

        const cols = 5 + detail.questions.length;
        if (!list.length) {
            $('#ansDetailBody').html(`<tr><td class="ans-empty" colspan="${cols}">${kw ? 'ไม่พบข้อมูลที่ค้นหา' : 'ยังไม่มีผู้ลงทะเบียน'}</td></tr>`);
        } else {
            $('#ansDetailBody').html(list.map((r, i) => {
                const st = STATUS[r.status] || { text: '-', icon: '', cls: '' };
                return `<tr>
                    <td class="ans-center">${i + 1}</td>
                    <td class="ans-col-sticky ans-emp-id">${esc(r.empId)}</td>
                    <td class="ans-emp-name">${esc(r.empName)}</td>
                    <td class="ans-center">${shiftTag(r.shiftNew)}</td>
                    <td class="ans-center"><span class="ans-status ${st.cls}">${st.icon} ${st.text}</span></td>
                    ${detail.questions.map(q => {
                        const a = (r.answers || {})[q.id];
                        return `<td class="ans-col-q">${a
                            ? `<span class="ans-answer" title="${esc(a)}">${esc(a)}</span>`
                            : '<span class="ans-no-answer">—</span>'}</td>`;
                    }).join('')}
                </tr>`;
            }).join(''));
        }
        const sh = shiftOf(detail.shift);
        $('#ansDetailFoot').text(`แสดง ${fmt(list.length)} จาก ${fmt(all.length)} คน${sh ? ` (เฉพาะ ${sh.label})` : ''}`);
    }

    // ===== Events =====
    $(document).on('click', '.ans-btn--view', function () {
        openDetail(Number($(this).data('id')));
    });

    $('.ans-modal .ans-tab').on('click', function () {
        detail.status = String($(this).data('status') ?? '');
        renderDetail();
    });

    // กดการ์ดกะซ้ำเพื่อยกเลิกการกรอง
    $(document).on('click', '#ansSchedules .ans-sch', function () {
        const key = String($(this).data('shift'));
        detail.shift = detail.shift === key ? '' : key;
        renderDetail();
    });

    let timer;
    $('#ansDetailSearch').on('input', function () {
        clearTimeout(timer);
        timer = setTimeout(() => { detail.keyword = this.value.trim(); renderDetail(); }, 300);
    });

    $('#ansEventSearch').on('input', renderEvents);
    // $('#ansSync').on('click', () => Swal.fire('ยังไม่เปิดใช้งาน', 'จะเชื่อม Firebase ในขั้นตอนหลังบ้าน', 'info'));

    $('#ansSync').on('click', function () {
        Swal.fire({ title: 'กำลังดึงข้อมูลจาก Firebase...', text: 'ลงทะเบียน → คำตอบ', allowOutsideClick: false, didOpen: () => Swal.showLoading() });
        const line = (title, r) => `<b>${title}</b>: ทั้งหมด ${fmt(r.total)} · เพิ่มใหม่ ${fmt(r.inserted)} · อัปเดต ${fmt(r.updated)}`;
        $.post(BASE_URL + 'api/answer/syncregister')
            .done(res => {
                Swal.fire({
                    icon: 'success', title: 'ดึงข้อมูลเรียบร้อย',
                    html: `${line('📝 ลงทะเบียน', res.register)}<br>${line('💬 คำตอบ', res.answer)}`
                });
                loadEvents().then(list => { eventList = list; renderEvents(); });
            })
            .fail(xhr => {
                const r = xhr.responseJSON;
                Swal.fire({
                    icon: 'error', title: 'ดึงข้อมูลไม่สำเร็จ',
                    html: r ? `${esc(r.message)}${r.register?.success ? '<br><small>(ข้อมูลลงทะเบียนบันทึกแล้ว)</small>' : ''}` : 'เชื่อมต่อเซิร์ฟเวอร์ไม่ได้'
                });
            });
    });


    // Export Excel ตามกะ/สถานะที่เลือกอยู่
    $('#ansExport').on('click', function () {
        if (!detail.event) return;
        const qs = $.param({ eventId: detail.event.id, shift: detail.shift || '', status: detail.status || '' });
        window.location.href = BASE_URL + 'api/answer/export?' + qs;
    });

    // ===== Init =====
    reloadEvents();
})();