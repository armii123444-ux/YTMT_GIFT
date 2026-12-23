let allEmployees = [];
let searchTimer = null;

$(document).ready(function () {
    $('.emp-search').on('input', function () {
        clearTimeout(searchTimer);
        const keyword = $(this).val();
        searchTimer = setTimeout(() => applySearch(keyword), 250);
    });

    __fetchEmployee(0);

    $('#btnSyncCloud').on('click', async function () {
        const confirm = await Swal.fire({
            icon: 'question',
            title: 'ทำการ Sync ข้อมูล?',
            showCancelButton: true,
            confirmButtonText: 'ส่งข้อมูล',
            cancelButtonText: 'ยกเลิก'
        });
        if (!confirm.isConfirmed) return;

        Swal.fire({
            title: 'กำลังส่งข้อมูล',
            html: 'กรุณารอสักครู่',
            allowOutsideClick: false,
            didOpen: () => Swal.showLoading()
        });

        try {
            const res = await $.ajax({
                url: BASE_URL + 'api/emp/synccloud',
                type: 'POST',
                dataType: 'json'
            });

            console.log(res);

            Swal.fire({
                icon: res.failed > 0 ? 'warning' : 'success',
                title: 'ส่งข้อมูลเสร็จสิ้น',
                html: `
                    ทั้งหมด <b>${res.total}</b> คน<br>
                    สร้างใหม่ <b>${res.created}</b> | อัปเดต <b>${res.updated}</b><br>
                    ล้มเหลว <b style="color:#c0392b">${res.failed}</b>
                `
            });
        } catch (xhr) {
            const msg = (xhr.responseJSON && xhr.responseJSON.error) || 'ส่งข้อมูลไม่สำเร็จ';
            Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: msg });
        }
    });
});

async function __fetchEmployee(active) {
    Swal.fire({
        title: "กำลังโหลด",
        icon: "info",
        html: "กรุณารอสักครู่",
        allowOutsideClick: false,
        didOpen: () => Swal.showLoading()
    });

    try {
        const response = await $.ajax({
            url: BASE_URL + 'api/emp/fetchEmp',
            type: 'GET',
            data: { active: parseInt(active) },
            dataType: 'json'
        });

        allEmployees = (response && response.value) ? response.value : [];
        applySearch($('.emp-search').val());
    } catch (error) {
        console.error(error);
        allEmployees = [];
        renderEmployees([]);
        Swal.fire({ icon: 'error', title: 'ผิดพลาด', text: 'ไม่สามารถโหลดข้อมูลพนักงานได้' });
        return;
    }

    Swal.close();
}

// รวมทุก field ของพนักงานเป็นข้อความเดียวไว้ค้นหา
function buildSearchText(emp) {
    const status = emp.resign ? 'ลาออก resigned' : 'ทำงานอยู่ active';
    return Object.values(emp)
        .filter(v => v !== null && v !== undefined && typeof v !== 'object')
        .join(' ')
        .concat(' ', status)
        .toLowerCase();
}

// ทุกคำที่พิมพ์ (คั่นด้วยเว้นวรรค) ต้องเจอใน field ใดก็ได้
function applySearch(keyword) {
    const words = (keyword || '').trim().toLowerCase().split(/\s+/).filter(Boolean);

    const filtered = words.length === 0
        ? allEmployees
        : allEmployees.filter(emp => {
            const text = buildSearchText(emp);
            return words.every(w => text.includes(w));
        });

    renderEmployees(filtered);
}

function renderEmployees(data) {
    const $tbody = $('#emp-tbody');
    const $pager = $('#pagination-controls');

    $('.emp-total b').text(data.length);

    if ($pager.data('pagination')) $pager.pagination('destroy');
    $pager.empty();
    $tbody.empty();

    if (data.length === 0) {
        $tbody.append(`
            <tr>
                <td colspan="6" class="text-center">ไม่พบข้อมูลพนักงาน</td>
            </tr>
        `);
        return;
    }

    $pager.pagination({
        dataSource: data,
        pageSize: 50,
        callback: function (dataOfPage, pagination) {
            $tbody.empty();
            dataOfPage.forEach(function (emp, index) {
                const no = (pagination.pageNumber - 1) * pagination.pageSize + index + 1;
                const shift = escapeHtml(emp.shifT_NAME || '-');
                const shiftClass = String(emp.shifT_NAME || '').toLowerCase();

                $tbody.append(`
                    <tr>
                        <td>${no}</td>
                        <td class="emp-code">${escapeHtml(emp.emP_ID)}</td>
                        <td>${escapeHtml(emp.emP_NAME)}</td>
                        <td>${escapeHtml(emp.depT_NAME)}</td>
                        <td><span class="emp-shift emp-shift--${shiftClass}">${shift}</span></td>
                        <td><span class="emp-status emp-status--${emp.resign ? 'resigned' : 'active'}">${emp.resign ? 'ลาออก' : 'ทำงานอยู่'}</span></td>
                    </tr>
                `);
            });
        }
    });
}

function escapeHtml(value) {
    return String(value ?? '')
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}