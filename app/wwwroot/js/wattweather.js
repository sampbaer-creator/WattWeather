// WattWeather native-feel helpers: animated sky, gestures, pager, PWA plumbing.
(() => {
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)").matches;
    let deferredInstall = null;

    window.addEventListener("beforeinstallprompt", event => {
        event.preventDefault();
        deferredInstall = event;
    });

    // Light tap feedback on Android (iOS ignores vibrate; CSS press states cover it).
    document.addEventListener("pointerdown", event => {
        if (event.target.closest?.("button, a, .tap")) haptic(6);
    }, { passive: true });

    function haptic(ms = 10) {
        try { navigator.vibrate?.(ms); } catch { /* not supported */ }
    }

    // ---------------------------------------------------------------- Sky engine
    const sky = (() => {
        let canvas, ctx, w = 0, h = 0, dpr = 1, mood = "", particles = [], clouds = [], flash = 0, raf = 0, last = 0;

        function ensure() {
            if (canvas?.isConnected) return true;
            canvas = document.getElementById("sky-canvas");
            if (!canvas) return false;
            ctx = canvas.getContext("2d");
            resize();
            window.addEventListener("resize", resize);
            return true;
        }

        function resize() {
            if (!canvas) return;
            dpr = Math.min(devicePixelRatio || 1, 2);
            w = innerWidth; h = innerHeight;
            canvas.width = w * dpr; canvas.height = h * dpr;
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
            seed();
        }

        const rand = (a, b) => a + Math.random() * (b - a);

        function seed() {
            particles = []; clouds = [];
            const area = (w * h) / (390 * 844);
            if (mood === "rain" || mood === "storm") {
                const n = Math.round((mood === "storm" ? 220 : 150) * area);
                for (let i = 0; i < n; i++) particles.push({ x: rand(0, w), y: rand(-h, h), len: rand(10, 24), v: rand(700, 1100), o: rand(.15, .45) });
            } else if (mood === "snow") {
                const n = Math.round(120 * area);
                for (let i = 0; i < n; i++) particles.push({ x: rand(0, w), y: rand(-h, h), r: rand(1, 3.6), v: rand(25, 70), sway: rand(0, Math.PI * 2), o: rand(.4, .95) });
            } else if (mood === "clear-night" || mood === "cloudy-night") {
                const n = Math.round((mood === "clear-night" ? 140 : 50) * area);
                for (let i = 0; i < n; i++) particles.push({ x: rand(0, w), y: rand(0, h * .7), r: rand(.4, 1.6), tw: rand(0, Math.PI * 2), sp: rand(.6, 2) });
            }
            const cloudy = { "cloudy-day": 7, "cloudy-night": 6, rain: 6, storm: 7, fog: 9, snow: 5, "clear-day": 2, "clear-night": 0 }[mood] ?? 0;
            for (let i = 0; i < cloudy; i++) clouds.push({ x: rand(-200, w), y: rand(-40, mood === "fog" ? h : h * .45), s: rand(.7, 1.8), v: rand(4, 14) });
        }

        function cloudColor() {
            switch (mood) {
                case "storm": return [70, 76, 96, .55];
                case "rain": return [150, 160, 180, .35];
                case "cloudy-night": return [90, 100, 130, .25];
                case "fog": return [235, 235, 240, .22];
                case "snow": return [240, 244, 252, .35];
                default: return [255, 255, 255, .4];
            }
        }

        function drawCloud(c, rgba) {
            const [r, g, b, a] = rgba;
            const base = 90 * c.s;
            for (const [dx, dy, rr] of [[0, 0, 1], [.8, -.25, .8], [-.8, .1, .75], [1.5, .15, .6], [-1.4, .2, .55]]) {
                const gx = c.x + dx * base, gy = c.y + dy * base, rad = base * rr * 1.2;
                const grad = ctx.createRadialGradient(gx, gy, 0, gx, gy, rad);
                grad.addColorStop(0, `rgba(${r},${g},${b},${a})`);
                grad.addColorStop(1, `rgba(${r},${g},${b},0)`);
                ctx.fillStyle = grad;
                ctx.beginPath(); ctx.arc(gx, gy, rad, 0, Math.PI * 2); ctx.fill();
            }
        }

        function frame(t) {
            raf = requestAnimationFrame(frame);
            if (document.hidden) return;
            const dt = Math.min((t - last) / 1000 || 0, .05); last = t;
            ctx.clearRect(0, 0, w, h);

            // stars
            if (mood.endsWith("night")) {
                for (const p of particles) {
                    p.tw += dt * p.sp;
                    ctx.globalAlpha = .35 + Math.sin(p.tw) * .35 + .3;
                    ctx.fillStyle = "#fff";
                    ctx.beginPath(); ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2); ctx.fill();
                }
                ctx.globalAlpha = 1;
            }

            const cc = cloudColor();
            for (const c of clouds) {
                c.x += c.v * dt;
                if (c.x - 260 * c.s > w) { c.x = -260 * c.s; c.y = rand(-40, mood === "fog" ? h : h * .45); }
                drawCloud(c, cc);
            }

            if (mood === "rain" || mood === "storm") {
                ctx.strokeStyle = "rgba(200,220,255,1)";
                ctx.lineWidth = 1.2; ctx.lineCap = "round";
                const slant = mood === "storm" ? .28 : .14;
                for (const p of particles) {
                    p.y += p.v * dt; p.x += p.v * slant * dt;
                    if (p.y > h) { p.y = rand(-60, -10); p.x = rand(-w * .3, w); }
                    ctx.globalAlpha = p.o;
                    ctx.beginPath(); ctx.moveTo(p.x, p.y); ctx.lineTo(p.x - p.len * slant, p.y - p.len); ctx.stroke();
                }
                ctx.globalAlpha = 1;
            }

            if (mood === "snow") {
                ctx.fillStyle = "#fff";
                for (const p of particles) {
                    p.sway += dt; p.y += p.v * dt; p.x += Math.sin(p.sway) * 18 * dt;
                    if (p.y > h + 5) { p.y = -5; p.x = rand(0, w); }
                    ctx.globalAlpha = p.o;
                    ctx.beginPath(); ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2); ctx.fill();
                }
                ctx.globalAlpha = 1;
            }

            if (mood === "storm") {
                if (flash <= 0 && Math.random() < dt * .18) { flash = 1; haptic(20); }
                if (flash > 0) {
                    ctx.fillStyle = `rgba(230,235,255,${Math.max(0, flash * (Math.random() > .3 ? .55 : .15))})`;
                    ctx.fillRect(0, 0, w, h);
                    flash -= dt * 2.6;
                }
            }
        }

        function set(next) {
            if (!ensure()) return;
            document.documentElement.dataset.mood = next;
            const meta = document.querySelector('meta[name="theme-color"]');
            if (meta) meta.content = getComputedStyle(document.documentElement).getPropertyValue("--sky-top").trim() || "#0b1026";
            if (next === mood) return;
            mood = next;
            seed();
            if (reducedMotion) { cancelAnimationFrame(raf); raf = 0; last = 0; frame(0); cancelAnimationFrame(raf); return; }
            if (!raf) raf = requestAnimationFrame(frame);
        }

        return { set };
    })();

    // ---------------------------------------------------------------- Pager + pull to refresh
    const pagers = new WeakMap();

    function attachPager(pager, dotnet) {
        if (!pager || pagers.has(pager)) return;
        let current = -1, settle = 0;
        const state = { dotnet };
        pagers.set(pager, state);

        pager.addEventListener("scroll", () => {
            clearTimeout(settle);
            settle = setTimeout(() => {
                const index = Math.round(pager.scrollLeft / pager.clientWidth);
                if (index !== current) {
                    current = index;
                    haptic(5);
                    state.dotnet.invokeMethodAsync("OnPageChanged", index);
                }
            }, 90);
        }, { passive: true });

        // Large-title collapse: publish vertical scroll progress per page.
        pager.addEventListener("scroll", event => {
            const page = event.target;
            if (!page.classList?.contains("city-page")) return;
            const p = Math.min(Math.max(page.scrollTop / 140, 0), 1);
            page.style.setProperty("--collapse", p.toFixed(3));
        }, { passive: true, capture: true });

        // Pull to refresh
        let startY = 0, startX = 0, pulling = false, dy = 0, page = null, busy = false;
        const threshold = 80;
        pager.addEventListener("touchstart", event => {
            page = event.target.closest(".city-page");
            if (!page || busy || page.scrollTop > 0) { page = null; return; }
            startY = event.touches[0].clientY; startX = event.touches[0].clientX; pulling = false; dy = 0;
        }, { passive: true });

        pager.addEventListener("touchmove", event => {
            if (!page) return;
            const y = event.touches[0].clientY - startY, x = event.touches[0].clientX - startX;
            if (!pulling) {
                if (y > 8 && Math.abs(y) > Math.abs(x) * 1.4 && page.scrollTop <= 0) pulling = true;
                else if (Math.abs(x) > 8) { page = null; return; }
            }
            if (!pulling) return;
            dy = Math.pow(Math.max(y, 0), .82);
            page.style.setProperty("--pull", `${dy}px`);
            page.classList.add("pulling");
            page.classList.toggle("armed", dy > threshold);
            if (dy > threshold && !page.dataset.armed) { page.dataset.armed = "1"; haptic(12); }
            if (dy <= threshold) delete page.dataset.armed;
        }, { passive: true });

        pager.addEventListener("touchend", async () => {
            if (!page || !pulling) { page = null; return; }
            const target = page; page = null; delete target.dataset.armed;
            target.classList.remove("pulling", "armed");
            if (dy > threshold) {
                busy = true;
                target.classList.add("refreshing");
                target.style.setProperty("--pull", "64px");
                const index = [...pager.children].indexOf(target);
                const started = performance.now();
                try { await state.dotnet.invokeMethodAsync("OnRefresh", index); } catch { /* shown by app */ }
                const wait = Math.max(0, 700 - (performance.now() - started));
                setTimeout(() => {
                    target.classList.remove("refreshing");
                    target.style.setProperty("--pull", "0px");
                    busy = false;
                    haptic(8);
                }, wait);
            } else {
                target.style.setProperty("--pull", "0px");
            }
        });
    }

    function scrollToPage(pager, index, smooth) {
        if (!pager) return;
        pager.scrollTo({ left: index * pager.clientWidth, behavior: smooth && !reducedMotion ? "smooth" : "instant" });
    }

    function detachPager(pager) { if (pager) pagers.delete(pager); }

    // ---------------------------------------------------------------- Platform helpers
    function env() {
        const ua = navigator.userAgent;
        const ios = /iPhone|iPad|iPod/.test(ua) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
        const standalone = navigator.standalone === true || matchMedia("(display-mode: standalone)").matches;
        return { ios, standalone, canInstall: !!deferredInstall };
    }

    async function install() {
        if (!deferredInstall) return false;
        deferredInstall.prompt();
        const choice = await deferredInstall.userChoice;
        deferredInstall = null;
        return choice.outcome === "accepted";
    }

    function geolocate() {
        return new Promise((resolve, reject) => {
            if (!navigator.geolocation) return reject(new Error("unsupported"));
            navigator.geolocation.getCurrentPosition(
                pos => resolve({ latitude: pos.coords.latitude, longitude: pos.coords.longitude }),
                err => reject(new Error(err.code === 1 ? "denied" : "unavailable")),
                { enableHighAccuracy: false, timeout: 12000, maximumAge: 600000 });
        });
    }

    async function share(title, text, url) {
        if (navigator.share) {
            try {
                await navigator.share({ title, text, url });
                return "shared";
            } catch (error) {
                if (error?.name === "AbortError") return "cancelled";
            }
        }
        await navigator.clipboard.writeText(url);
        return "copied";
    }

    function focus(el) { setTimeout(() => el?.focus({ preventScroll: true }), 60); }

    window.wattWeather = { sky, attachPager, detachPager, scrollToPage, env, install, geolocate, share, haptic, focus };

    // ---------------------------------------------------------------- Service worker
    if ("serviceWorker" in navigator && location.hostname !== "localhost") {
        window.addEventListener("load", () => navigator.serviceWorker.register("service-worker.js").catch(() => { }));
    }
})();
