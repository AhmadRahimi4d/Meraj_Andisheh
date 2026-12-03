// share.js — اشتراک‌گذاری محتوا: کپی لینک و Web Share (مرحله‌ی ۱۳). بدون وابستگی بیرونی.
(function () {
  "use strict";

  var root = document.querySelector("[data-share]");
  if (!root) { return; }

  var url = root.getAttribute("data-url") || window.location.href;
  var title = root.getAttribute("data-title") || document.title;
  var copiedMessage = root.getAttribute("data-msg-copied") || "";
  var failedMessage = root.getAttribute("data-msg-failed") || "";
  var status = root.querySelector("[data-share-status]");
  var copyButton = root.querySelector("[data-share-copy]");
  var nativeButton = root.querySelector("[data-share-native]");

  function say(message) {
    if (status) { status.textContent = message; }
  }

  function fallbackCopy(text) {
    var area = document.createElement("textarea");
    area.value = text;
    area.setAttribute("readonly", "");
    area.style.position = "fixed";
    area.style.opacity = "0";
    document.body.appendChild(area);
    area.select();
    var ok = false;
    try { ok = document.execCommand("copy"); } catch (e) { ok = false; }
    document.body.removeChild(area);
    return ok;
  }

  if (copyButton) {
    copyButton.addEventListener("click", function () {
      if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(url).then(
          function () { say(copiedMessage); },
          function () { say(fallbackCopy(url) ? copiedMessage : failedMessage); }
        );
      } else {
        say(fallbackCopy(url) ? copiedMessage : failedMessage);
      }
    });
  }

  if (nativeButton && navigator.share) {
    nativeButton.hidden = false;
    nativeButton.addEventListener("click", function () {
      navigator.share({ title: title, url: url }).catch(function () { /* کاربر منصرف شد */ });
    });
  }
})();
