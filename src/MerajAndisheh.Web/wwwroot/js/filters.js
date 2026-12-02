// filters.js — فیلتر بانک محتوا (مرحله‌ی ۱۲): اعمال خودکار با تغییر گزینه، جستجوی داخل فهرست‌های بلند،
// و باز و بسته‌شدن پنل فیلتر در موبایل. بدون JavaScript، فرم GET با دکمه‌ی «اعمال» کار می‌کند.
(function () {
  "use strict";

  // ---------- نرمال‌سازی متن فارسی (همتای سمت مرورگرِ بخش ۳.۷) ----------
  function normalize(text) {
    return (text || "")
      .replace(/ي/g, "ی")
      .replace(/ك/g, "ک")
      .replace(/[\u200c\u0640\u064B-\u065F\u0670]/g, "")
      .replace(/[۰-۹]/g, function (d) { return String(d.charCodeAt(0) - 0x06F0); })
      .replace(/[٠-٩]/g, function (d) { return String(d.charCodeAt(0) - 0x0660); })
      .toLowerCase()
      .replace(/\s+/g, " ")
      .trim();
  }

  // ---------- اعمال خودکار ----------
  var timer = null;

  function submitSoon(form) {
    clearTimeout(timer);
    timer = setTimeout(function () {
      if (form.requestSubmit) { form.requestSubmit(); } else { form.submit(); }
    }, 400);
  }

  document.querySelectorAll("[data-auto-submit]").forEach(function (element) {
    var isForm = element.tagName === "FORM";
    var form = isForm ? element : element.form;
    if (!form) { return; }

    element.addEventListener("change", function (event) {
      var target = event.target;
      if (target.hasAttribute("data-filter-search")) { return; }
      if (target.type === "search" || target.type === "text") { return; }
      submitSoon(form);
    });
  });

  // ---------- جستجوی داخل فهرست‌های بلند (برچسب و شخصیت) ----------
  document.querySelectorAll("[data-filter-search]").forEach(function (box) {
    var list = document.getElementById(box.getAttribute("data-filter-search"));
    if (!list) { return; }

    var items = Array.prototype.slice.call(list.querySelectorAll("li"));
    var texts = items.map(function (li) { return normalize(li.textContent); });

    box.addEventListener("input", function () {
      var words = normalize(box.value).split(" ").filter(Boolean);
      items.forEach(function (li, index) {
        li.hidden = !words.every(function (w) { return texts[index].indexOf(w) !== -1; });
      });
    });

    // Enter در این کادر نباید فرم را ارسال کند
    box.addEventListener("keydown", function (event) {
      if (event.key === "Enter") { event.preventDefault(); }
    });
  });

  // ---------- پنل فیلتر: موبایل بسته، دسکتاپ همیشه باز ----------
  var panel = document.querySelector("details.filters");
  if (panel && window.matchMedia) {
    var mobile = window.matchMedia("(max-width: 48rem)");

    function sync() { panel.open = !mobile.matches; }

    sync();
    if (mobile.addEventListener) { mobile.addEventListener("change", sync); }
  }
})();
