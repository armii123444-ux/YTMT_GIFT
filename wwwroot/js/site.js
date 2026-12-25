// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
$(document).ready(function () {
    AppConfig.load();


    $(document).on("click", "#btnSyncStaff", function () {
        Swal.fire({
            title: "Sync สมาชิกไป Firebase?",
            text: "สมาชิกที่ FLAG = 0 จะถูกลบออกจาก Firebase",
            icon: "question", showCancelButton: true,
            confirmButtonText: "เชื่อมต่อ", cancelButtonText: "ยกเลิก"
        }).then(r => {
            if (!r.isConfirmed) return;
            Swal.fire({ title: "กำลัง Sync...", allowOutsideClick: false, didOpen: () => Swal.showLoading() });

            $.ajax({ url: (typeof BASE_URL !== 'undefined' ? BASE_URL : '/') + "api/staff/synccloud", type: "POST" ,data: { recBy: getCookie('PRO_USERNAME') ?? '' }})
                .done(res => {
                    Swal.fire({
                        icon: res.failed ? "warning" : "success",
                        title: "Sync เสร็จแล้ว",
                        html: `ทั้งหมด <b>${res.total}</b> คน<br>
                            ➕ เพิ่มใหม่ ${res.created} · ♻️ อัปเดต ${res.updated} · 🗑️ ลบ ${res.deleted}<br>
                            ${res.failed ? `<span style="color:#c0392b">❌ ล้มเหลว ${res.failed}</span><br>
                            <small>${res.errors.slice(0, 5).join("<br>")}</small>` : ""}`
                    });
                })
                .fail(xhr => Swal.fire("ผิดพลาด", xhr.responseJSON?.message || "Sync ไม่สำเร็จ", "error"));
        });
    });

    $('.app-btn-logout').on('click', function (e) {
        e.preventDefault();
        __logout();
    });
});
const BASE_URL = window.location.pathname.startsWith('/YTMT_GIFT') ? '/YTMT_GIFT/' : '/';

const AppConfig = (function () {
    const CONFIG_API_URL = (typeof BASE_URL !== 'undefined' ? BASE_URL : '/') + 'api/activity/fetchMaster?flag=0';
    let cache = {};
    let loading = null;

    function field(obj, name) {
        const target = name.toLowerCase().replace(/_/g, '');
        const key = Object.keys(obj).find(k => k.toLowerCase().replace(/_/g, '') === target);
        return key ? obj[key] : null;
    }

    function load(force) {
        if (loading && !force) return loading;

        loading = $.ajax({ url: CONFIG_API_URL, type: 'GET', dataType: 'json' })
            .then(function (res) {
                const rows = Array.isArray(res) ? res : (res && (res.value || res.data)) || [];
                cache = {};
                rows.forEach(function (row) {
                    const k = field(row, 'KEY_STRING');
                    if (k) cache[String(k).toUpperCase()] = field(row, 'KEY_VALUE');
                });

                return cache;
            }, function (xhr) {
                console.error('โหลด config ไม่สำเร็จ', xhr);
                loading = null;
                return cache;
            });


        return loading;
    }

    function get(key, defaultValue) {
        const v = cache[String(key).toUpperCase()];
        return (v === undefined || v === null || v === '') ? defaultValue : v;
    }

    function getInt(key, defaultValue) {
        const n = parseInt(get(key), 10);
        return isNaN(n) ? defaultValue : n;
    }

    function getBool(key, defaultValue) {
        const v = get(key);
        if (v === undefined) return defaultValue;
        return ['1', 'true', 'y', 'yes'].includes(String(v).toLowerCase());
    }

    return { load, get, getInt, getBool };
})();


function formatDate(dateStr) {
        if (!dateStr) return '';

        let d = new Date(dateStr);

        let day = String(d.getDate()).padStart(2, '0');
        let month = String(d.getMonth() + 1).padStart(2, '0'); 
        let year = d.getFullYear();

        let hours = String(d.getHours()).padStart(2, '0');
        let minutes = String(d.getMinutes()).padStart(2, '0');
        let seconds = String(d.getSeconds()).padStart(2, '0');

        return `${year}-${month}-${day} ${hours}:${minutes}:${seconds}`;
}

function formatName(fullName) {
    if (!fullName) return '';
    let parts = fullName.trim().split(' ');
    if (parts.length > 1) {
        return `${parts[0]} ${parts[1].charAt(0)}.`;
    }
    return parts[0]; // กรณีมีแค่ชื่อ ไม่มีนามสกุล
}

function getCookie(name) {
  const value = `; ${document.cookie}`;
  const parts = value.split(`; ${name}=`);
  if (parts.length === 2) return decodeURIComponent(parts.pop().split(';').shift());
  return undefined;
}


async function __logout() {
    try {
        await $.ajax({
            url: BASE_URL + "api/login/logout",
            type: "POST"
        });
    } finally {
        window.location.href = BASE_URL + "Login/Login";
    }
}