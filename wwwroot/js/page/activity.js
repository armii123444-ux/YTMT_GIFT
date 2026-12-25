let ALL_ACTIVITIES = [];   // ข้อมูลทั้งหมดจาก API
let searchTimer;

let EDIT_ID = null;     // null = โหมดเพิ่ม
let EDIT_DATA = null;

let qrMade = false;
$(document).ready(function () {
    fetchData();
    // พิมพ์แล้วรอ 300ms ค่อยค้นหา (ไม่ค้นทุกตัวอักษร)
    $('#activitySearch').on('input search', function () {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(applySearch, 300);
    });

    $('#activityModal').on('hidden.bs.modal', function () {
        $('#activityForm')[0].reset();
        $('#PROMISE_QUESTION_ID').val('');
        EDIT_ID = null;
        EDIT_DATA = null;
        setModalMode(false);
    });

    $('#activityModal').on('show.bs.modal', async function () {
        await loadShifts();
        if (EDIT_DATA) await fillForm(EDIT_DATA);   // ต้องรอ render กะเสร็จก่อนค่อยเติมค่า
    });

    $('#btnAddQuestion').on('click', async function () {
        if ($('#questionList .act-q-card').length >= MAX_QUESTIONS) return;
        const $card = $(await questionTemplate()).appendTo('#questionList');
        refreshQuestions();
        $card.find('.act-q-input').trigger('focus');
    });

    $(document).on('click', '.act-q-remove', function () {
        $(this).closest('.act-q-card').remove();
        refreshQuestions();
    });

    $('#activityForm').on('reset', function () {
        clearQuestions();
        setTimeout(togglePromiseSize); // รอให้ reset ค่า checkbox เสร็จก่อน
    });

    // submit form
    $('#activityForm').on('submit', async function (e) {
        e.preventDefault();

        // ===== 1. ข้อมูลกิจกรรม =====
        const eventName       = $('#EVENT_NAME').val().trim();
        const eventNameEN       = $('#EVENT_NAME_EN').val().trim();
        const eventAdditional = $('#EVENT_ADDITIONAL').is(':checked'); // true / false
        const promiseSizeDigits = eventAdditional ? (parseInt($('#PROMISE_SIZE_DIGITS').val(), 10) || 0) : null;

        // ===== 2. ตารางวันที่ แยกตามกะ =====
        const schedules = [];
        $('#shiftList .act-shift-row').each(function (i) {
            schedules.push({
                SHIFT_WORK:    parseInt($(this).find('input[type=hidden]').val(), 10),
                SHIFT_NAME:    $(this).find('.act-shift-tag').text().trim(),
                SCHEDULE_DATE: $(this).find('.act-shift-date').val(),                // yyyy-MM-dd
                START_TIME:    $(this).find('[name$=".START_TIME"]').val() || '',     // HH:mm (24 ชม.)
                END_TIME:      $(this).find('[name$=".END_TIME"]').val()   || ''      // HH:mm (24 ชม.)
            });
        });

        // ===== 3. คำถามเพิ่มเติม =====
        const questions = [];
        $('#questionList .act-q-card').each(function (i) {
            questions.push({
                ID:           parseInt($(this).find('[data-field="ID"]').val(), 10) || null, 
                QUESTION_NO:   i + 1,
                QUESTION: $(this).find('[data-field="QUESTION"]').val().trim(),
                SIZE_DIGITS:   parseInt($(this).find('[data-field="SIZE_DIGITS"]').val(), 10) || 0,
                SEQ_QUSETION:  $(this).find('[data-field="SEQ_QUSETION"]').is(':checked')
            });
        });

        // ===== 4. ตรวจสอบข้อมูล =====
        const errors = [];
        if (!eventName) errors.push('กรุณากรอกชื่อกิจกรรม');
        if (!eventNameEN) errors.push('กรุณากรอกชื่อกิจกรรม (ภาษาอังกฤษ)');

        schedules.forEach(s => {
            if (!s.SCHEDULE_DATE) errors.push(`กรุณาเลือกวันที่ของกะ ${s.SHIFT_NAME}`);
            if (!s.START_TIME)    errors.push(`กรุณากรอกเวลาเริ่มของกะ ${s.SHIFT_NAME}`);
            if (!s.END_TIME)      errors.push(`กรุณากรอกเวลาสิ้นสุดของกะ ${s.SHIFT_NAME}`);
        });

        if (eventAdditional && promiseSizeDigits < 1) errors.push('กรุณากำหนดจำนวนตัวอักษรของคำมั่นสัญญา');

        questions.forEach(q => {
            if (!q.QUESTION) errors.push(`กรุณากรอกคำถามที่ ${q.QUESTION_NO}`);
            if (q.SIZE_DIGITS < 1)  errors.push(`คำถามที่ ${q.QUESTION_NO}: จำนวนตัวอักษรต้องมากกว่า 0`);
        });

        if (questions.length > MAX_QUESTIONS) {
            errors.push(`เพิ่มคำถามได้สูงสุด ${MAX_QUESTIONS} ข้อ`);
        }

        if (errors.length) {
            Swal.fire({ icon: 'warning', title: 'ข้อมูลไม่ครบ', html: errors.join('<br>') });
            return;
        }

        // ===== 5. รวมเป็น object (ไว้ดูโครงสร้าง) =====
        const payload = {
            EVENT_NAME:       eventName,
            EVENT_NAME_EN:    eventNameEN,
            EVENT_ADDITIONAL: eventAdditional,
            REC_BY:           getCookie('PRO_USERNAME') ?? '',
            Schedules:        schedules.map(({ SHIFT_WORK, SCHEDULE_DATE,START_TIME, END_TIME }) => ({ SHIFT_WORK, SCHEDULE_DATE, START_TIME, END_TIME })),
            Questions:        questions.map(({ ID, QUESTION, SIZE_DIGITS, SEQ_QUSETION }) => ({ ID, QUESTION, SIZE_DIGITS, SEQ_QUSETION }))
        };

        // ===== 6. สร้าง FormData (ชื่อ key ตรงกับ Model ฝั่ง C#) =====
        const formData = new FormData();

        if (EDIT_ID) {
            formData.append('ID', EDIT_ID);
            const pid = $('#PROMISE_QUESTION_ID').val();
            if (eventAdditional && pid) formData.append('PROMISE_QUESTION_ID', pid);
        }

        formData.append('EVENT_NAME', payload.EVENT_NAME);
        formData.append('EVENT_NAME_EN', payload.EVENT_NAME_EN);
        formData.append('EVENT_ADDITIONAL', payload.EVENT_ADDITIONAL);
        if (eventAdditional) formData.append('PROMISE_SIZE_DIGITS', promiseSizeDigits);
        formData.append('REC_BY', payload.REC_BY);

        payload.Schedules.forEach((s, i) => {
            formData.append(`Schedules[${i}].SHIFT_WORK`, s.SHIFT_WORK);
            formData.append(`Schedules[${i}].SCHEDULE_DATE`, s.SCHEDULE_DATE);
            formData.append(`Schedules[${i}].START_TIME`, s.START_TIME);
            formData.append(`Schedules[${i}].END_TIME`, s.END_TIME);
        });

        payload.Questions.forEach((q, i) => {
             if (q.ID) formData.append(`Questions[${i}].ID`, q.ID);
            formData.append(`Questions[${i}].QUESTION`, q.QUESTION);
            formData.append(`Questions[${i}].SIZE_DIGITS`, q.SIZE_DIGITS);
            formData.append(`Questions[${i}].SEQ_QUSETION`, q.SEQ_QUSETION);
        });

        // ===== 7. console.log ดูข้อมูลก่อนส่ง =====
        // console.group('📦 Add Activity');
        // console.log('EVENT_NAME       :', eventName);
        // console.log('EVENT_ADDITIONAL :', eventAdditional);
        // console.log('REC_BY           :', payload.REC_BY);
        // console.log('Schedules');
        // console.table(schedules);
        // console.log('Questions');
        // console.table(questions);
        // console.log('Payload (object) :', payload);
        // console.log('FormData         :');
        // for (const [key, value] of formData.entries()) {
        //     console.log(`   ${key} =`, value);
        // }
        // console.groupEnd();

       await postForm(formData, !!EDIT_ID);
        
    });

    $('#EVENT_ADDITIONAL').on('change', function () {
        togglePromiseSize();
        if (this.checked) $('#PROMISE_SIZE_DIGITS').trigger('focus');
    });

    $(document).on('click', '.act-icon-btn--qr', function () {
        const id = $(this).data('id');
        const name = $(this).data('name') || '';
        const eventUrl = QR_EVENT_URL + encodeURIComponent(id);

        $('#qrEventName').text(name);
        $('#qrImage').attr('src', QR_IMAGE_URL + id + '?t=' + Date.now());
        $('#qrUrl').attr('href', eventUrl).text(eventUrl);
        $('#btnDownloadQr').attr('href', QR_IMAGE_URL + id + '?download=true');

        bootstrap.Modal.getOrCreateInstance('#qrModal').show();
    });

    $('#btnCopyQrUrl').on('click', async function () {
        const url = $('#qrUrl').text();
        try {
            await navigator.clipboard.writeText(url);
        } catch {
            // http (ไม่ใช่ https) ใช้ clipboard API ไม่ได้ → ใช้วิธีเก่า
            const $t = $('<textarea>').val(url).appendTo('body').trigger('select');
            document.execCommand('copy');
            $t.remove();
        }
        const $btn = $(this).text('✔ คัดลอกแล้ว');
        setTimeout(() => $btn.text('📋 คัดลอกลิงก์'), 1500);
    });

    $('#btnPrintQr').on('click', function () {
        const name = $('<div>').text($('#qrEventName').text()).html();
        const url = $('<div>').text($('#qrUrl').text()).html();
        const img = $('#qrImage')[0].src;
        const w = window.open('', '_blank', 'width=600,height=700');
        w.document.write(`<html><head><title>QR - ${name}</title>
            <style>body{font-family:'Prompt',sans-serif;text-align:center;padding:40px}
            h1{font-size:26px;margin:0 0 20px}img{width:360px;height:360px}
            p{font-size:14px;color:#555;word-break:break-all}</style></head>
            <body><h1>${name}</h1><img src="${img}" onload="window.print();window.close();"><p>${url}</p></body></html>`);
        w.document.close();
    });

    $('#qrModal').on('hidden.bs.modal', function () {
        $('#qrImage').removeAttr('src');
    });

    // edit form
    $(document).on('click', '.act-icon-btn--edit', async function () {
        const id = $(this).data('id');
        try {
            Swal.fire({ title: 'กำลังโหลด', allowOutsideClick: false, didOpen: () => Swal.showLoading() });
            EDIT_DATA = await $.getJSON(BASE_URL + 'api/activity/detail/' + id);
            EDIT_ID = id;
            Swal.close();
            setModalMode(true);
            bootstrap.Modal.getOrCreateInstance('#activityModal').show();
        } catch (xhr) {
            EDIT_ID = EDIT_DATA = null;
            Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: (xhr.responseJSON && xhr.responseJSON.error) || 'โหลดข้อมูลกิจกรรมไม่สำเร็จ' });
        }
    });

    // delete form
    $(document).on('click', '.act-icon-btn--delete', async function () {
        const id = $(this).data('id');
        const name = $(this).data('name') || '';

        const confirm = await Swal.fire({
            icon: 'warning',
            title: 'ยืนยันการลบ',
            html: `ต้องการลบกิจกรรม<br><b>${$('<div>').text(name).html()}</b><br>
                <small class="text-danger">QR Code ของกิจกรรมนี้จะใช้งานไม่ได้</small>`,
            showCancelButton: true,
            confirmButtonText: '🗑️ ลบ',
            cancelButtonText: 'ยกเลิก',
            confirmButtonColor: '#e5534b',
            reverseButtons: true,
            focusCancel: true
        });
        if (!confirm.isConfirmed) return;

        Swal.fire({ title: 'กำลังลบ...', allowOutsideClick: false, allowEscapeKey: false, didOpen: () => Swal.showLoading() });

        try {
            const fd = new FormData();
            fd.append('REC_BY', getCookie('PRO_USERNAME') ?? '');
            await $.ajax({ url: BASE_URL + 'api/activity/deleteactivity/' + id, type: 'POST', data: fd, processData: false, contentType: false });

            await Swal.fire({ icon: 'success', title: 'ลบสำเร็จ', timer: 1500, timerProgressBar: true, showConfirmButton: false });
            await fetchData();
        } catch (xhr) {
            Swal.fire({ icon: 'error', title: 'ลบไม่สำเร็จ', text: (xhr.responseJSON && xhr.responseJSON.error) || 'เกิดข้อผิดพลาด' });
        }
    });        
    
    
    // ๐ QR Code
    $('#adminQrModal').on('shown.bs.modal', function () {
        $('#adminQrLink').attr('href', 'https://ytmt-gift-admin.web.app/').text('https://ytmt-gift-admin.web.app/');
        if (qrMade) return;   // สร้างครั้งเดียวพอ
        new QRCode(document.getElementById('adminQrBox'), {
            text: 'https://ytmt-gift-admin.web.app/',
            width: 220,
            height: 220,
            correctLevel: QRCode.CorrectLevel.M
        });
        qrMade = true;
    });

    $('#adminQrCopy').on('click', async function () {
        try {
            await navigator.clipboard.writeText('https://ytmt-gift-admin.web.app/');
            Swal.fire({ icon: 'success', title: 'คัดลอกลิงก์แล้ว', timer: 1500, showConfirmButton: false });
        } catch {
            Swal.fire('คัดลอกไม่สำเร็จ', 'https://ytmt-gift-admin.web.app/', 'info');   // http (ไม่ใช่ https) อาจใช้ clipboard ไม่ได้
        }
    });

    $('#adminQrDownload').on('click', function () {
        const box = document.getElementById('adminQrBox');
        const canvas = box.querySelector('canvas');
        const src = canvas ? canvas.toDataURL('image/png') : box.querySelector('img')?.src;
        if (!src) return;
        const a = document.createElement('a');
        a.href = src;
        a.download = 'YTMT-Gift-Admin-QR.png';
        a.click();
    });


});
    const SHIFT_COLORS = ['day', 'a', 'b', 'c'];
    let MAX_QUESTIONS = 4; 
    // โหลดจำนวนคำถามสูงสุดจาก config
    AppConfig.load().then(function () {
        MAX_QUESTIONS = AppConfig.getInt('QUESTION_LIMIT', MAX_QUESTIONS);
        $('#questionList .act-q-empty').text(`ยังไม่มีคำถาม กด "เพิ่มคำถาม" เพื่อสร้าง (สูงสุด ${MAX_QUESTIONS} ข้อ)`);
        refreshQuestions();
    });

    console.log('MAX_QUESTIONS:', MAX_QUESTIONS);

    // ===== QR Code =====
    const QR_IMAGE_URL = BASE_URL + 'api/activity/qrcode/';
    // อ่านจาก master key QR_EVENT_URL (ถ้าไม่มีใช้ค่า default)
    let QR_EVENT_URL = 'https://ytmt-gift.web.app/?event=';
    AppConfig.load().then(() => {
        QR_EVENT_URL = AppConfig.get('QR_EVENT_URL', QR_EVENT_URL);
    });

    function pickField(obj, keys) {
        const map = {};
        Object.keys(obj).forEach(k => map[k.toLowerCase().replace(/_/g, '')] = obj[k]);
        for (const key of keys) {
            const v = map[key.toLowerCase().replace(/_/g, '')];
            if (v !== undefined && v !== null) return v;
        }
        return null;
    }
    function renderShifts(shifts) {
        const $list = $('#shiftList').empty();
        if (!shifts.length) {
            $list.append('<div class="act-shift-status">ไม่พบข้อมูลกะ</div>');
            return;
        }
        $.each(shifts, function (i, sh) {
            const id = pickField(sh, ['SHIFT_WORK', 'SHIFT_ID', 'ID', 'VALUE']) ?? (i + 1);
            const name = pickField(sh, ['SHIFT_NAME', 'NAME', 'SHIFT_CODE', 'TEXT']) ?? id;
            const color = SHIFT_COLORS[i % SHIFT_COLORS.length];
            const $row = $('<div class="act-shift-row"></div>');
                        $('<div class="act-shift-tag"></div>').addClass('act-shift-tag--' + color).text(name).appendTo($row);
                        $('<input type="hidden">').attr('name', `Schedules[${i}].SHIFT_WORK`).val(id).appendTo($row);
                        $('<input type="date" class="act-shift-date" required>')
                .attr({ id: 'SCHEDULE_DATE_' + id, name: `Schedules[${i}].SCHEDULE_DATE`, 'aria-label': 'วันที่ ' + name })
                .appendTo($row);
            const $time = $('<div class="act-shift-time"></div>').appendTo($row);
                            $('<input type="time" class="act-shift-date act-shift-time__input" required>')
                                .attr({ name: `Schedules[${i}].START_TIME`, 'aria-label': 'เวลาเริ่ม ' + name, title: 'เวลาเริ่ม' })
                                .appendTo($time);
                            $('<span class="act-shift-time__sep">ถึง</span>').appendTo($time);
                            $('<input type="time" class="act-shift-date act-shift-time__input" required>')
                                .attr({ name: `Schedules[${i}].END_TIME`, 'aria-label': 'เวลาสิ้นสุด ' + name, title: 'เวลาสิ้นสุด' })
                                .appendTo($time);
            $list.append($row);
        });
    }

    async function questionTemplate() {
        return `
            <div class="act-q-card">
                <input type="hidden" data-field="ID" value="" />
                <div class="act-q-top">
                    <span class="act-q-no"></span>
                    <button type="button" class="act-q-remove" title="ลบคำถาม">✕</button>
                </div>
                <input type="text" class="act-q-input" data-field="QUESTION"
                    placeholder="พิมพ์คำถาม เช่น ไซซ์เสื้อที่ต้องการ" maxlength="500" required />
                <div class="act-q-options">
                    <div class="act-q-length">
                        <span>จำนวนตัวอักษรสูงสุดของคำตอบ</span>
                        <input type="number" class="act-q-number" data-field="SIZE_DIGITS"
                            value="100" min="1" max="4000" required />
                    </div>
                    <label class="act-q-required">
                        <input type="checkbox" data-field="SEQ_QUSETION" value="true" checked />
                        <span class="act-q-switch" aria-hidden="true"></span>
                        <span>ต้องตอบ</span>
                    </label>
                </div>
            </div>`;
    }

    // จัดเลขข้อและ name ใหม่ทุกครั้งที่เพิ่ม/ลบ ให้ MVC bind เป็น List ได้ (Questions[0], Questions[1], ...)
    function refreshQuestions() {
        const $cards = $('#questionList .act-q-card');

        $cards.each(function (i) {
            $(this).find('.act-q-no').text('คำถามที่ ' + (i + 1));
            $(this).find('[data-field]').each(function () {
                $(this).attr('name', `Questions[${i}].${$(this).data('field')}`);
            });
        });

        $('#questionList .act-q-empty').toggle($cards.length === 0);
        $('#questionCount').text(`(${$cards.length}/${MAX_QUESTIONS})`);
        $('#btnAddQuestion').prop('disabled', $cards.length >= MAX_QUESTIONS);
    }

    function clearQuestions() {
        $('#questionList .act-q-card').remove();
        refreshQuestions();
    }

    async function loadShifts() {
        $('#shiftList').html('<div class="act-shift-status">⏳ กำลังโหลดข้อมูลกะ...</div>');
        await $.ajax({
            url: BASE_URL + "api/activity/fetchshift",
            type: 'GET',
            dataType: 'json'
        })
        .done(function (res) {
            const shifts = Array.isArray(res) ? res : (res && (res.value || res.data)) || [];
            renderShifts(shifts);
        })
        .fail(function (xhr) {
            const msg = (xhr.responseJSON && xhr.responseJSON.error) || 'โหลดข้อมูลกะไม่สำเร็จ';
            $('#shiftList').empty().append(
                $('<div class="act-shift-status act-shift-status--error"></div>').text('❌ ' + msg)
            );
        });
    }

    function togglePromiseSize() {
        const checked = $('#EVENT_ADDITIONAL').is(':checked');
        $('#promiseSizeBox').prop('hidden', !checked);
        $('#PROMISE_SIZE_DIGITS').prop('disabled', !checked).prop('required', checked);
    }

    function applySearch() {
        const words = ($('#activitySearch').val() || '').toLowerCase().trim().split(/\s+/).filter(Boolean);

        const list = !words.length ? ALL_ACTIVITIES : ALL_ACTIVITIES.filter(a => {
            const text = [
                a.evenT_NAME,
                a.reC_BY,
                a.updatE_BY,
                formatDate(a.reC_DATE),
                formatDate(a.updatE_DATE),
                a.evenT_ADDITIONAL ? "1" : "0"
            ].join(' ').toLowerCase();
            return words.every(w => text.includes(w));
        });

        renderTable(list);
    }

    // แสดงตาราง + แบ่งหน้า
    function renderTable(list) {
        const $tbody = $('#activity-tbody').empty();
        const $pager = $('#pagination-control-activity');

        if ($pager.data('pagination')) $pager.pagination('destroy');
        $pager.empty();

        if (!list.length) {
            const msg = $('#activitySearch').val() ? 'ไม่พบกิจกรรมที่ตรงกับคำค้นหา' : 'ไม่พบข้อมูลกิจกรรม';
            $tbody.append($('<tr></tr>').append($('<td></td>').attr('colspan', 8).addClass('act-center').text(msg)));
            return;
        }

        $pager.pagination({
            dataSource: list,
            pageSize: 20,
            callback: function (dataOfPage, pagination) {
                $tbody.empty();
                dataOfPage.forEach(function (a, index) {

                    const isAdditional =
                            a.evenT_ADDITIONAL === "1" ||
                            a.evenT_ADDITIONAL === 1 ||
                            a.evenT_ADDITIONAL === true;

                    const no = (pagination.pageNumber - 1) * pagination.pageSize + index + 1;
                    const badge = isAdditional
                        ? '<span class="act-badge act-badge--yes">✔ ใช่</span>'
                        : '<span class="act-badge act-badge--no">✖ ไม่ใช่</span>';
                    const name = escapeHtml(a.evenT_NAME);

                    const formatted = String(name ?? '')
                                    .replace(/\s*\|\s*(.+)$/, ' ($1)')
                                    .trim();

                    console.log(a);

                    $tbody.append(`
                        <tr>
                            <td>${no}</td>
                            <td class="act-name">${highlight(formatted)}</td>
                            <td hidden class="act-center">${badge}</td>
                            <td>${escapeHtml(a.reC_NAME)}</td>
                            <td>${formatDate(a.reC_DATE)}</td>
                            <td>${escapeHtml(a.updatE_NAME)}</td>
                            <td>${formatDate(a.updatE_DATE)}</td>
                            <td class="act-center">
                                <div class="act-actions">
                                    <button type="button" class="act-icon-btn act-icon-btn--qr" title="QR Code" data-id="${a.id}" data-name="${name}">🔳</button>
                                    <button type="button" class="act-icon-btn act-icon-btn--edit" title="แก้ไข" data-id="${a.id}">✏️</button>
                                    <button type="button" class="act-icon-btn act-icon-btn--delete" title="ลบ" data-id="${a.id}">🗑️</button>
                                </div>
                            </td>
                        </tr>`);
                });
            }
        });
    }

    // กันชื่อกิจกรรมที่มี < > ไปพังหน้าเว็บ
    function escapeHtml(s) {
        return $('<div>').text(s ?? '').html();
    }

    // ไฮไลต์คำที่ค้นหาในชื่อกิจกรรม
    function highlight(s) {
        let html = escapeHtml(s);
        const words = ($('#activitySearch').val() || '').trim().split(/\s+/).filter(Boolean);
        words.forEach(w => {
            const re = new RegExp('(' + escapeHtml(w).replace(/[.*+?^${}()|[\]\\]/g, '\\$&') + ')', 'gi');
            html = html.replace(re, '<mark class="act-mark">$1</mark>');
        });
        return html;
    }

    function setModalMode(isEdit) {
        $('#activityModalTitle').text(isEdit ? 'แก้ไขกิจกรรม' : 'ข้อมูลกิจกรรม');
        $('.act-submit-value').text(isEdit ? '💾 บันทึกการแก้ไข' : '💾 บันทึกกิจกรรม');
    }

    async function fillForm(d) {
        const rawEventName = String(d.eventName ?? '');
        const parts = rawEventName.split('|');

        const thName = (parts[0] ?? '').trim();
        // ถ้ามีส่วนหลัง | ให้ใช้ค่าที่ split ได้ ถ้าไม่มีให้ fallback เป็น d.eventNameEn (ถ้ามี) หรือค่าว่าง
        const enName = parts.length > 1
        ? parts.slice(1).join('|').trim()
        : String(d.eventNameEn ?? '').trim();

        $('#EVENT_NAME').val(thName);
        $('#EVENT_NAME_EN').val(enName);
        $('#EVENT_ADDITIONAL').prop('checked', !!d.eventAdditional);
        togglePromiseSize();
        $('#PROMISE_SIZE_DIGITS').val(d.promise ? d.promise.sizeDigits : 100);
        $('#PROMISE_QUESTION_ID').val(d.promise ? d.promise.id : '');

        (d.schedules || []).forEach(s => {
            const $row = $('#shiftList .act-shift-row').filter(function () {
                return String($(this).find('input[type=hidden]').val()) === String(s.shiftWork);
            });
            $row.find('[name$=".SCHEDULE_DATE"]').val(s.scheduleDate);
            $row.find('[name$=".START_TIME"]').val(s.startTime);
            $row.find('[name$=".END_TIME"]').val(s.endTime);
        });

        clearQuestions();
        for (const q of (d.questions || [])) {
            const $c = $(await questionTemplate()).appendTo('#questionList');
            $c.find('[data-field="ID"]').val(q.id);
            $c.find('[data-field="QUESTION"]').val(q.question);
            $c.find('[data-field="SIZE_DIGITS"]').val(q.sizeDigits);
            $c.find('[data-field="SEQ_QUSETION"]').prop('checked', !!q.required);
        }
        refreshQuestions();
    }


    // fetch Data
    // fetch Data: ดึงครั้งเดียว เก็บไว้ใน ALL_ACTIVITIES
    async function fetchData() {
        try {
            Swal.fire({ title: 'กำลังโหลด', html: 'กรุณารอสักครู่', allowOutsideClick: false, didOpen: () => Swal.showLoading() });

            const res = await $.ajax({
                url: BASE_URL + 'api/activity/fetchData',
                type: 'GET',
                dataType: 'json'
            });

            ALL_ACTIVITIES = (res && res.value) || [];
            Swal.close();
            applySearch();   // render ตาม keyword ปัจจุบัน (ถ้ามี)
        } catch (error) {
            console.error(error);
            Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: 'โหลดข้อมูลกิจกรรมไม่สำเร็จ' });
        }
    }

    // post form
    // async function postForm(formData) {
    //    const res = await $.ajax({
    //         url: BASE_URL + 'api/activity/addactivity',
    //         type: 'POST',
    //         data: formData,
    //         processData: false,
    //         contentType: false
    //     })
    //     .done(async function (res) {
    //         if (res.cloud && res.cloud.success) {
    //             Swal.fire('สำเร็จ', 'บันทึกและส่งข้อมูลไป Cloud แล้ว', 'success');
    //         } else {
    //             Swal.fire('บันทึกแล้ว', 'แต่ส่งข้อมูลไป Cloud ไม่สำเร็จ: ' + ((res.cloud && res.cloud.errors) || []).join('\n'), 'warning');
    //         }
    //         bootstrap.Modal.getInstance(document.getElementById('activityModal')).hide();
    //         await fetchData();
    //     })
    //     .fail(function (xhr) {
    //         const msg = (xhr.responseJSON && xhr.responseJSON.error) || 'บันทึกไม่สำเร็จ';
    //         Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: msg });
    //     });
    // }

    async function postForm(formData, isEdit) {
        const url = BASE_URL + (isEdit ? 'api/activity/updateactivity' : 'api/activity/addactivity');
        const okText = isEdit ? 'แก้ไขข้อมูล' : 'บันทึก';

        // ระหว่างรอ server
        Swal.fire({
            title: `กำลัง${okText}...`,
            html: 'กรุณารอสักครู่',
            allowOutsideClick: false,
            allowEscapeKey: false,
            didOpen: () => Swal.showLoading()
        });

        let res;
        try {
            res = await $.ajax({ url, type: 'POST', data: formData, processData: false, contentType: false });
        } catch (xhr) {
            Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: (xhr.responseJSON && xhr.responseJSON.error) || `${okText}ไม่สำเร็จ` });
            return;   // ไม่ปิด modal ผู้ใช้แก้ข้อมูลแล้วกดใหม่ได้
        }

        // แจ้งผล + นับถอยหลัง (รอให้ปิดก่อนค่อยไปต่อ)
        if (res.cloud && res.cloud.success) {
            await Swal.fire({
                icon: 'success',
                title: 'สำเร็จ',
                text: `${okText}และส่งข้อมูลไป Cloud แล้ว`,
                timer: 2000,
                timerProgressBar: true,
                showConfirmButton: false
            });
        } else {
            // ส่ง Cloud ไม่ผ่าน ให้ผู้ใช้กด OK เองเพื่อให้อ่าน error ทัน
            await Swal.fire({
                icon: 'warning',
                title: `${okText}แล้ว`,
                html: 'แต่ส่งข้อมูลไป Cloud ไม่สำเร็จ<br><small>' +
                    ((res.cloud && res.cloud.errors) || []).map(e => $('<div>').text(e).html()).join('<br>') +
                    '</small><br>กดปุ่ม 🔥 เพื่อส่งใหม่ได้',
                confirmButtonText: 'ตกลง'
            });
        }

        bootstrap.Modal.getInstance(document.getElementById('activityModal')).hide();
        await fetchData();
    }

    

    