/*
 * فرم محتوا در پنل (مرحله‌ی ۹): جابه‌جایی بین تب‌ها، افزودن ردیف منبع و ویرایشگر ساده‌ی متن مقاله.
 * بدون هیچ کتابخانه‌ی خارجی. اگر JavaScript کار نکند، همه‌ی تب‌ها زیر هم دیده می‌شوند و متن مقاله در یک کادر
 * HTML ساده ویرایش می‌شود (سرور در هر حال HTML را پاک‌سازی می‌کند).
 */
(function () {
  'use strict';

  var form = document.querySelector('[data-content-form]');
  if (!form) return;

  // کلاس js به CSS می‌گوید فقط تب فعال دیده شود
  form.classList.add('is-enhanced');

  // ---------------------------------------------------------------- تب‌ها
  var tabs = Array.prototype.slice.call(form.querySelectorAll('[data-tab]'));
  var panels = Array.prototype.slice.call(form.querySelectorAll('[data-tab-panel]'));

  function showTab(id) {
    tabs.forEach(function (tab) {
      var active = tab.getAttribute('data-tab') === id;
      tab.classList.toggle('is-active', active);
      tab.setAttribute('aria-selected', active ? 'true' : 'false');
      tab.tabIndex = active ? 0 : -1;
    });
    panels.forEach(function (panel) {
      panel.classList.toggle('is-active', panel.getAttribute('data-tab-panel') === id);
    });
  }

  tabs.forEach(function (tab, index) {
    tab.addEventListener('click', function () { showTab(tab.getAttribute('data-tab')); });
    tab.addEventListener('keydown', function (event) {
      // در صفحه‌ی راست‌به‌چپ، فلش چپ «بعدی» و فلش راست «قبلی» است
      var next = null;
      if (event.key === 'ArrowLeft') next = tabs[(index + 1) % tabs.length];
      else if (event.key === 'ArrowRight') next = tabs[(index - 1 + tabs.length) % tabs.length];
      if (next) {
        event.preventDefault();
        showTab(next.getAttribute('data-tab'));
        next.focus();
      }
    });
  });

  showTab('info');

  // ---------------------------------------------------------------- منابع
  var rows = form.querySelector('[data-sources]');
  var template = form.querySelector('[data-source-template]');
  var addButton = form.querySelector('[data-add-source]');

  if (rows && template && addButton) {
    addButton.hidden = false;
    addButton.addEventListener('click', function () {
      var index = rows.querySelectorAll('[data-source-row]').length;
      var html = template.innerHTML.replace(/__INDEX__/g, String(index));
      rows.insertAdjacentHTML('beforeend', html);
      var inputs = rows.querySelectorAll('[data-source-row]');
      var last = inputs[inputs.length - 1].querySelector('input');
      if (last) last.focus();
    });
  }

  // ---------------------------------------------------------------- ویرایشگر متن
  var editor = form.querySelector('[data-rich-editor]');
  if (!editor) return;

  var toolbar = editor.querySelector('.rich-editor__toolbar');
  var surface = editor.querySelector('[data-surface]');
  var source = editor.querySelector('[data-source]');
  if (!toolbar || !surface || !source || typeof document.execCommand !== 'function') return;

  var BLOCKED_TAGS = ['script', 'style', 'iframe', 'object', 'embed', 'link', 'meta', 'form', 'input', 'textarea', 'button', 'svg', 'math', 'img', 'video', 'audio', 'source', 'picture', 'base'];

  // پاک‌سازی سمت مرورگر فقط برای محتوایی که وارد کادر ویرایش می‌شود؛ پاک‌سازی اصلی همیشه روی سرور است
  function cleanHtml(html) {
    var doc = new DOMParser().parseFromString(html || '', 'text/html');
    BLOCKED_TAGS.forEach(function (tag) {
      Array.prototype.slice.call(doc.body.querySelectorAll(tag)).forEach(function (node) { node.remove(); });
    });
    Array.prototype.slice.call(doc.body.querySelectorAll('*')).forEach(function (node) {
      Array.prototype.slice.call(node.attributes).forEach(function (attribute) {
        var name = attribute.name.toLowerCase();
        var value = (attribute.value || '').trim().toLowerCase();
        if (name.indexOf('on') === 0 || name === 'style' || (name === 'href' && value.indexOf('javascript:') === 0)) {
          node.removeAttribute(attribute.name);
        }
      });
    });
    return doc.body.innerHTML;
  }

  surface.innerHTML = cleanHtml(source.value);
  surface.hidden = false;
  toolbar.hidden = false;
  source.hidden = true;

  try { document.execCommand('defaultParagraphSeparator', false, 'p'); } catch (e) { /* مرورگر قدیمی */ }

  function run(command) {
    surface.focus();
    switch (command) {
      case 'bold':
      case 'italic':
      case 'underline':
      case 'removeFormat':
        document.execCommand(command, false, null);
        break;
      case 'h2': document.execCommand('formatBlock', false, 'h2'); break;
      case 'h3': document.execCommand('formatBlock', false, 'h3'); break;
      case 'p': document.execCommand('formatBlock', false, 'p'); break;
      case 'quote': document.execCommand('formatBlock', false, 'blockquote'); break;
      case 'ul': document.execCommand('insertUnorderedList', false, null); break;
      case 'ol': document.execCommand('insertOrderedList', false, null); break;
      case 'clear': document.execCommand('removeFormat', false, null); document.execCommand('formatBlock', false, 'p'); break;
      case 'unlink': document.execCommand('unlink', false, null); break;
      case 'link': {
        var url = window.prompt(editor.getAttribute('data-link-prompt') || 'URL', 'https://');
        if (url && /^(https?:\/\/|mailto:)/i.test(url.trim())) document.execCommand('createLink', false, url.trim());
        break;
      }
      default: break;
    }
  }

  toolbar.addEventListener('mousedown', function (event) {
    // دکمه‌ها انتخاب متن را از کادر نگیرند
    if (event.target.closest('button')) event.preventDefault();
  });

  toolbar.addEventListener('click', function (event) {
    var button = event.target.closest('button[data-cmd]');
    if (button) run(button.getAttribute('data-cmd'));
  });

  // چسباندن فقط متن ساده (جلوگیری از ورود استایل و HTML ناخواسته از جاهای دیگر)
  surface.addEventListener('paste', function (event) {
    var clipboard = event.clipboardData || window.clipboardData;
    if (!clipboard) return;
    event.preventDefault();
    var text = clipboard.getData('text/plain');
    document.execCommand('insertText', false, text);
  });

  function sync() { source.value = surface.innerHTML; }
  surface.addEventListener('input', sync);
  form.addEventListener('submit', sync);
})();
