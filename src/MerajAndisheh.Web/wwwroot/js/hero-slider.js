/*
 * اسلایدر صفحه‌ی اصلی (مرحله‌ی ۱۸). بدون کتابخانه‌ی بیرونی.
 * - چرخش خودکار هر data-interval میلی‌ثانیه (پیش‌فرض ۶ ثانیه)، با دکمه‌ی توقف/پخش.
 * - اگر کاربر «کاهش حرکت» را در سیستم خود خواسته باشد (prefers-reduced-motion)، چرخش خودکار شروع نمی‌شود.
 * - با ورود ماوس یا فوکوس صفحه‌کلید به اسلایدر، چرخش موقتاً می‌ایستد؛ با پنهان‌شدن تب هم همین‌طور.
 * - بدون JavaScript فقط اسلاید اول دیده می‌شود و کنترل‌ها پنهان می‌مانند.
 */
(function () {
  'use strict';

  var root = document.querySelector('[data-hero]');
  if (!root) return;

  var slides = Array.prototype.slice.call(root.querySelectorAll('[data-slide]'));
  if (slides.length < 2) return;

  var viewport = root.querySelector('[data-viewport]');
  var controls = root.querySelector('[data-controls]');
  var prev = root.querySelector('[data-prev]');
  var next = root.querySelector('[data-next]');
  var toggle = root.querySelector('[data-toggle]');
  var dots = Array.prototype.slice.call(root.querySelectorAll('[data-dot]'));

  var interval = parseInt(root.getAttribute('data-interval'), 10) || 6000;
  var labelPause = root.getAttribute('data-label-pause') || '';
  var labelPlay = root.getAttribute('data-label-play') || '';

  var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  var index = 0;
  var timer = null;
  var userPaused = reduceMotion; // با «کاهش حرکت» از ابتدا متوقف است
  var hovering = false;
  var focusing = false;

  if (controls) controls.hidden = false;

  function show(target) {
    index = (target + slides.length) % slides.length;

    slides.forEach(function (slide, i) {
      var active = i === index;
      slide.hidden = !active;
      slide.classList.toggle('is-active', active);
    });

    dots.forEach(function (dot, i) {
      var active = i === index;
      dot.classList.toggle('is-active', active);
      if (active) dot.setAttribute('aria-current', 'true');
      else dot.removeAttribute('aria-current');
    });
  }

  function running() {
    return !userPaused && !hovering && !focusing && !document.hidden;
  }

  function stop() {
    if (timer !== null) {
      window.clearInterval(timer);
      timer = null;
    }
  }

  function start() {
    stop();
    if (running()) {
      timer = window.setInterval(function () { show(index + 1); }, interval);
    }
  }

  function syncState() {
    // وقتی چرخش خودکار نیست، تغییر اسلاید برای صفحه‌خوان اعلام می‌شود
    if (viewport) viewport.setAttribute('aria-live', userPaused ? 'polite' : 'off');

    if (toggle) {
      toggle.setAttribute('aria-pressed', userPaused ? 'true' : 'false');
      toggle.setAttribute('aria-label', userPaused ? labelPlay : labelPause);
    }

    start();
  }

  if (prev) prev.addEventListener('click', function () { show(index - 1); start(); });
  if (next) next.addEventListener('click', function () { show(index + 1); start(); });

  if (toggle) {
    toggle.addEventListener('click', function () {
      userPaused = !userPaused;
      syncState();
    });
  }

  dots.forEach(function (dot, i) {
    dot.addEventListener('click', function () { show(i); start(); });
  });

  root.addEventListener('mouseenter', function () { hovering = true; start(); });
  root.addEventListener('mouseleave', function () { hovering = false; start(); });
  root.addEventListener('focusin', function () { focusing = true; start(); });
  root.addEventListener('focusout', function () { focusing = false; start(); });
  document.addEventListener('visibilitychange', start);

  // کلیدهای جهت‌دار: در صفحه‌ی راست‌به‌چپ فلش چپ «بعدی» و فلش راست «قبلی» است
  root.addEventListener('keydown', function (event) {
    var rtl = window.getComputedStyle(root).direction === 'rtl';
    var forward = rtl ? 'ArrowLeft' : 'ArrowRight';
    var backward = rtl ? 'ArrowRight' : 'ArrowLeft';

    if (event.key === forward) {
      event.preventDefault();
      show(index + 1);
      start();
    } else if (event.key === backward) {
      event.preventDefault();
      show(index - 1);
      start();
    }
  });

  show(0);
  syncState();
})();
