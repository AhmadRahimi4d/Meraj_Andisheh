// age.js — منوی تغییر رده‌ی سنی: بستن با کلیک بیرون از منو یا کلید Escape. بدون وابستگی بیرونی.
(function () {
  "use strict";

  var menus = document.querySelectorAll("details.age-switch");
  if (!menus.length) { return; }

  document.addEventListener("click", function (event) {
    menus.forEach(function (menu) {
      if (menu.open && !menu.contains(event.target)) { menu.open = false; }
    });
  });

  document.addEventListener("keydown", function (event) {
    if (event.key !== "Escape") { return; }
    menus.forEach(function (menu) {
      if (menu.open) {
        menu.open = false;
        var summary = menu.querySelector("summary");
        if (summary) { summary.focus(); }
      }
    });
  });
})();
