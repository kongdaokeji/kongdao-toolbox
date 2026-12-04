/* 启动封面 —— 深度参考「空岛AI多账号登陆器」的 StartupCover（其来源为空岛安装器 v9 组件），
   为空岛图吧工具箱做同款移植。

   结构：胶囊徽标 + SVG 霓虹描边立体标题（青/粉/红/白四层描边 + 银色渐变填充）
        + 两道椭圆轨道 + 3D 环绕层（漂浮图标 / 文字，按 rAF 实时算 z 轴景深）
        + 扫描光带 + 五颗漂浮粒子 + 底部加载文字（自带呼吸圆点）
   无进度条；加载状态由宿主经 setStatus 推送。 */
(function () {
  var BADGE_TEXT = "KongDao Toolbox";
  var LOADING_TEXT = "正在初始化...";
  var DONE_TEXT = "初始化完成，正在进入主页...";
  /* 环绕图标：使用随包应用图标（离线可用），由宿主以虚拟域名映射注入 */
  var ORBIT_LOGOS = ["/KongdaoAppIcon.png", "/KongdaoAppIcon.png", "/KongdaoAppIcon.png", "/KongdaoAppIcon.png"];
  /* 环绕文字：图吧语境 */
  var ORBIT_WORDS = ["快速验机", "烤机压测", "空间清理", "AI 助手", "LOADING", "启动中"];

  var el = null, scene = null, loading = null;
  var items = [], refs = [], raf = 0, done = false, startedAt = 0;

  function esc(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, function (c) {
      return { "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c];
    });
  }

  /* 每个环绕元素的轨道参数（与参考版系数一致） */
  function makeItem(type, content, i) {
    var angle = (i * 37 + Math.random() * 80) * Math.PI / 180;
    var radiusX = type === "img" ? 360 + Math.random() * 105 : 270 + Math.random() * 250;
    var radiusZ = type === "img" ? 200 + Math.random() * 95 : 165 + Math.random() * 165;
    var height = -112 + Math.random() * 240;
    var speed = (type === "img" ? 0.34 : 0.48) + Math.random() * 0.44;
    var dir = Math.random() > 0.42 ? 1 : -1;
    var wobble = 14 + Math.random() * 34;
    return {
      id: type + "-" + i + "-" + content,
      type: type,
      content: content,
      angle: angle, radiusX: radiusX, radiusZ: radiusZ, height: height,
      speed: speed, dir: dir, wobble: wobble,
      size: (76 + Math.random() * 24) + "px",
      bobSpeed: (2.2 + Math.random() * 2.2) + "s",
      fontSize: (22 + Math.random() * 18) + "px",
      flickerSpeed: (1.8 + Math.random() * 2.6) + "s"
    };
  }

  /* 标题字号自适应：按「全角=1、半角≈0.56」估算文本宽度，
     反推能塞进 viewBox 安全区（1180×0.90）的最大字号。 */
  function titleSize(name) {
    var units = 0;
    for (var i = 0; i < name.length; i++) {
      units += name.charCodeAt(i) > 255 ? 1 : 0.56;
    }
    if (units <= 0) return 132;
    var size = Math.floor((1180 * 0.90) / (units * 1.14));  // 1.14 = 1 + letter-spacing .14em
    return Math.max(72, Math.min(132, size));               // 不低于 72，不高于原 132
  }

  function build(brandName) {
    var i, html = "";
    var tSize = titleSize(brandName || "");
    var titleVars = '--title-size:' + tSize + 'px;';
    for (i = 0; i < ORBIT_LOGOS.length; i++) items.push(makeItem("img", ORBIT_LOGOS[i], i));
    for (i = 0; i < ORBIT_WORDS.length; i++) {
      items.push(makeItem("word", ORBIT_WORDS[i], i + ORBIT_LOGOS.length));
    }
    for (i = 0; i < items.length; i++) {
      var it = items[i];
      var style = "--size:" + it.size + ";--bob-speed:" + it.bobSpeed +
                  ";--font-size:" + it.fontSize + ";--flicker-speed:" + it.flickerSpeed;
      html += '<div class="orbit-item" style="' + style + '">' +
        (it.type === "img"
          ? '<img src="' + esc(it.content) + '" alt="环绕装饰" draggable="false" decoding="async" />'
          : '<span class="mini-word">' + esc(it.content) + "</span>") +
        "</div>";
    }
    return '<div class="startup-cover-shell" id="splash">' +
      '<section class="cover" aria-label="' + esc(brandName) + '加载封面">' +
        '<i class="particle p1"></i><i class="particle p2"></i><i class="particle p3"></i>' +
        '<i class="particle p4"></i><i class="particle p5"></i>' +
        '<section class="stage">' +
          '<div class="badge"><span class="badge-dot"></span><span>' + esc(BADGE_TEXT) + "</span></div>" +
          '<div class="logo-wrap">' +
            '<div class="orbit-line"></div>' +
            '<div class="orbit-line line2"></div>' +
            '<div class="orbit-scene" id="spOrbit">' + html + "</div>" +
            '<div class="shine-line"></div>' +
            '<svg class="neon-svg" viewBox="0 0 1180 260" style="' + titleVars + '" role="img" aria-label="' + esc(brandName) + '">' +
              "<defs>" +
                '<linearGradient id="startupSilverFill" x1="0" y1="0" x2="1" y2="1">' +
                  '<stop offset="0%" stop-color="#ffffff"></stop>' +
                  '<stop offset="18%" stop-color="#7fefff"></stop>' +
                  '<stop offset="38%" stop-color="#f4f7ff"></stop>' +
                  '<stop offset="58%" stop-color="#8d96aa"></stop>' +
                  '<stop offset="78%" stop-color="#ffffff"></stop>' +
                  '<stop offset="100%" stop-color="#9ff8ff"></stop>' +
                "</linearGradient>" +
                '<filter id="startupMetalGlow" x="-30%" y="-60%" width="160%" height="220%">' +
                  '<feGaussianBlur stdDeviation="2.8" result="blur"></feGaussianBlur>' +
                  '<feColorMatrix in="blur" type="matrix" ' +
                    'values="0 0 0 0 0.25  0 0 0 0 0.95  0 0 0 0 1  0 0 0 .85 0" result="glow"></feColorMatrix>' +
                  "<feMerge>" +
                    '<feMergeNode in="glow"></feMergeNode>' +
                    '<feMergeNode in="SourceGraphic"></feMergeNode>' +
                  "</feMerge>" +
                "</filter>" +
              "</defs>" +
              '<text x="50%" y="166" text-anchor="middle" class="title-stroke-red title-copy">' + esc(brandName) + "</text>" +
              '<text x="50%" y="166" text-anchor="middle" class="title-stroke-cyan title-copy">' + esc(brandName) + "</text>" +
              '<text x="50%" y="166" text-anchor="middle" class="title-stroke-pink title-copy">' + esc(brandName) + "</text>" +
              '<text x="50%" y="166" text-anchor="middle" class="title-fill title-copy">' + esc(brandName) + "</text>" +
              '<text x="50%" y="166" text-anchor="middle" class="title-stroke-white title-copy">' + esc(brandName) + "</text>" +
            "</svg>" +
          "</div>" +
          '<div class="loading-text" id="spLoading">' + esc(LOADING_TEXT) + "</div>" +
        "</section>" +
      "</section>" +
    "</div>";
  }

  /* rAF 每帧算轨道位置 + 景深 + 模糊 + 缩放（与参考版系数一致） */
  function frame(t) {
    var r = (t - startedAt) / 1000;
    for (var k = 0; k < items.length; k++) {
      var it = items[k], node = refs[k];
      if (!node) continue;
      var ang = it.angle + r * it.speed * it.dir;
      var x = Math.cos(ang) * it.radiusX;
      var z = Math.sin(ang) * it.radiusZ;
      var y = it.height + Math.sin(r * 1.4 + k) * it.wobble;
      var depth = (z + 320) / 640;
      var persp = 1050 / Math.max(1, 1050 - z);
      var lim = Math.max(200, (window.innerWidth || 1340) / 2 - 150) / persp;
      if (x > lim) x = lim; else if (x < -lim) x = -lim;
      var wide = 0.58 + depth * 0.72;
      var scale = it.type === "img" ? Math.min(1, wide / persp) : wide;
      var opacity = 0.38 + depth * 0.62;
      var blur = z < -80 ? 1.5 : 0;
      var rot = Math.sin(ang) * 18;
      node.style.zIndex = String(Math.round(10 + depth * 30));
      node.style.opacity = opacity.toFixed(3);
      node.style.filter = "blur(" + blur + "px)";
      node.style.transform =
        "translate3d(" + x.toFixed(2) + "px, " + y.toFixed(2) + "px, " + z.toFixed(2) + "px)" +
        " scale(" + scale.toFixed(3) + ") rotateZ(" + rot.toFixed(2) + "deg)";
    }
    raf = window.requestAnimationFrame(frame);
  }

  function notifyHost(message) {
    try {
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage(message);
      }
    } catch (e) { /* 宿主通道不可用时静默 */ }
  }

  window.Splash = {
    start: function (brandName) {
      if (document.getElementById("splash")) return;
      items = []; refs = []; done = false;
      if (raf) { window.cancelAnimationFrame(raf); raf = 0; }
      var wrap = document.createElement("div");
      wrap.innerHTML = build(brandName || "空岛图吧工具箱");
      document.body.appendChild(wrap.firstChild);
      el = document.getElementById("splash");
      scene = document.getElementById("spOrbit");
      loading = document.getElementById("spLoading");
      if (scene) refs = Array.prototype.slice.call(scene.children);
      startedAt = (window.performance && performance.now) ? performance.now() : Date.now();
      frame(startedAt);
      notifyHost("splash-cover-ready");
    },
    setProgress: function () {},
    setStatus: function (text) {
      if (loading && text) loading.textContent = String(text);
    },
    markDone: function () {
      if (loading) loading.textContent = DONE_TEXT;
    },
    /* 完成：补一段最短展示时长 → 加 leaving（.7s 过渡）→ 通知宿主移除承载层 */
    finish: function (minMs) {
      if (done) return;
      done = true;
      var elapsed = ((window.performance && performance.now) ? performance.now() : Date.now()) - startedAt;
      var wait = Math.max(0, (minMs == null ? 1600 : minMs) - elapsed);
      setTimeout(function () {
        if (el) el.classList.add("leaving");
        setTimeout(function () {
          if (raf) { window.cancelAnimationFrame(raf); raf = 0; }
          notifyHost("splash-cover-finished");
        }, 720);
      }, wait);
    }
  };
})();
