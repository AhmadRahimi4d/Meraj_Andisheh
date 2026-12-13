/*
 * اسلایدر صفحه‌ی اصلی (مرحله‌ی ۱۸؛ انیمیشن و کشیدن با انگشت: مرحله‌ی ۱۹). بدون کتابخانه‌ی بیرونی.
 * - جابه‌جایی با لغزش افقی ۶۰۰ میلی‌ثانیه‌ای (Web Animations). در صفحه‌ی راست‌به‌چپ اسلاید «بعدی» از چپ وارد می‌شود
 *   و قبلی به راست می‌رود؛ با «قبلی» برعکس.
 * - اگر کاربر «کاهش حرکت» را در سیستم خود خواسته باشد (prefers-reduced-motion)، جابه‌جایی فوری و بدون انیمیشن است.
 * - چرخش خودکار هر data-interval میلی‌ثانیه (پیش‌فرض ۶ ثانیه)، با دکمه‌ی توقف/پخش؛ با «کاهش حرکت» از ابتدا متوقف است.
 * - با ورود ماوس یا فوکوس صفحه‌کلید به اسلایدر، چرخش موقتاً می‌ایستد؛ با پنهان‌شدن تب هم همین‌طور.
 * - روی موبایل با کشیدن انگشت به چپ/راست هم اسلاید عوض می‌شود (کشیدن عمودی صفحه را اسکرول می‌کند).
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

  var SLIDE_MS = 600;
  var SLIDE_EASING = 'cubic-bezier(0.22, 0.61, 0.36, 1)';
  var SWIPE_MIN_PX = 40;

  var reducedQuery = window.matchMedia ? window.matchMedia('(prefers-reduced-motion: reduce)') : null;

  var index = 0;
  var timer = null;
  var userPaused = !!(reducedQuery && reducedQuery.matches); // با «کاهش حرکت» از ابتدا متوقف است
  var hovering = false;
  var focusing = false;
  var running = []; // انیمیشن‌های در حال اجرا

  if (controls) controls.hidden = false;

  function reducedMotion() {
    return !!(reducedQuery && reducedQuery.matches);
  }

  function isRtl() {
    return window.getComputedStyle(root).direction === 'rtl';
  }

  function canAnimate() {
    return !reducedMotion() && typeof slides[0].animate === 'function';
  }

  // انیمیشن نیمه‌کاره را فوراً تمام می‌کند تا حالت صفحه همیشه درست و یکدست بماند
  function finishRunning() {
    var pending = running;
    running = [];
    pending.forEach(function (animation) {
      try { animation.finish(); } catch (e) { /* قبلاً تمام شده */ }
    });
  }

  function updateDots() {
    dots.forEach(function (dot, i) {
      var active = i === index;
      dot.classList.toggle('is-active', active);
      if (active) dot.setAttribute('aria-current', 'true');
      else dot.removeAttribute('aria-current');
    });
  }

  function showInstant(target) {
    slides.forEach(function (slide, i) {
      var active = i === target;
      slide.hidden = !active;
      slide.classList.toggle('is-active', active);
    });
  }

  /*
   * رفتن به اسلاید target. forward یعنی «بعدی» (جهت دیداری آن در صفحه‌ی راست‌به‌چپ از چپ است).
   * در صفحه‌ی راست‌به‌چپ: بعدی ← تازه از چپ (-100%) وارد و قبلی به راست (+100%) خارج می‌شود.
   */
  function show(target, forward) {
    target = (target + slides.length) % slides.length;
    finishRunning();

    if (target === index) {
      updateDots();
      return;
    }

    var leaving = slides[index];
    var entering = slides[target];
    var previous = index;
    index = target;
    updateDots();

    if (!canAnimate()) {
      showInstant(target);
      return;
    }

    var sign = (forward ? 1 : -1) * (isRtl() ? -1 : 1);
    var options = { duration: SLIDE_MS, easing: SLIDE_EASING, fill: 'none' };

    entering.hidden = false;
    entering.classList.add('is-active');

    var animations = [
      entering.animate([{ transform: 'translateX(' + (sign * 100) + '%)' }, { transform: 'translateX(0)' }], options),
      leaving.animate([{ transform: 'translateX(0)' }, { transform: 'translateX(' + (-sign * 100) + '%)' }], options)
    ];
    running = animations;

    var remaining = animations.length;
    animations.forEach(function (animation) {
      var done = function () {
        remaining -= 1;
        if (remaining === 0 && slides[previous] !== slides[index]) {
          leaving.hidden = true;
          leaving.classList.remove('is-active');
        }
      };
      animation.onfinish = done;
      animation.oncancel = done;
    });
  }

  function go(step) {
    show(index + step, step > 0);
  }

  function running_() {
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
    if (running_()) {
      timer = window.setInterval(function () { go(1); }, interval);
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

  if (prev) prev.addEventListener('click', function () { go(-1); start(); });
  if (next) next.addEventListener('click', function () { go(1); start(); });

  if (toggle) {
    toggle.addEventListener('click', function () {
      userPaused = !userPaused;
      syncState();
    });
  }

  dots.forEach(function (dot, i) {
    dot.addEventListener('click', function () { show(i, i > index); start(); });
  });

  root.addEventListener('mouseenter', function () { hovering = true; start(); });
  root.addEventListener('mouseleave', function () { hovering = false; start(); });
  root.addEventListener('focusin', function () { focusing = true; start(); });
  root.addEventListener('focusout', function () { focusing = false; start(); });
  document.addEventListener('visibilitychange', start);

  // کلیدهای جهت‌دار: در صفحه‌ی راست‌به‌چپ فلش چپ «بعدی» و فلش راست «قبلی» است
  root.addEventListener('keydown', function (event) {
    var rtl = isRtl();
    var forward = rtl ? 'ArrowLeft' : 'ArrowRight';
    var backward = rtl ? 'ArrowRight' : 'ArrowLeft';

    if (event.key === forward) {
      event.preventDefault();
      go(1);
      start();
    } else if (event.key === backward) {
      event.preventDefault();
      go(-1);
      start();
    }
  });

  // کشیدن با انگشت: در راست‌به‌چپ، کشیدن به راست اسلاید «بعدی» (که از چپ می‌آید) را می‌آورد
  var touchX = null;
  var touchY = null;

  if (viewport) {
    viewport.addEventListener('touchstart', function (event) {
      if (event.touches.length !== 1) {
        touchX = null;
        return;
      }

      touchX = event.touches[0].clientX;
      touchY = event.touches[0].clientY;
    }, { passive: true });

    viewport.addEventListener('touchend', function (event) {
      if (touchX === null || !event.changedTouches.length) return;

      var dx = event.changedTouches[0].clientX - touchX;
      var dy = event.changedTouches[0].clientY - touchY;
      touchX = null;

      // فقط کشیدن افقیِ مشخص؛ کشیدن عمودی یعنی اسکرول صفحه
      if (Math.abs(dx) < SWIPE_MIN_PX || Math.abs(dx) < Math.abs(dy)) return;

      var forward = isRtl() ? dx > 0 : dx < 0;
      go(forward ? 1 : -1);
      start();
    }, { passive: true });

    viewport.addEventListener('touchcancel', function () { touchX = null; }, { passive: true });
  }

  showInstant(0);
  updateDots();
  syncState();
})();
