// reactions.js — لایک و علاقه‌مندی بدون بارگذاری مجدد صفحه (مرحله‌ی ۱۵).
// فرم‌های data-reaction همان فرم‌های POST معمولی‌اند (با توکن Anti-Forgery)؛ این فایل فقط ارسالشان را با fetch انجام می‌دهد.
// بدون جاوااسکریپت، فرم عادی ارسال می‌شود و صفحه دوباره بار می‌شود.
(function () {
  "use strict";

  var status = document.querySelector("[data-reaction-status]");

  function say(message) {
    if (status) { status.textContent = message || ""; }
  }

  Array.prototype.forEach.call(document.querySelectorAll("form[data-reaction]"), function (form) {
    var button = form.querySelector("button");
    var counter = form.querySelector("[data-reaction-count]");
    if (!button) { return; }

    form.addEventListener("submit", function (event) {
      event.preventDefault();
      if (button.disabled) { return; }
      button.disabled = true;

      fetch(form.action, {
        method: "POST",
        body: new FormData(form),
        headers: { "X-Requested-With": "fetch" },
        credentials: "same-origin"
      }).then(function (response) {
        if (response.status === 401) {
          // نشست تمام شده: به ورود برو و به همین محتوا برگرد
          window.location.href = form.getAttribute("data-login-url") || "/account/login";
          return null;
        }
        if (!response.ok) { throw new Error("request failed"); }
        return response.json();
      }).then(function (data) {
        if (!data) { return; }
        button.setAttribute("aria-pressed", data.on ? "true" : "false");
        if (counter && typeof data.countText === "string") { counter.textContent = data.countText; }
        say(form.getAttribute(data.on ? "data-msg-on" : "data-msg-off"));
      }).catch(function () {
        say(form.getAttribute("data-msg-error"));
      }).then(function () {
        button.disabled = false;
      });
    });
  });
})();
