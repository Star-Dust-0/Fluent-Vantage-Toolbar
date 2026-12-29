/* Fluent Vantage Toolbar — landing page behaviour
   Theme, accent, language, reveal-on-scroll, the live flyout preview,
   the gallery lightbox, the light/dark compare slider and the release feed. */

(function () {
  "use strict";

  var REPO = "Star-Dust-0/Fluent-Vantage-Toolbar";
  var RELEASES_LATEST = "https://github.com/" + REPO + "/releases/latest";
  var API_LATEST = "https://api.github.com/repos/" + REPO + "/releases/latest";

  var root = document.documentElement;
  var store = {
    get: function (k) { try { return localStorage.getItem(k); } catch (e) { return null; } },
    set: function (k, v) { try { localStorage.setItem(k, v); } catch (e) {} }
  };

  /* ---------------- language ---------------- */
  var TEXT = {
    en: {
      "nav.features": "Features",
      "nav.preview": "Preview",
      "nav.built": "How it works",
      "nav.gallery": "Screenshots",
      "nav.download": "Download",
      "nav.github": "GitHub",

      "hero.pill": "v2.1.0 · Windows 11 · Legion & LOQ",
      "hero.title": "Battery and quick controls, back by the taskbar.",
      "hero.lede": "Fluent Vantage Toolbar brings the Lenovo Vantage toolbar back as a native Fluent flyout: battery health, thermal modes and the switches you use every day, one click from the tray.",
      "hero.cta.download": "Download for Windows",
      "hero.cta.features": "See features",
      "hero.cta.github": "View source",

      "stat.languages.value": "10",
      "stat.languages": "languages",
      "stat.packages.value": "3",
      "stat.packages": "packages",
      "stat.license.value": "MIT",
      "stat.license": "licence",
      "stat.runtime.value": "None",
      "stat.runtime": "runtime to install",

      "features.title": "Everything the toolbar did, in the Windows 11 design language",
      "features.lede": "Mica surfaces, Fluent icons, and the same hardware paths Lenovo Vantage uses, without a single extra service.",
      "feat.battery.title": "Battery at a glance",
      "feat.battery.body": "Charge, health, design and full-charge capacity, cycle count and manufacture date. The fill turns yellow at 20% and red at 5%.",
      "feat.thermal.title": "Thermal modes",
      "feat.thermal.body": "Quiet, Balanced and Performance with the original Vantage icons. Fn+Q, Fn+F10 and Fn+Esc update the toolbar the moment you press them.",
      "feat.controls.title": "Quick controls",
      "feat.controls.body": "Fn Lock, mic mute, conservation mode, rapid charge, touchpad lock, refresh rate and always-on USB, in the order you drag them.",
      "feat.tray.title": "A tray menu that belongs",
      "feat.tray.body": "A WinUI 3 MenuFlyout on the tray icon, placed on the right monitor and kept crisp across DPI and display changes.",
      "feat.updates.title": "Updates you can verify",
      "feat.updates.body": "The app downloads the installer itself, checks its SHA-256 against the release, and raises a Windows 11 notification before anything installs.",
      "feat.idle.title": "Zero idle cost",
      "feat.idle.body": "The refresh timer runs only while the flyout is open, and reopening it skips a rebuild when nothing changed.",

      "preview.title": "Try the flyout",
      "preview.lede": "Drag the charge, switch the thermal mode, flip the quick settings. This is a live copy of the flyout, not a picture.",
      "preview.notes.title": "What you are looking at",
      "preview.notes.1": "The battery fill changes colour with the charge: green above 20%, yellow at 20% and below, red at 5% and below.",
      "preview.notes.2": "The thermal tile cycles Quiet, Balanced and Performance. It reads the mode on launch and never changes it on its own.",
      "preview.notes.3": "Every quick control reads its real state from the hardware and confirms the change before the tile moves.",
      "preview.notes.4": "Tiles you never use can be hidden or reordered from Settings, and the layout is saved.",
      "preview.notes.fine": "The preview runs in your browser. It does not touch your laptop.",

      "demo.device": "My Legion 5 15ITH6H",
      "demo.battery": "My battery",
      "demo.batteryDetails": "Battery details",
      "demo.plugged": "Plugged in, not charging",
      "demo.quick": "Quick settings",
      "demo.about": "About your device",
      "demo.warranty": "Warranty options",
      "tile.mic": "Mute mic",
      "tile.conserve": "Conserve mode",
      "tile.rapid": "Rapid charging",
      "tile.touchpad": "Touchpad",

      "built.title": "Built on Windows, not around it",
      "built.lede": "No background service, no driver, no Lenovo software required. Four things do the work.",
      "built.idle.title": "Zero-idle background",
      "built.idle.body": "Nothing polls while the flyout is shut. Hardware events wake the UI, not a timer.",
      "built.wmi.title": "Lenovo WMI events",
      "built.wmi.body": "Native watchers on the Lenovo game-zone and utility events, so Fn+Q, Fn+F10 and Fn+Esc move the tiles instantly.",
      "built.gpu.title": "CCD and DXGI readings",
      "built.gpu.body": "Display modes come from Win32 CCD, and dedicated video memory from DXGI, so the numbers match Task Manager.",
      "built.update.title": "Verified updater",
      "built.update.body": "Downloads only from GitHub release hosts, refuses a package without a checksum, and waits for your confirmation.",

      "gallery.title": "Screenshots",
      "gallery.lede": "The flyout in both themes, the settings page with its accents, battery and device details, the reorder mode and about.",
      "gallery.compare": "Light",
      "gallery.compareDark": "Dark",
      "gallery.cap.light": "Main flyout, light",
      "gallery.cap.dark": "Main flyout, dark",
      "gallery.cap.settings": "Settings and accent",
      "gallery.cap.battery": "Battery details",
      "gallery.cap.reorder": "Reordering the controls",
      "gallery.cap.device": "Device details",
      "gallery.cap.about": "About and updates",

      "download.title": "Download",
      "download.lede": "Every package is self-contained, so no .NET installation is needed. Pick the one that matches how you want to install.",
      "pkg.installer": "Installer",
      "pkg.installer.note": "Adds Start menu and desktop shortcuts, and removes the old build.",
      "pkg.portable": "Portable",
      "pkg.portable.note": "Unzip and run. Keep every file in the same folder.",
      "pkg.offline": "Full offline",
      "pkg.offline.note": "Includes the Microsoft runtimes, for a machine with no internet.",
      "download.meta": "Windows 11 x64 · Lenovo Legion or LOQ · MIT licence",
      "download.all": "All releases",
      "download.released": "released",

      "req.title": "Requirements",
      "req.1": "Windows 11 on a Lenovo Legion or LOQ laptop.",
      "req.2": "No runtime to install: everything the app needs is bundled.",
      "req.3": "Administrator rights for the hardware controls, granted once by the installer.",
      "req.indep.title": "Independent by design",
      "req.indep.body": "The toolbar does not stop Lenovo services and does not change Windows settings behind your back. Controls that the machine cannot confirm stay disabled instead of pretending to work.",
      "req.langs.title": "Ten languages",
      "req.langs.body": "English, Arabic, French, German, Italian, Spanish, Portuguese, Russian, Simplified Chinese and Japanese, with the Arabic layout mirrored right to left.",

      "footer.tagline": "Battery and quick controls for Legion and LOQ laptops.",
      "footer.repo": "GitHub repository",
      "footer.releases": "Releases",
      "footer.changelog": "Changelog",
      "footer.license": "MIT licence",
      "footer.trademark": "Lenovo, Legion, LOQ and Vantage, and the Legion logo used as the app icon, are trademarks of Lenovo, used only to show which devices this project works with. This project is independent and is not affiliated with, sponsored or endorsed by Lenovo.",
      "footer.credit": "brought to you by",

      "mode.quiet": "Quiet",
      "mode.balanced": "Balanced",
      "mode.performance": "Performance",
      "status.plugged": "Plugged in, not charging",
      "status.charging": "Charging",
      "status.battery": "On battery"
    },

    ar: {
      "nav.features": "الميزات",
      "nav.preview": "معاينة",
      "nav.built": "كيف يعمل",
      "nav.gallery": "اللقطات",
      "nav.download": "التحميل",
      "nav.github": "GitHub",

      "hero.pill": "الإصدار 2.1.0 · ويندوز 11 · Legion و LOQ",
      "hero.title": "البطارية وأزرار التحكم السريع، عادت إلى جوار شريط المهام.",
      "hero.lede": "يعيد Fluent Vantage Toolbar شريط Lenovo Vantage إلى ويندوز 11 كلوحة عائمة بتصميم Fluent: صحة البطارية وأوضاع التبريد والأزرار التي تستخدمها كل يوم، على بعد نقرة من منطقة الإعلام.",
      "hero.cta.download": "تحميل لويندوز",
      "hero.cta.features": "استعرض الميزات",
      "hero.cta.github": "الشيفرة المصدرية",

      "stat.languages.value": "10",
      "stat.languages": "لغات",
      "stat.packages.value": "3",
      "stat.packages": "حزم",
      "stat.license.value": "MIT",
      "stat.license": "رخصة",
      "stat.runtime.value": "لا شيء",
      "stat.runtime": "مكوّنات إضافية",

      "features.title": "كل ما كان يفعله الشريط، بلغة تصميم ويندوز 11",
      "features.lede": "أسطح Mica وأيقونات Fluent ونفس مسارات العتاد التي يستخدمها Lenovo Vantage، دون أي خدمة إضافية.",
      "feat.battery.title": "البطارية بنظرة واحدة",
      "feat.battery.body": "الشحن والصحة والسعة التصميمية وسعة الشحن الكامل وعدد الدورات وتاريخ التصنيع. يتحول اللون إلى الأصفر عند 20% وإلى الأحمر عند 5%.",
      "feat.thermal.title": "أوضاع التبريد",
      "feat.thermal.body": "الهادئ والمتوازن والأداء بأيقونات Vantage الأصلية. تُحدِّث Fn+Q وFn+F10 وFn+Esc الشريط لحظة الضغط.",
      "feat.controls.title": "التحكم السريع",
      "feat.controls.body": "قفل Fn وكتم الميكروفون ووضع الحفاظ على البطارية والشحن السريع وقفل لوحة اللمس ومعدل التحديث وطاقة USB الدائمة، بالترتيب الذي تسحبه.",
      "feat.tray.title": "قائمة منطقة إعلام أصلية",
      "feat.tray.body": "قائمة MenuFlyout من WinUI 3 على رمز منطقة الإعلام، تظهر على الشاشة الصحيحة وتبقى حادة مع تغيّر الدقة والشاشات.",
      "feat.updates.title": "تحديثات يمكن التحقق منها",
      "feat.updates.body": "ينزّل التطبيق المثبّت بنفسه ويتحقق من بصمة SHA-256 مقابل الإصدار المنشور، ثم يعرض إشعار ويندوز 11 قبل أي تثبيت.",
      "feat.idle.title": "بلا استهلاك في الخمول",
      "feat.idle.body": "يعمل مؤقّت التحديث فقط أثناء فتح اللوحة، وإعادة فتحها تتجاوز إعادة البناء عندما لا يتغير شيء.",

      "preview.title": "جرّب اللوحة",
      "preview.lede": "اسحب نسبة الشحن وبدّل وضع التبريد واعكس أزرار التحكم السريع. هذه نسخة حيّة من اللوحة، وليست صورة.",
      "preview.notes.title": "ما الذي تراه",
      "preview.notes.1": "يتغير لون شريط البطارية مع الشحن: أخضر فوق 20%، وأصفر عند 20% أو أقل، وأحمر عند 5% أو أقل.",
      "preview.notes.2": "زر التبريد يتنقل بين الهادئ والمتوازن والأداء. يقرأ الوضع عند التشغيل ولا يغيّره من تلقاء نفسه.",
      "preview.notes.3": "كل زر يقرأ حالته الحقيقية من العتاد ويؤكد التغيير قبل أن يتحرك.",
      "preview.notes.4": "يمكن إخفاء الأزرار التي لا تستخدمها أو إعادة ترتيبها من الإعدادات، ويُحفظ التخطيط.",
      "preview.notes.fine": "المعاينة تعمل داخل متصفحك، ولا تلمس حاسبك.",

      "demo.device": "جهازي Legion 5 15ITH6H",
      "demo.battery": "بطاريتي",
      "demo.batteryDetails": "تفاصيل البطارية",
      "demo.plugged": "موصول بالكهرباء، لا يشحن",
      "demo.quick": "إعدادات سريعة",
      "demo.about": "حول جهازك",
      "demo.warranty": "خيارات الضمان",
      "tile.mic": "كتم الميكروفون",
      "tile.conserve": "وضع الحفاظ",
      "tile.rapid": "شحن سريع",
      "tile.touchpad": "لوحة اللمس",

      "built.title": "مبني على ويندوز، لا حوله",
      "built.lede": "لا خدمة في الخلفية، ولا تعريف، ولا حاجة إلى برامج Lenovo. أربعة أشياء تقوم بالعمل.",
      "built.idle.title": "خمول بلا استهلاك",
      "built.idle.body": "لا شيء يستعلم دورياً واللوحة مغلقة. أحداث العتاد تُنبّه الواجهة، لا المؤقّت.",
      "built.wmi.title": "أحداث Lenovo WMI",
      "built.wmi.body": "مراقبات أصلية لأحداث Lenovo، فتُحدِّث Fn+Q وFn+F10 وFn+Esc الأزرار فوراً.",
      "built.gpu.title": "قراءات CCD وDXGI",
      "built.gpu.body": "أوضاع العرض من Win32 CCD وذاكرة الرسوميات المخصّصة من DXGI، فالأرقام تطابق إدارة المهام.",
      "built.update.title": "محدّث موثّق",
      "built.update.body": "ينزّل من مضيفات إصدارات GitHub فقط، ويرفض أي حزمة بلا بصمة، وينتظر تأكيدك.",

      "gallery.title": "لقطات الشاشة",
      "gallery.lede": "اللوحة في السمتين، وصفحة الإعدادات بألوان التمييز، وتفاصيل البطارية والجهاز، ووضع إعادة الترتيب، وصفحة حول.",
      "gallery.compare": "فاتح",
      "gallery.compareDark": "غامق",
      "gallery.cap.light": "اللوحة الرئيسية، فاتح",
      "gallery.cap.dark": "اللوحة الرئيسية، غامق",
      "gallery.cap.settings": "الإعدادات ولون التمييز",
      "gallery.cap.battery": "تفاصيل البطارية",
      "gallery.cap.reorder": "إعادة ترتيب الأزرار",
      "gallery.cap.device": "تفاصيل الجهاز",
      "gallery.cap.about": "حول والتحديثات",

      "download.title": "التحميل",
      "download.lede": "كل حزمة مكتفية ذاتياً ولا تحتاج تثبيت .NET. اختر ما يناسب طريقة تثبيتك.",
      "pkg.installer": "المثبّت",
      "pkg.installer.note": "يضيف اختصارات قائمة ابدأ وسطح المكتب، ويزيل النسخة القديمة.",
      "pkg.portable": "محمولة",
      "pkg.portable.note": "فك الضغط وشغّل. أبقِ كل الملفات في المجلد نفسه.",
      "pkg.offline": "كاملة دون إنترنت",
      "pkg.offline.note": "تضم مكوّنات Microsoft، لجهاز بلا اتصال.",
      "download.meta": "ويندوز 11 x64 · Lenovo Legion أو LOQ · رخصة MIT",
      "download.all": "كل الإصدارات",
      "download.released": "صدر في",

      "req.title": "المتطلبات",
      "req.1": "ويندوز 11 على حاسوب Lenovo Legion أو LOQ.",
      "req.2": "لا مكوّنات إضافية للتثبيت: كل ما يحتاجه التطبيق مضمّن.",
      "req.3": "صلاحيات المسؤول لأزرار العتاد، يمنحها المثبّت مرة واحدة.",
      "req.indep.title": "مستقل بالتصميم",
      "req.indep.body": "لا يوقف الشريط خدمات Lenovo ولا يغيّر إعدادات ويندوز من خلفك. الأزرار التي لا يستطيع الجهاز تأكيدها تبقى معطّلة بدل أن تدّعي النجاح.",
      "req.langs.title": "عشر لغات",
      "req.langs.body": "الإنجليزية والعربية والفرنسية والألمانية والإيطالية والإسبانية والبرتغالية والروسية والصينية المبسطة واليابانية، مع اتجاه عربي من اليمين إلى اليسار.",

      "footer.tagline": "البطارية وأزرار التحكم السريع لحواسيب Legion وLOQ.",
      "footer.repo": "مستودع GitHub",
      "footer.releases": "الإصدارات",
      "footer.changelog": "سجل التغييرات",
      "footer.license": "رخصة MIT",
      "footer.trademark": "أسماء Lenovo وLegion وLOQ وVantage وشعار Legion المستخدم كأيقونة للتطبيق علامات تجارية مملوكة لشركة Lenovo، وتُستخدم هنا لغرض التعريف فقط. هذا المشروع مستقل وغير تابع لشركة Lenovo ولا ترعاه ولا تعتمده.",
      "footer.credit": "مقدَّم من",

      "mode.quiet": "هادئ",
      "mode.balanced": "متوازن",
      "mode.performance": "أداء",
      "status.plugged": "موصول بالكهرباء، لا يشحن",
      "status.charging": "يشحن",
      "status.battery": "على البطارية"
    }
  };

  var lang = store.get("fvt.lang") === "ar" ? "ar" : "en";

  function t(key) {
    var pack = TEXT[lang] || TEXT.en;
    return Object.prototype.hasOwnProperty.call(pack, key) ? pack[key] : (TEXT.en[key] || key);
  }

  function applyLang(next) {
    lang = next;
    var dict = TEXT[lang];
    root.lang = lang;
    root.dir = lang === "ar" ? "rtl" : "ltr";

    document.querySelectorAll("[data-i18n]").forEach(function (el) {
      var key = el.getAttribute("data-i18n");
      if (dict[key] != null) el.textContent = dict[key];
    });
    document.querySelectorAll("[data-caption-key]").forEach(function (el) {
      var key = el.getAttribute("data-caption-key");
      if (dict[key] != null) el.setAttribute("data-caption", dict[key]);
    });

    var langLabel = document.getElementById("langLabel");
    if (langLabel) langLabel.textContent = lang === "ar" ? "English" : "العربية";
    var langBtn = document.getElementById("langBtn");
    if (langBtn) langBtn.setAttribute("aria-label", lang === "ar" ? "Switch to English" : "التبديل إلى العربية");

    store.set("fvt.lang", lang);
    updateThermal();
    updateBattery();
    updateDownloadMeta();
  }

  /* ---------------- theme ---------------- */
  var themeBtn = document.getElementById("themeBtn");
  var systemDark = window.matchMedia ? window.matchMedia("(prefers-color-scheme: dark)") : null;

  function setTheme(theme, persist) {
    root.setAttribute("data-theme", theme);
    var meta = document.querySelector('meta[name="theme-color"]:not([media])');
    if (meta) meta.setAttribute("content", theme === "dark" ? "#202020" : "#f3f3f3");
    if (persist) store.set("fvt.theme", theme);
  }

  var storedTheme = store.get("fvt.theme");
  setTheme(storedTheme || (systemDark && systemDark.matches ? "dark" : "light"), false);

  if (themeBtn) {
    themeBtn.addEventListener("click", function () {
      setTheme(root.getAttribute("data-theme") === "dark" ? "light" : "dark", true);
    });
  }
  if (systemDark && systemDark.addEventListener) {
    systemDark.addEventListener("change", function (e) {
      if (!store.get("fvt.theme")) setTheme(e.matches ? "dark" : "light", false);
    });
  }

  /* ---------------- accent ---------------- */
  var accentBtn = document.getElementById("accentBtn");
  var accentPanel = document.getElementById("accentPanel");
  var swatches = Array.prototype.slice.call(document.querySelectorAll(".accent-swatch"));

  function setAccent(name, persist) {
    var ok = swatches.some(function (s) { return s.getAttribute("data-accent-value") === name; });
    if (!ok) name = "teal";
    root.setAttribute("data-accent", name);
    swatches.forEach(function (s) {
      s.classList.toggle("active", s.getAttribute("data-accent-value") === name);
    });
    if (persist) store.set("fvt.accent", name);
  }

  setAccent(store.get("fvt.accent") || "teal", false);

  swatches.forEach(function (s) {
    s.addEventListener("click", function () {
      setAccent(s.getAttribute("data-accent-value"), true);
      closeAccentPanel();
    });
  });

  function closeAccentPanel() {
    if (!accentPanel) return;
    accentPanel.classList.remove("open");
    if (accentBtn) accentBtn.setAttribute("aria-expanded", "false");
  }

  if (accentBtn && accentPanel) {
    accentBtn.addEventListener("click", function (e) {
      e.stopPropagation();
      var open = accentPanel.classList.toggle("open");
      accentBtn.setAttribute("aria-expanded", open ? "true" : "false");
    });
    document.addEventListener("click", function (e) {
      if (!accentPanel.contains(e.target) && e.target !== accentBtn) closeAccentPanel();
    });
    document.addEventListener("keydown", function (e) {
      if (e.key === "Escape") closeAccentPanel();
    });
  }

  /* ---------------- language button ---------------- */
  var langBtn = document.getElementById("langBtn");
  if (langBtn) {
    langBtn.addEventListener("click", function () {
      applyLang(lang === "ar" ? "en" : "ar");
    });
  }
  applyLang(lang);

  /* ---------------- reveal on scroll ---------------- */
  var revealEls = Array.prototype.slice.call(document.querySelectorAll(".reveal"));
  if ("IntersectionObserver" in window) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) {
          entry.target.classList.add("in-view");
          io.unobserve(entry.target);
        }
      });
    }, { rootMargin: "0px 0px -8% 0px", threshold: 0.08 });
    revealEls.forEach(function (el) { io.observe(el); });
  } else {
    revealEls.forEach(function (el) { el.classList.add("in-view"); });
  }

  /* ---------------- reveal light following the pointer ---------------- */
  document.querySelectorAll(".card").forEach(function (card) {
    card.addEventListener("pointermove", function (e) {
      var r = card.getBoundingClientRect();
      card.style.setProperty("--mx", (e.clientX - r.left) + "px");
      card.style.setProperty("--my", (e.clientY - r.top) + "px");
    });
  });

  /* ---------------- hero tilt ---------------- */
  var heroVisual = document.getElementById("heroVisual");
  var flyout3d = document.getElementById("flyout3d");
  if (heroVisual && flyout3d && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    heroVisual.addEventListener("pointermove", function (e) {
      var r = heroVisual.getBoundingClientRect();
      var px = (e.clientX - r.left) / r.width - 0.5;
      var py = (e.clientY - r.top) / r.height - 0.5;
      flyout3d.style.transform = "rotateX(" + (-py * 7).toFixed(2) + "deg) rotateY(" + (px * 9).toFixed(2) + "deg) translateZ(6px)";
    });
    heroVisual.addEventListener("pointerleave", function () {
      flyout3d.style.transform = "";
    });
  }

  /* ---------------- live flyout preview ---------------- */
  var slider = document.getElementById("chargeSlider");
  var battery = document.getElementById("battery");
  var fill = document.getElementById("batteryFill");
  var textDark = document.getElementById("batteryTextDark");
  var textLight = document.getElementById("batteryTextLight");
  var statusEl = document.getElementById("batteryStatus");
  var thermalTile = document.getElementById("thermalTile");
  var thermalLabel = document.getElementById("thermalLabel");
  var level = 59;

  function levelClass(v) {
    if (v <= 5) return "critical";
    if (v <= 20) return "low";
    return "ok";
  }

  function updateBattery() {
    if (!battery || !fill) return;
    var v = level;
    fill.style.width = v + "%";
    battery.setAttribute("data-level", levelClass(v));
    battery.style.setProperty("--fill", v + "%");
    if (textDark) textDark.textContent = v + "%";
    if (textLight) textLight.textContent = v + "%";
    if (slider) slider.style.setProperty("--pct", v + "%");
    if (statusEl) {
      statusEl.textContent = v >= 95 ? t("status.plugged") : (v <= 100 && v > 0 ? t("status.plugged") : t("status.battery"));
    }
  }

  if (slider) {
    slider.addEventListener("input", function () {
      level = parseInt(slider.value, 10) || 0;
      updateBattery();
    });
  }

  var MODES = ["quiet", "balanced", "performance"];
  var modeIndex = 0;

  function updateThermal() {
    if (!thermalTile) return;
    var mode = MODES[modeIndex];
    thermalTile.setAttribute("data-mode", mode);
    thermalTile.classList.add("is-on");
    thermalTile.setAttribute("aria-pressed", "true");
    if (thermalLabel) thermalLabel.textContent = t("mode." + mode);
  }

  if (thermalTile) {
    thermalTile.addEventListener("click", function () {
      modeIndex = (modeIndex + 1) % MODES.length;
      updateThermal();
    });
  }

  document.querySelectorAll(".tile[data-toggle]").forEach(function (tile) {
    tile.addEventListener("click", function () {
      var on = tile.getAttribute("aria-pressed") === "true";
      tile.setAttribute("aria-pressed", on ? "false" : "true");
    });
  });

  updateBattery();
  updateThermal();

  /* ---------------- light / dark compare ---------------- */
  var compareRange = document.getElementById("compareRange");
  var compareTop = document.getElementById("compareTop");
  var compareHandle = document.getElementById("compareHandle");
  var compareStage = document.getElementById("compareStage");

  function setCompare(pct) {
    pct = Math.max(0, Math.min(100, pct));
    if (compareTop) compareTop.style.width = pct + "%";
    if (compareHandle) compareHandle.style.left = pct + "%";
    if (compareRange) compareRange.value = String(Math.round(pct));
  }

  if (compareRange) {
    compareRange.addEventListener("input", function () {
      setCompare(parseFloat(compareRange.value));
    });
  }
  if (compareStage) {
    var dragging = false;
    compareStage.addEventListener("pointerdown", function (e) {
      dragging = true;
      var r = compareStage.getBoundingClientRect();
      setCompare(((e.clientX - r.left) / r.width) * 100);
    });
    window.addEventListener("pointermove", function (e) {
      if (!dragging || !compareStage) return;
      var r = compareStage.getBoundingClientRect();
      setCompare(((e.clientX - r.left) / r.width) * 100);
    });
    window.addEventListener("pointerup", function () { dragging = false; });
    setCompare(50);
  }

  /* ---------------- lightbox ---------------- */
  var lightbox = document.getElementById("lightbox");
  var lbImage = document.getElementById("lbImage");
  var lbCaption = document.getElementById("lbCaption");
  var lbClose = document.getElementById("lbClose");
  var lastFocus = null;

  function openLightbox(src, caption, alt) {
    if (!lightbox) return;
    lastFocus = document.activeElement;
    lbImage.src = src;
    lbImage.alt = alt || caption || "";
    lbCaption.textContent = caption || "";
    lightbox.hidden = false;
    requestAnimationFrame(function () { lightbox.classList.add("open"); });
    document.body.style.overflow = "hidden";
    if (lbClose) lbClose.focus();
  }

  function closeLightbox() {
    if (!lightbox || lightbox.hidden) return;
    lightbox.classList.remove("open");
    document.body.style.overflow = "";
    window.setTimeout(function () { lightbox.hidden = true; lbImage.src = ""; }, 200);
    if (lastFocus && lastFocus.focus) lastFocus.focus();
  }

  document.querySelectorAll(".shot-card").forEach(function (card) {
    card.addEventListener("click", function () {
      var key = card.getAttribute("data-caption-key");
      var img = card.querySelector("img");
      openLightbox(card.getAttribute("data-src"), key ? t(key) : "", img ? img.alt : "");
    });
  });

  if (lbClose) lbClose.addEventListener("click", closeLightbox);
  if (lightbox) {
    lightbox.addEventListener("click", function (e) {
      if (e.target === lightbox) closeLightbox();
    });
  }
  document.addEventListener("keydown", function (e) {
    if (e.key === "Escape") closeLightbox();
  });

  /* ---------------- release feed ---------------- */
  var versionChip = document.getElementById("versionChip");
  var downloadMeta = document.getElementById("downloadMeta");
  var release = null;

  function formatSize(bytes) {
    if (!bytes) return "";
    var mb = bytes / 1000000;
    return (mb >= 100 ? mb.toFixed(0) : mb.toFixed(1)) + " MB";
  }

  function assetFor(keyword) {
    if (!release || !release.assets) return null;
    var wanted = keyword;
    var hit = release.assets.filter(function (a) {
      return a.name.toLowerCase().indexOf(wanted) !== -1;
    })[0];
    return hit || null;
  }

  function updateDownloadMeta() {
    if (!downloadMeta) return;
    if (!release) {
      downloadMeta.textContent = t("download.meta");
      return;
    }
    var date = "";
    if (release.published_at) {
      try {
        date = new Intl.DateTimeFormat(lang === "ar" ? "ar-EG" : "en-GB", {
          day: "numeric", month: "short", year: "numeric"
        }).format(new Date(release.published_at));
      } catch (e) { date = release.published_at.slice(0, 10); }
    }
    downloadMeta.textContent = release.tag_name + (date ? " · " + t("download.released") + " " + date : "") + " · " + t("download.meta");
  }

  function applyRelease(data) {
    release = data;
    if (!data || !data.tag_name) return;
    if (versionChip) versionChip.textContent = data.tag_name;

    var map = [
      ["pkg-installer", "size-installer", "installer"],
      ["pkg-portable", "size-portable", "portable"],
      ["pkg-offline", "size-offline", "offline"]
    ];
    map.forEach(function (row) {
      var link = document.getElementById(row[0]);
      var sizeEl = document.getElementById(row[1]);
      var asset = assetFor(row[2]);
      if (!asset) return;
      if (link) link.href = asset.browser_download_url;
      if (sizeEl) sizeEl.textContent = formatSize(asset.size);
    });
    updateDownloadMeta();
  }

  function loadRelease() {
    var cached = null;
    try { cached = JSON.parse(sessionStorage.getItem("fvt.release") || "null"); } catch (e) { cached = null; }
    if (cached && cached.tag_name) { applyRelease(cached); return; }

    if (!window.fetch) return;
    fetch(API_LATEST, { headers: { Accept: "application/vnd.github+json" } })
      .then(function (r) { if (!r.ok) throw new Error("http " + r.status); return r.json(); })
      .then(function (data) {
        applyRelease(data);
        try { sessionStorage.setItem("fvt.release", JSON.stringify(data)); } catch (e) {}
      })
      .catch(function () {
        /* keep the static fallback: the three buttons already point at /releases/latest */
        document.querySelectorAll(".package").forEach(function (p) { p.href = RELEASES_LATEST; });
      });
  }

  loadRelease();

  /* ---------------- sticky top bar ---------------- */
  var topbar = document.getElementById("topbar");
  if (topbar) {
    var onScroll = function () {
      topbar.classList.toggle("is-stuck", window.scrollY > 8);
    };
    window.addEventListener("scroll", onScroll, { passive: true });
    onScroll();
  }
})();
