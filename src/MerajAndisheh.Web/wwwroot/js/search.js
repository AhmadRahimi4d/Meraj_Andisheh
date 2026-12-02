// search.js — پیشنهاد زنده‌ی جستجو در هدر (مرحله‌ی ۱۲).
// از ۲ نویسه، با تأخیر ۲۵۰ میلی‌ثانیه، حداکثر ۸ پیشنهاد از /api/suggest. بدون وابستگی بیرونی.
// متن پیشنهادها فقط با textContent درج می‌شود (امن در برابر HTML تزریقی).
(function () {
  "use strict";

  var input = document.querySelector("input[data-suggest-url]");
  if (!input || !input.form) { return; }

  var form = input.form;
  var url = input.getAttribute("data-suggest-url");
  var DELAY_MS = 250;
  var MIN_CHARS = 2;

  var labels = {
    content: input.getAttribute("data-label-content") || "",
    topic: input.getAttribute("data-label-topic") || "",
    person: input.getAttribute("data-label-person") || ""
  };

  var list = document.createElement("ul");
  list.className = "suggest";
  list.id = "suggest-list";
  list.setAttribute("role", "listbox");
  list.setAttribute("aria-label", input.getAttribute("data-label-list") || "");
  list.hidden = true;
  form.appendChild(list);

  input.setAttribute("role", "combobox");
  input.setAttribute("aria-autocomplete", "list");
  input.setAttribute("aria-controls", list.id);
  input.setAttribute("aria-expanded", "false");

  var timer = null;
  var controller = null;
  var links = [];
  var active = -1;

  function close() {
    list.hidden = true;
    list.textContent = "";
    links = [];
    active = -1;
    input.setAttribute("aria-expanded", "false");
    input.removeAttribute("aria-activedescendant");
  }

  function setActive(index) {
    if (active >= 0 && links[active]) { links[active].setAttribute("aria-selected", "false"); }
    active = index;
    if (active >= 0 && links[active]) {
      links[active].setAttribute("aria-selected", "true");
      input.setAttribute("aria-activedescendant", links[active].id);
    } else {
      input.removeAttribute("aria-activedescendant");
    }
  }

  function render(items) {
    list.textContent = "";
    links = [];
    active = -1;

    if (!items || !items.length) { close(); return; }

    items.forEach(function (item, index) {
      var li = document.createElement("li");
      li.setAttribute("role", "presentation");

      var a = document.createElement("a");
      a.className = "suggest__link";
      a.id = "suggest-option-" + index;
      a.href = item.url;
      a.setAttribute("role", "option");
      a.setAttribute("aria-selected", "false");

      var kind = document.createElement("span");
      kind.className = "suggest__kind";
      kind.textContent = labels[item.kind] || "";

      var title = document.createElement("span");
      title.className = "suggest__title";
      title.textContent = item.title;

      a.appendChild(kind);
      a.appendChild(title);
      li.appendChild(a);
      list.appendChild(li);
      links.push(a);
    });

    list.hidden = false;
    input.setAttribute("aria-expanded", "true");
  }

  function request() {
    var q = input.value.trim();
    if (q.length < MIN_CHARS) { close(); return; }

    if (controller) { controller.abort(); }
    controller = new AbortController();

    fetch(url + "?q=" + encodeURIComponent(q), {
      headers: { "Accept": "application/json" },
      credentials: "same-origin",
      signal: controller.signal
    })
      .then(function (response) { return response.ok ? response.json() : []; })
      .then(render)
      .catch(function (error) { if (error && error.name !== "AbortError") { close(); } });
  }

  input.addEventListener("input", function () {
    clearTimeout(timer);
    timer = setTimeout(request, DELAY_MS);
  });

  input.addEventListener("keydown", function (event) {
    if (event.key === "Escape") { close(); return; }
    if (list.hidden || !links.length) { return; }

    if (event.key === "ArrowDown") {
      event.preventDefault();
      setActive(active + 1 >= links.length ? 0 : active + 1);
    } else if (event.key === "ArrowUp") {
      event.preventDefault();
      setActive(active - 1 < 0 ? links.length - 1 : active - 1);
    } else if (event.key === "Enter" && active >= 0) {
      event.preventDefault();
      window.location.href = links[active].href;
    }
  });

  document.addEventListener("click", function (event) {
    if (!form.contains(event.target)) { close(); }
  });
})();
