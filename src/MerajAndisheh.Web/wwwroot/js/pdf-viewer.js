// pdf-viewer.js — نمایشگر PDF ساده روی هسته‌ی PDF.js که روی خود سایت است، نه CDN (مرحله‌ی ۱۳).
// قبلی، بعدی، شماره‌ی صفحه، زوم، عرض صفحه و تمام‌صفحه. فایل از /stream/{id} (با Range) خوانده می‌شود.
// کتابخانه فقط وقتی PDF روی صفحه باشد بارگذاری می‌شود (import پویا).
(function () {
  "use strict";

  var MAX_CANVAS_PIXELS = 16 * 1024 * 1024;

  Array.prototype.forEach.call(document.querySelectorAll("[data-pdf-viewer]"), init);

  function init(root) {
    var src = root.getAttribute("data-src");
    var libUrl = root.getAttribute("data-lib");
    var workerUrl = root.getAttribute("data-worker");
    var errorLabel = root.getAttribute("data-label-error") || "";

    var canvas = root.querySelector("[data-pdf-canvas]");
    var stage = root.querySelector(".pdfv__stage");
    var pageInput = root.querySelector("[data-pdf-page]");
    var totalLabel = root.querySelector("[data-pdf-total]");
    var status = root.querySelector("[data-pdf-status]");
    var prevButton = root.querySelector('[data-pdf="prev"]');
    var nextButton = root.querySelector('[data-pdf="next"]');

    var pdfDoc = null, pageNumber = 1, zoom = 1, token = 0, renderTask = null, lastWidth = 0;

    function setStatus(text) { if (status) { status.textContent = text; } }

    function updateControls() {
      var total = pdfDoc ? pdfDoc.numPages : 0;
      pageInput.value = String(pageNumber);
      pageInput.max = String(total || 1);
      totalLabel.textContent = total ? "/ " + total : "";
      prevButton.disabled = !pdfDoc || pageNumber <= 1;
      nextButton.disabled = !pdfDoc || pageNumber >= total;
    }

    function render() {
      if (!pdfDoc) { return; }
      var mine = ++token;
      if (renderTask) { renderTask.cancel(); renderTask = null; }

      pdfDoc.getPage(pageNumber).then(function (page) {
        if (mine !== token) { return null; }

        var base = page.getViewport({ scale: 1 });
        var available = Math.max(200, stage.clientWidth - 16);
        var cssScale = (available / base.width) * zoom;
        var viewport = page.getViewport({ scale: cssScale });

        var dpr = window.devicePixelRatio || 1;
        var pixels = viewport.width * viewport.height * dpr * dpr;
        if (pixels > MAX_CANVAS_PIXELS) { dpr = Math.sqrt(MAX_CANVAS_PIXELS / (viewport.width * viewport.height)); }

        canvas.width = Math.floor(viewport.width * dpr);
        canvas.height = Math.floor(viewport.height * dpr);
        canvas.style.width = Math.floor(viewport.width) + "px";
        canvas.style.height = Math.floor(viewport.height) + "px";

        renderTask = page.render({
          canvasContext: canvas.getContext("2d"),
          viewport: viewport,
          transform: dpr !== 1 ? [dpr, 0, 0, dpr, 0, 0] : null
        });
        lastWidth = stage.clientWidth;
        return renderTask.promise;
      }).then(function () {
        if (mine === token) { setStatus(""); }
      }).catch(function (error) {
        // رندر قبلی عمداً لغو شده است؛ خطا نیست
        if (error && error.name === "RenderingCancelledException") { return; }
        setStatus(errorLabel);
      });

      updateControls();
    }

    function goTo(number) {
      if (!pdfDoc) { return; }
      pageNumber = Math.min(pdfDoc.numPages, Math.max(1, number | 0));
      stage.scrollTop = 0;
      render();
    }

    root.addEventListener("click", function (event) {
      var button = event.target.closest("[data-pdf]");
      if (!button) { return; }
      var action = button.getAttribute("data-pdf");
      if (action === "prev") { goTo(pageNumber - 1); }
      else if (action === "next") { goTo(pageNumber + 1); }
      else if (action === "zoom-in") { zoom = Math.min(4, zoom * 1.25); render(); }
      else if (action === "zoom-out") { zoom = Math.max(0.25, zoom / 1.25); render(); }
      else if (action === "fit") { zoom = 1; render(); }
      else if (action === "fullscreen") {
        if (document.fullscreenElement) { document.exitFullscreen(); }
        else if (root.requestFullscreen) { root.requestFullscreen(); }
      }
    });

    pageInput.addEventListener("change", function () { goTo(parseInt(pageInput.value, 10) || 1); });

    document.addEventListener("fullscreenchange", function () { render(); });

    var resizeTimer = 0;
    window.addEventListener("resize", function () {
      window.clearTimeout(resizeTimer);
      resizeTimer = window.setTimeout(function () {
        if (stage.clientWidth !== lastWidth) { render(); }
      }, 200);
    });

    updateControls();

    import(libUrl).then(function (pdfjs) {
      pdfjs.GlobalWorkerOptions.workerSrc = workerUrl;
      return pdfjs.getDocument({ url: src }).promise;
    }).then(function (doc) {
      pdfDoc = doc;
      render();
    }).catch(function () {
      setStatus(errorLabel);
    });
  }
})();
