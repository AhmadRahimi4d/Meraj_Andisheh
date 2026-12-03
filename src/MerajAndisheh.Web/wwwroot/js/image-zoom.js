// image-zoom.js — نمایشگر تصویر با زوم ساده (مرحله‌ی ۱۳): دکمه‌ها، چرخ ماوس، کشیدن، pinch، دابل‌کلیک و کیبورد.
// بدون کتابخانه. تصویر با transform: translate/scale جابه‌جا می‌شود و همیشه داخل کادر می‌ماند.
(function () {
  "use strict";

  var MAX_SCALE = 8;

  Array.prototype.forEach.call(document.querySelectorAll("[data-image-zoom]"), init);

  function init(root) {
    var stage = root.querySelector(".zoom__stage");
    var img = root.querySelector(".zoom__img");
    if (!stage || !img) { return; }

    var scale = 1, tx = 0, ty = 0, baseW = 0, baseH = 0;
    var pointers = {};
    var lastDistance = 0;

    function apply() {
      img.style.transform = "translate(" + tx + "px," + ty + "px) scale(" + scale + ")";
    }

    function clampPosition() {
      var sw = stage.clientWidth, sh = stage.clientHeight;
      var w = baseW * scale, h = baseH * scale;
      tx = w <= sw ? (sw - w) / 2 : Math.min(0, Math.max(sw - w, tx));
      ty = h <= sh ? (sh - h) / 2 : Math.min(0, Math.max(sh - h, ty));
    }

    function reset() {
      var sw = stage.clientWidth, sh = stage.clientHeight;
      var nw = img.naturalWidth || sw, nh = img.naturalHeight || sh;
      var fit = Math.min(sw / nw, sh / nh, 1);
      baseW = nw * fit;
      baseH = nh * fit;
      img.style.width = baseW + "px";
      img.style.height = baseH + "px";
      scale = 1;
      tx = 0;
      ty = 0;
      clampPosition();
      apply();
    }

    // زوم حول نقطه‌ی (cx, cy) نسبت به گوشه‌ی بالا-چپ کادر
    function zoomAt(newScale, cx, cy) {
      newScale = Math.min(MAX_SCALE, Math.max(1, newScale));
      var ratio = newScale / scale;
      tx = cx - (cx - tx) * ratio;
      ty = cy - (cy - ty) * ratio;
      scale = newScale;
      clampPosition();
      apply();
    }

    function center() {
      return { x: stage.clientWidth / 2, y: stage.clientHeight / 2 };
    }

    function stagePoint(event) {
      var rect = stage.getBoundingClientRect();
      return { x: event.clientX - rect.left, y: event.clientY - rect.top };
    }

    function distanceBetween() {
      var ids = Object.keys(pointers);
      if (ids.length < 2) { return 0; }
      var a = pointers[ids[0]], b = pointers[ids[1]];
      return Math.hypot(a.x - b.x, a.y - b.y);
    }

    function midpoint() {
      var ids = Object.keys(pointers);
      var a = pointers[ids[0]], b = pointers[ids[1]];
      var rect = stage.getBoundingClientRect();
      return { x: (a.x + b.x) / 2 - rect.left, y: (a.y + b.y) / 2 - rect.top };
    }

    stage.addEventListener("wheel", function (event) {
      event.preventDefault();
      var p = stagePoint(event);
      zoomAt(scale * Math.exp(-event.deltaY * 0.002), p.x, p.y);
    }, { passive: false });

    stage.addEventListener("pointerdown", function (event) {
      pointers[event.pointerId] = { x: event.clientX, y: event.clientY };
      stage.setPointerCapture(event.pointerId);
      lastDistance = distanceBetween();
    });

    stage.addEventListener("pointermove", function (event) {
      var previous = pointers[event.pointerId];
      if (!previous) { return; }

      var count = Object.keys(pointers).length;
      if (count >= 2) {
        pointers[event.pointerId] = { x: event.clientX, y: event.clientY };
        var distance = distanceBetween();
        if (lastDistance > 0 && distance > 0) {
          var m = midpoint();
          zoomAt(scale * (distance / lastDistance), m.x, m.y);
        }
        lastDistance = distance;
        return;
      }

      tx += event.clientX - previous.x;
      ty += event.clientY - previous.y;
      pointers[event.pointerId] = { x: event.clientX, y: event.clientY };
      clampPosition();
      apply();
    });

    function release(event) {
      delete pointers[event.pointerId];
      lastDistance = distanceBetween();
    }
    stage.addEventListener("pointerup", release);
    stage.addEventListener("pointercancel", release);

    stage.addEventListener("dblclick", function (event) {
      var p = stagePoint(event);
      if (scale > 1) { reset(); } else { zoomAt(2.5, p.x, p.y); }
    });

    stage.addEventListener("keydown", function (event) {
      var c = center();
      if (event.key === "+" || event.key === "=") { zoomAt(scale * 1.25, c.x, c.y); }
      else if (event.key === "-") { zoomAt(scale / 1.25, c.x, c.y); }
      else if (event.key === "0") { reset(); }
      else if (event.key === "ArrowLeft") { tx += 40; clampPosition(); apply(); }
      else if (event.key === "ArrowRight") { tx -= 40; clampPosition(); apply(); }
      else if (event.key === "ArrowUp") { ty += 40; clampPosition(); apply(); }
      else if (event.key === "ArrowDown") { ty -= 40; clampPosition(); apply(); }
      else { return; }
      event.preventDefault();
    });

    root.addEventListener("click", function (event) {
      var button = event.target.closest("[data-zoom]");
      if (!button) { return; }
      var action = button.getAttribute("data-zoom");
      var c = center();
      if (action === "in") { zoomAt(scale * 1.5, c.x, c.y); }
      else if (action === "out") { zoomAt(scale / 1.5, c.x, c.y); }
      else if (action === "reset") { reset(); }
      else if (action === "fullscreen") { toggleFullscreen(root); }
    });

    function onFullscreenChange() { reset(); }
    document.addEventListener("fullscreenchange", onFullscreenChange);

    var resizeTimer = 0;
    window.addEventListener("resize", function () {
      window.clearTimeout(resizeTimer);
      resizeTimer = window.setTimeout(reset, 150);
    });

    if (img.complete && img.naturalWidth) { reset(); } else { img.addEventListener("load", reset); }
  }

  function toggleFullscreen(element) {
    if (document.fullscreenElement) {
      document.exitFullscreen();
    } else if (element.requestFullscreen) {
      element.requestFullscreen();
    }
  }
})();
