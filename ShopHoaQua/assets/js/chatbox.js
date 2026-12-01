/* =========================================================================
   FRUITBEN – Chatbox AI "Bé Ben" (gọi /ChatBot/Hoi, server hỏi Google Gemini)
   - Lưu cuộc trò chuyện trong sessionStorage (đóng tab là xoá)
   - Hiển thị thẻ sản phẩm AI gợi ý, bấm "Thêm vào giỏ" không cần tải lại trang
   - Chữ của AI luôn được escape HTML trước khi hiển thị (chống chèn mã độc)
   ========================================================================= */
(function () {
  "use strict";

  var goc = document.getElementById("fbChat");
  if (!goc) return;

  var nut = document.getElementById("fbChatNut");
  var khung = document.getElementById("fbChatKhung");
  var than = document.getElementById("fbChatThan");
  var form = document.getElementById("fbChatForm");
  var o = document.getElementById("fbChatO");
  var goiY = document.getElementById("fbChatGoiY");
  var urlHoi = goc.getAttribute("data-url");
  var urlGio = goc.getAttribute("data-gio-hang");
  var KHOA = "fruitben.chat.v1";
  var dangGui = false;

  function token() {
    var t = form.querySelector("input[name='__RequestVerificationToken']");
    return t ? t.value : "";
  }

  function tien(v) { return Number(v).toLocaleString("vi-VN") + "đ"; }

  function escapeHtml(s) {
    return String(s).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }

  // Markdown rất gọn: **đậm**, dòng bắt đầu "- " / "* " thành danh sách, xuống dòng
  function dinhDang(text) {
    var dong = escapeHtml(text).split(/\r?\n/), html = "", trongDs = false;
    dong.forEach(function (d) {
      var m = d.match(/^\s*[-*•]\s+(.*)$/);
      if (m) {
        if (!trongDs) { html += "<ul>"; trongDs = true; }
        html += "<li>" + m[1] + "</li>";
      } else {
        if (trongDs) { html += "</ul>"; trongDs = false; }
        if (d.trim().length) html += "<p>" + d + "</p>";
      }
    });
    if (trongDs) html += "</ul>";
    return html.replace(/\*\*(.+?)\*\*/g, "<strong>$1</strong>");
  }

  // ---------- Lưu / đọc lịch sử ----------
  function docLichSu() {
    try { return JSON.parse(sessionStorage.getItem(KHOA)) || []; } catch (e) { return []; }
  }
  function luuLichSu(ds) {
    try { sessionStorage.setItem(KHOA, JSON.stringify(ds.slice(-30))); } catch (e) { /* bỏ qua */ }
  }
  var lichSu = docLichSu();

  // ---------- Vẽ tin nhắn ----------
  function theSanPham(sp) {
    var a = document.createElement("div");
    a.className = "fb-chat-sp";
    a.innerHTML =
      '<a href="' + escapeHtml(sp.url) + '"><img src="' + escapeHtml(sp.anh) + '" alt="" loading="lazy" /></a>' +
      '<div><a href="' + escapeHtml(sp.url) + '"><b>' + escapeHtml(sp.ten) + '</b></a>' +
      '<span class="gia">' + tien(sp.gia) + '/kg' + (sp.giaCu ? ' <s>' + tien(sp.giaCu) + '</s>' : '') + '</span></div>' +
      (sp.het ? '<span class="het">Hết hàng</span>'
              : '<button type="button" data-them="' + sp.id + '" title="Thêm 1 kg vào giỏ"><i class="fas fa-cart-plus"></i></button>');
    return a;
  }

  function veTin(tin) {
    var d = document.createElement("div");
    d.className = "fb-chat-tin " + (tin.vai === "user" ? "toi" : "ai");
    var bong = document.createElement("div");
    bong.className = "bong";
    bong.innerHTML = tin.vai === "user" ? escapeHtml(tin.noiDung).replace(/\n/g, "<br>") : dinhDang(tin.noiDung);
    d.appendChild(bong);
    if (tin.sanPham && tin.sanPham.length) {
      var ds = document.createElement("div");
      ds.className = "fb-chat-sps";
      tin.sanPham.forEach(function (sp) { ds.appendChild(theSanPham(sp)); });
      d.appendChild(ds);
    }
    than.appendChild(d);
    than.scrollTop = than.scrollHeight;
  }

  function veLai() {
    than.innerHTML = "";
    veTin({ vai: "model", noiDung: "Xin chào! Mình là **Bé Ben** 🍓 Bạn cần tư vấn trái cây theo khẩu vị, ngân sách hay để làm quà? Cứ hỏi mình nhé!" });
    lichSu.forEach(veTin);
    goiY.hidden = lichSu.length > 0;
  }

  // ---------- Gửi câu hỏi ----------
  function gui(cauHoi) {
    cauHoi = (cauHoi || "").trim();
    if (!cauHoi || dangGui) return;
    dangGui = true;
    goiY.hidden = true;

    var tinToi = { vai: "user", noiDung: cauHoi };
    veTin(tinToi);
    var guiLen = lichSu.slice(-10).map(function (t) { return { Vai: t.vai, NoiDung: t.noiDung }; });
    lichSu.push(tinToi);
    luuLichSu(lichSu);
    o.value = "";
    o.style.height = "";

    var cho = document.createElement("div");
    cho.className = "fb-chat-tin ai";
    cho.innerHTML = '<div class="bong dang-go"><span></span><span></span><span></span></div>';
    than.appendChild(cho);
    than.scrollTop = than.scrollHeight;

    var du = new URLSearchParams();
    du.append("__RequestVerificationToken", token());
    du.append("TinNhan", cauHoi);
    guiLen.forEach(function (t, i) {
      du.append("LichSu[" + i + "].Vai", t.Vai);
      du.append("LichSu[" + i + "].NoiDung", t.NoiDung);
    });

    fetch(urlHoi, {
      method: "POST",
      credentials: "same-origin",
      headers: { "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8", "X-Requested-With": "XMLHttpRequest" },
      body: du.toString()
    })
      .then(function (r) { return r.json(); })
      .then(function (kq) {
        cho.remove();
        var tinAi = { vai: "model", noiDung: kq.traLoi || "Xin lỗi, mình chưa trả lời được.", sanPham: kq.sanPham || [] };
        veTin(tinAi);
        if (kq.ok) { lichSu.push(tinAi); luuLichSu(lichSu); }
      })
      .catch(function () {
        cho.remove();
        veTin({ vai: "model", noiDung: "Mất kết nối rồi 😥 Bạn thử lại sau ít phút hoặc gọi **1900 1234** nhé." });
      })
      .then(function () { dangGui = false; o.focus(); });
  }

  // ---------- Thêm vào giỏ từ thẻ sản phẩm ----------
  than.addEventListener("click", function (e) {
    var b = e.target.closest("button[data-them]");
    if (!b) return;
    b.disabled = true;
    var du = new URLSearchParams();
    du.append("__RequestVerificationToken", token());
    du.append("sanPhamId", b.getAttribute("data-them"));
    du.append("soLuong", "1");
    fetch(urlGio, {
      method: "POST",
      credentials: "same-origin",
      headers: { "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8", "X-Requested-With": "XMLHttpRequest" },
      body: du.toString()
    })
      .then(function (r) { return r.json(); })
      .then(function (kq) {
        if (window.FruitBen && window.FruitBen.capNhatGio) window.FruitBen.capNhatGio(kq);
        b.innerHTML = kq.ok ? '<i class="fas fa-check"></i>' : '<i class="fas fa-cart-plus"></i>';
        if (!kq.ok) b.disabled = false;
      })
      .catch(function () { b.disabled = false; });
  });

  // ---------- Mở / đóng ----------
  function moDong(mo) {
    khung.hidden = !mo;
    goc.classList.toggle("mo", mo);
    nut.setAttribute("aria-expanded", mo ? "true" : "false");
    if (mo) {
      try { sessionStorage.setItem(KHOA + ".daMo", "1"); } catch (e) { }
      goc.classList.add("da-xem");
      than.scrollTop = than.scrollHeight;
      setTimeout(function () { o.focus(); }, 50);
    }
  }
  nut.addEventListener("click", function () { moDong(khung.hidden); });
  document.addEventListener("keydown", function (e) { if (e.key === "Escape" && !khung.hidden) moDong(false); });

  document.getElementById("fbChatXoa").addEventListener("click", function () {
    lichSu = [];
    luuLichSu(lichSu);
    veLai();
  });

  goiY.addEventListener("click", function (e) {
    if (e.target.tagName === "BUTTON") gui(e.target.textContent);
  });

  form.addEventListener("submit", function (e) { e.preventDefault(); gui(o.value); });
  o.addEventListener("keydown", function (e) {
    if (e.key === "Enter" && !e.shiftKey) { e.preventDefault(); gui(o.value); }
  });
  o.addEventListener("input", function () {
    o.style.height = "";
    o.style.height = Math.min(o.scrollHeight, 110) + "px";
  });

  try { if (sessionStorage.getItem(KHOA + ".daMo")) goc.classList.add("da-xem"); } catch (e) { }
  veLai();
})();
