/* =========================================================================
   FRUITBEN – JavaScript cho các tính năng mới
   1. Thêm vào giỏ bằng AJAX (không tải lại trang) + cập nhật số trên icon giỏ
   2. Giỏ hàng thu gọn (mini-cart) khi rê chuột vào icon giỏ
   3. Gợi ý sản phẩm khi gõ ô tìm kiếm
   4. Nút yêu thích (trái tim)
   5. Trang chuyển khoản QR: tự kiểm tra đã nhận tiền chưa
   ========================================================================= */
(function () {
  "use strict";

  function $all(sel, root) { return Array.prototype.slice.call((root || document).querySelectorAll(sel)); }
  function tien(v) { return Number(v).toLocaleString("vi-VN") + "đ"; }
  function escapeHtml(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }

  function postForm(url, form, themDuLieu) {
    var du = new URLSearchParams(new FormData(form));
    if (themDuLieu) Object.keys(themDuLieu).forEach(function (k) { du.set(k, themDuLieu[k]); });
    return fetch(url, {
      method: "POST",
      credentials: "same-origin",
      headers: { "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8", "X-Requested-With": "XMLHttpRequest" },
      body: du.toString()
    }).then(function (r) {
      if (!r.ok) throw new Error("HTTP " + r.status);
      return r.json();
    });
  }

  // ---------- Toast (dùng lại giao diện toast có sẵn) ----------
  function toast(noiDung, loi, nutHtml) {
    var vung = document.querySelector(".fb-toasts");
    if (!vung) return;
    var t = document.createElement("div");
    t.className = "fb-toast" + (loi ? " loi" : "");
    t.setAttribute("role", loi ? "alert" : "status");
    t.innerHTML = '<span class="fb-toast-icon"><i class="fas ' + (loi ? "fa-exclamation" : "fa-check") + '"></i></span>' +
      '<div class="fb-toast-body">' + escapeHtml(noiDung) + (nutHtml || "") + '</div>' +
      '<button class="fb-toast-close" type="button" aria-label="Đóng">&times;</button>';
    vung.appendChild(t);
    function an() { t.classList.add("an"); setTimeout(function () { t.remove(); }, 260); }
    t.querySelector(".fb-toast-close").addEventListener("click", an);
    setTimeout(function () { if (document.body.contains(t)) an(); }, loi ? 7000 : 4000);
  }

  // ---------- 1. Cập nhật giỏ ----------
  var miniCu = true;
  function capNhatGio(kq) {
    if (!kq) return;
    if (typeof kq.soLuong === "number") {
      $all(".fb-badge-count").forEach(function (b) {
        if (b.closest(".ad-bell")) return;
        b.textContent = kq.soLuong;
        b.classList.remove("nay"); void b.offsetWidth; b.classList.add("nay");
      });
      $all("[data-so-gio]").forEach(function (s) { s.textContent = kq.soLuong; });
    }
    miniCu = true;
    if (kq.thongBao) {
      toast(kq.thongBao, !kq.ok, kq.ok && kq.urlGioHang
        ? '<div><a class="fb-btn fb-btn-soft fb-btn-sm" href="' + escapeHtml(kq.urlGioHang) + '">Xem giỏ hàng <i class="fas fa-arrow-right"></i></a></div>' : "");
    }
  }
  window.FruitBen = window.FruitBen || {};
  window.FruitBen.capNhatGio = capNhatGio;
  window.FruitBen.toast = toast;

  document.addEventListener("submit", function (e) {
    var form = e.target;
    var action = (form.getAttribute("action") || "").toLowerCase();
    if (action.indexOf("/giohang/themvaogio") < 0) return;
    // Nút "Mua ngay" thì vẫn gửi form bình thường để chuyển sang trang thanh toán
    var nutGui = e.submitter;
    if (nutGui && nutGui.name === "muaNgay") return;
    if (!window.fetch || !window.URLSearchParams) return;

    e.preventDefault();
    var nuts = $all("button[type=submit]", form);
    nuts.forEach(function (b) { b.disabled = true; });
    postForm(form.getAttribute("action"), form)
      .then(capNhatGio)
      .catch(function () { form.submit(); })
      .then(function () { nuts.forEach(function (b) { b.disabled = false; }); });
  });

  // ---------- 2. Mini-cart ----------
  $all("[data-mini-cart]").forEach(function (hop) {
    var panel = hop.querySelector(".fb-mini-cart-panel");
    function nap() {
      if (!miniCu) return;
      miniCu = false;
      fetch(hop.getAttribute("data-mini-cart"), { credentials: "same-origin" })
        .then(function (r) { return r.json(); })
        .then(function (g) {
          if (!g.items.length) {
            panel.innerHTML = '<p class="rong"><i class="fas fa-shopping-basket"></i><br>Giỏ hàng đang trống</p>';
            return;
          }
          panel.innerHTML = g.items.slice(0, 5).map(function (i) {
            return '<a class="dong" href="' + escapeHtml(i.url) + '"><img src="' + escapeHtml(i.anh) + '" alt="" />' +
              '<span><b>' + escapeHtml(i.ten) + '</b><small>' + i.soLuong + ' kg · ' + tien(i.thanhTien) + '</small></span></a>';
          }).join("") +
            (g.items.length > 5 ? '<p class="them">và ' + (g.items.length - 5) + ' sản phẩm khác</p>' : "") +
            '<div class="tong"><span>Tạm tính</span><b>' + tien(g.tongTien) + '</b></div>' +
            '<a class="fb-btn fb-btn-grad fb-btn-block" href="' + escapeHtml(hop.querySelector("a").getAttribute("href")) + '">Xem giỏ & thanh toán</a>';
        })
        .catch(function () { miniCu = true; });
    }
    hop.addEventListener("mouseenter", nap);
    hop.addEventListener("focusin", nap);
  });

  // ---------- 3. Gợi ý tìm kiếm ----------
  $all("form[data-goi-y]").forEach(function (form) {
    var input = form.querySelector("input[name=tuKhoa]");
    if (!input) return;
    var url = form.getAttribute("data-goi-y");
    var hop = document.createElement("div");
    hop.className = "fb-goi-y";
    hop.setAttribute("role", "listbox");
    hop.hidden = true;
    form.appendChild(hop);
    var hen = null, chon = -1, lanGoi = 0;

    function dong() { hop.hidden = true; chon = -1; }
    function danhDau() {
      $all("a", hop).forEach(function (a, i) { a.classList.toggle("chon", i === chon); });
    }

    input.addEventListener("input", function () {
      clearTimeout(hen);
      var q = input.value.trim();
      if (!q) { dong(); return; }
      hen = setTimeout(function () {
        var lan = ++lanGoi;
        fetch(url + "?q=" + encodeURIComponent(q), { credentials: "same-origin" })
          .then(function (r) { return r.json(); })
          .then(function (ds) {
            if (lan !== lanGoi) return; // đã có lần gõ mới hơn
            if (!ds.length) {
              hop.innerHTML = '<p class="rong">Không tìm thấy “' + escapeHtml(q) + '”</p>';
            } else {
              hop.innerHTML = ds.map(function (s) {
                return '<a href="' + escapeHtml(s.url) + '" role="option"><img src="' + escapeHtml(s.anh) + '" alt="" />' +
                  '<span><b>' + escapeHtml(s.ten) + '</b><small>' + (s.het ? 'Hết hàng' : tien(s.gia) + '/kg') +
                  (s.giaCu ? ' <s>' + tien(s.giaCu) + '</s>' : '') + '</small></span></a>';
              }).join("") + '<button type="submit" class="tat-ca">Xem tất cả kết quả cho “' + escapeHtml(q) + '”</button>';
            }
            chon = -1;
            hop.hidden = false;
          })
          .catch(dong);
      }, 180);
    });

    input.addEventListener("keydown", function (e) {
      var links = $all("a", hop);
      if (hop.hidden || !links.length) return;
      if (e.key === "ArrowDown") { e.preventDefault(); chon = (chon + 1) % links.length; danhDau(); }
      else if (e.key === "ArrowUp") { e.preventDefault(); chon = (chon - 1 + links.length) % links.length; danhDau(); }
      else if (e.key === "Enter" && chon >= 0) { e.preventDefault(); window.location = links[chon].href; }
      else if (e.key === "Escape") dong();
    });
    document.addEventListener("click", function (e) { if (!form.contains(e.target)) dong(); });
  });

  // ---------- 4. Yêu thích ----------
  document.addEventListener("submit", function (e) {
    var form = e.target;
    if (!form.hasAttribute("data-yeu-thich")) return;
    if (!window.fetch) return;
    e.preventDefault();
    var nut = form.querySelector("button");
    nut.disabled = true;
    postForm(form.getAttribute("action"), form)
      .then(function (kq) {
        if (kq.canDangNhap) { window.location = kq.url; return; }
        nut.classList.toggle("da-thich", kq.daThich);
        nut.setAttribute("aria-pressed", kq.daThich ? "true" : "false");
        var icon = nut.querySelector("i");
        if (icon) icon.className = (kq.daThich ? "fas" : "far") + " fa-heart";
        var chu = nut.querySelector("span");
        if (chu) chu.textContent = kq.daThich ? "Đã thích" : "Yêu thích";
        toast(kq.thongBao, false);
      })
      .catch(function () { form.submit(); })
      .then(function () { nut.disabled = false; });
  });

  // ---------- 5. Chờ chuyển khoản QR ----------
  $all("[data-kiem-tra-thanh-toan]").forEach(function (khoi) {
    var url = khoi.getAttribute("data-kiem-tra-thanh-toan");
    var trangThai = khoi.querySelector(".fb-qr-trang-thai");
    var soLan = 0, xong = false;

    function hoi() {
      if (xong) return;
      soLan++;
      fetch(url, { credentials: "same-origin", cache: "no-store" })
        .then(function (r) { return r.json(); })
        .then(function (kq) {
          if (!kq.ok) return;
          if (kq.daThanhToan) {
            xong = true;
            khoi.classList.add("da-nhan");
            if (trangThai) trangThai.innerHTML = '<i class="fas fa-check-circle"></i> Đã nhận được tiền! Đang cập nhật đơn hàng...';
            toast("Thanh toán thành công! Cảm ơn bạn đã mua hàng tại FruitBen.", false);
            setTimeout(function () { window.location.reload(); }, 2200);
          } else if (kq.trangThai === "Đã hủy") {
            xong = true;
            setTimeout(function () { window.location.reload(); }, 500);
          } else if (!kq.tuDong && trangThai) {
            trangThai.innerHTML = '<i class="fas fa-info-circle"></i> Cửa hàng sẽ xác nhận thủ công sau khi kiểm tra tài khoản.';
          }
        })
        .catch(function () { /* thử lại lần sau */ })
        .then(function () {
          // 4 giây/lần trong 20 phút đầu, sau đó 15 giây/lần
          if (!xong) setTimeout(hoi, soLan < 300 ? 4000 : 15000);
        });
    }
    setTimeout(hoi, 2500);
  });
})();
