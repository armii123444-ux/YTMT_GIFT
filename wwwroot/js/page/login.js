$(document).ready(function () {
    $("#loginForm").on("submit", function (e) {
        e.preventDefault();
        login();
    });
});

const BASE_URL = window.location.pathname.startsWith('/YTMT_GIFT') ? '/YTMT_GIFT/' : '/';


async function login() {
    const username = $.trim($("#username").val());
    const password = $("#password").val();

    if (!username || !password) {
      showMessage("กรุณากรอก Username และ Password", "error");
      return;
    }

    const $btn = $("#btnLogin");
    const btnText = $btn.find("span").text();

    await $.ajax({
                url: BASE_URL + "api/login/authenAD",
                type: "GET",
                contentType: "application/json; charset=utf-8",
                dataType: "json",
                data: { username: username, password: password },
                beforeSend: function () {
                    $btn.prop("disabled", true).find("span").text("กำลังเข้าสู่ระบบ...");
                    showMessage("", "");
                },
                success: function (res) {
                    console.log(res);
                    if (res.length > 0) {
                        showMessage(res.message || "เข้าสู่ระบบสำเร็จ", "success");
                        // if (res.redirectUrl) {
                        setTimeout(function () {
                            window.location.href = window.location.href = BASE_URL + 'Home/Index'; 
                        }, 800);
                        // }
                    } else {
                        showMessage(res.message || "Username หรือ Password ไม่ถูกต้อง", "error");
                    }
                },
                error: function (xhr) {
                    const msg =
                        (xhr.responseJSON && xhr.responseJSON.message) ||
                        (xhr.status === 401
                        ? "Username หรือ Password ไม่ถูกต้อง"
                        : "ไม่สามารถเชื่อมต่อเซิร์ฟเวอร์ได้ กรุณาลองใหม่อีกครั้ง");
                    showMessage(msg, "error");
                    },
                    complete: function () {
                    $btn.prop("disabled", false).find("span").text(btnText);
                }
            });
}

function showMessage(text, type) {
  $("#loginMessage").removeClass("error success").addClass(type).text(text);
}