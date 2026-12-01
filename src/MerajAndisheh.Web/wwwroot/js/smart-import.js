/*
 * ورود هوشمند محتوا (مرحله‌ی ۱۰): دکمه‌ی «کپی» برای متن آماده. بدون هیچ کتابخانه‌ی خارجی.
 * بدون JavaScript دکمه دیده نمی‌شود و متن آماده را می‌شود دستی انتخاب و کپی کرد.
 */
(function () {
  'use strict';

  var buttons = document.querySelectorAll('[data-copy-target]');
  Array.prototype.forEach.call(buttons, function (button) {
    var target = document.getElementById(button.getAttribute('data-copy-target'));
    if (!target) return;

    button.hidden = false;
    var original = button.textContent;

    function done() {
      button.textContent = button.getAttribute('data-copied') || original;
      window.setTimeout(function () { button.textContent = original; }, 2000);
    }

    function fallback() {
      target.focus();
      target.select();
      try { if (document.execCommand('copy')) done(); } catch (e) { /* مرورگر قدیمی */ }
    }

    button.addEventListener('click', function () {
      if (navigator.clipboard && window.isSecureContext) {
        navigator.clipboard.writeText(target.value).then(done, fallback);
      } else {
        fallback();
      }
    });
  });
})();
