/* =========================================
   GLOBAL CART UTILITIES (Used across views)
   ========================================= */
function updateCartUI() {
    let cart = [];
    try {
        cart = JSON.parse(localStorage.getItem("canteenX_cart")) || [];
    } catch {
        cart = [];
    }

    const totalItems = cart.reduce((sum, item) => sum + (Number(item.quantity) || 0), 0);
    const floatingCart = document.getElementById("floatingCartContainer");
    const cartCountEl = document.getElementById("cartCount");
    const navCartCountEl = document.getElementById("navCartCount");

    if (cartCountEl) {
        cartCountEl.textContent = totalItems;
    }

    if (navCartCountEl) {
        navCartCountEl.textContent = totalItems > 99 ? "99+" : totalItems;
        navCartCountEl.style.display = totalItems > 0 ? "inline-flex" : "none";
    }

    if (floatingCart) {
        floatingCart.style.display = totalItems > 0 ? "flex" : "none";
    }
}

function addToCart(btn) {
    if (!btn) return;

    const id = btn.getAttribute("data-id");
    if (!id) return;

    const name = btn.getAttribute("data-name") || "Item";
    const parsedPrice = parseFloat(btn.getAttribute("data-price"));
    const price = Number.isFinite(parsedPrice) ? parsedPrice : 0;
    const canteen = btn.getAttribute("data-canteen") || "";

    let cart = [];
    try {
        cart = JSON.parse(localStorage.getItem("canteenX_cart")) || [];
    } catch {
        cart = [];
    }

    const existingItem = cart.find(item => item.id === id);
    if (existingItem) {
        existingItem.quantity += 1;
    } else {
        cart.push({ id: id, name: name, price: price, canteen: canteen, quantity: 1 });
    }

    localStorage.setItem("canteenX_cart", JSON.stringify(cart));
    updateCartUI();
}

/* =========================================
   GLOBAL TOP-RIGHT TOAST (SweetAlert2)
   ========================================= */
function showToast(icon, title, text = '') {
    if (typeof Swal === 'undefined') return;

    const Toast = Swal.mixin({
        toast: true,
        position: 'top-end',
        showConfirmButton: false,
        showCloseButton: true,
        timer: 4000,
        timerProgressBar: true,
        customClass: {
            container: 'cx-toast-container',
            popup: 'cx-toast-popup',
            title: 'cx-toast-title',
            htmlContainer: 'cx-toast-text'
        },
        didOpen: (toast) => {
            toast.addEventListener('mouseenter', Swal.stopTimer);
            toast.addEventListener('mouseleave', Swal.resumeTimer);
        }
    });

    return Toast.fire({ icon, title, text });
}

/* =========================================
   GLOBAL PAGE LOADER
   ========================================= */
window.addEventListener("load", function () {
    const loader = document.getElementById("canteenx-loader");
    if (loader) {
        loader.style.display = "none";
        loader.classList.add("hidden");
    }
});

/* =========================================
   DOM READY INITIALIZATIONS
   ========================================= */
document.addEventListener("DOMContentLoaded", function () {
    'use strict';

    // Sync cart badge immediately on load & across browser tabs
    updateCartUI();
    window.addEventListener("storage", function (e) {
        if (e.key === "canteenX_cart") {
            updateCartUI();
        }
    });

    /* =========================================
       1. NAVBAR, SCROLL, BACK-TO-TOP & MOBILE DRAWER
       ========================================= */
    const header = document.getElementById("siteHeader");
    const bttBtn = document.getElementById("backToTopBtn");
    const toggleBtn = document.getElementById("mobileMenuToggle");
    const closeBtn = document.getElementById("mobileMenuClose");
    const mobileMenu = document.getElementById("mobileMenu");
    const mobileBackdrop = document.getElementById("mobileBackdrop");

    function handleScroll() {
        const y = window.scrollY;
        if (header) header.classList.toggle("is-scrolled", y > 10);
        if (bttBtn) bttBtn.classList.toggle("visible", y > 250);
    }

    window.addEventListener("scroll", handleScroll, { passive: true });
    handleScroll();

    if (bttBtn) {
        bttBtn.addEventListener("click", function () {
            window.scrollTo({ top: 0, behavior: "smooth" });
        });
    }

    function openMobileMenu() {
        if (!mobileMenu || !mobileBackdrop) return;
        mobileMenu.classList.add("open");
        mobileBackdrop.classList.add("open");
        document.body.style.overflow = "hidden";
        if (toggleBtn) toggleBtn.setAttribute("aria-expanded", "true");
    }

    function closeMobileMenu() {
        if (!mobileMenu || !mobileBackdrop) return;
        mobileMenu.classList.remove("open");
        mobileBackdrop.classList.remove("open");
        document.body.style.overflow = "";
        if (toggleBtn) toggleBtn.setAttribute("aria-expanded", "false");
    }

    if (toggleBtn) toggleBtn.addEventListener("click", openMobileMenu);
    if (closeBtn) closeBtn.addEventListener("click", closeMobileMenu);
    if (mobileBackdrop) mobileBackdrop.addEventListener("click", closeMobileMenu);

    window.addEventListener("resize", function () {
        if (window.innerWidth >= 992 && mobileMenu && mobileMenu.classList.contains("open")) {
            closeMobileMenu();
        }
    });

    /* =========================================
       2. OFFERS SECTION ACTIVE HIGHLIGHT
       ========================================= */
    const offersSection = document.getElementById("offers");
    const homeLinks = document.querySelectorAll(".nav-home-link");
    const offersLinks = document.querySelectorAll(".nav-offers-link");

    function setOffersActive(isOffersActive) {
        homeLinks.forEach(link => link.classList.toggle("active", !isOffersActive));
        offersLinks.forEach(link => link.classList.toggle("active", isOffersActive));
    }

    if (offersSection) {
        offersLinks.forEach(link => {
            link.addEventListener("click", function () {
                closeMobileMenu();
                setOffersActive(true);
            });
        });

        if (window.location.hash === "#offers") {
            setOffersActive(true);
        }

        const offersObserver = new IntersectionObserver(
            (entries) => {
                entries.forEach(entry => {
                    setOffersActive(entry.isIntersecting);
                });
            },
            { rootMargin: "-30% 0px -50% 0px", threshold: 0.05 }
        );

        offersObserver.observe(offersSection);
    }

    /* =========================================
       3. OFFERS: ONE-CLICK PROMO CODE COPY
       ========================================= */
    document.querySelectorAll('.cx-copy-code').forEach(function (btn) {
        btn.addEventListener('click', async function () {
            const code = this.getAttribute('data-code');
            if (!code) return;

            try {
                if (navigator.clipboard && window.isSecureContext) {
                    await navigator.clipboard.writeText(code);
                } else {
                    const tempInput = document.createElement('input');
                    tempInput.value = code;
                    document.body.appendChild(tempInput);
                    tempInput.select();
                    document.execCommand('copy');
                    tempInput.remove();
                }

                const originalHtml = this.innerHTML;
                this.classList.add('is-copied');

                if (this.classList.contains('cx-banner-code-btn')) {
                    this.innerHTML = `<span class="code-label">${code}</span><span class="copy-tag"><i class="fas fa-check"></i> Copied</span>`;
                } else {
                    this.innerHTML = '<i class="fas fa-check"></i> <span>Copied</span>';
                }

                showToast('success', 'Promo Code Copied', `Use ${code} at checkout.`);

                setTimeout(() => {
                    this.classList.remove('is-copied');
                    this.innerHTML = originalHtml;
                }, 1800);
            } catch {
                showToast('error', 'Copy Failed', 'Please copy the code manually.');
            }
        });
    });

    /* =========================================
       4. VENDOR INITIALIZATIONS (AOS, Swiper, Magnific)
       ========================================= */
    if (typeof AOS !== 'undefined') {
        AOS.init({
            duration: 680,
            once: true,
            offset: 55
        });
    }

    if (typeof Swiper !== 'undefined' && document.querySelector('.tesSwiper')) {
        new Swiper('.tesSwiper', {
            slidesPerView: 1,
            spaceBetween: 22,
            loop: true,
            autoplay: { delay: 4000, disableOnInteraction: false },
            pagination: { el: '.swiper-pagination', clickable: true },
            breakpoints: {
                640: { slidesPerView: 2 },
                1024: { slidesPerView: 3 }
            }
        });
    }

    if (typeof jQuery !== 'undefined' && $('.magnific_popup').length) {
        $('.magnific_popup').magnificPopup({
            disableOn: 700,
            type: 'iframe',
            mainClass: 'mfp-fade',
            removalDelay: 160,
            preloader: false,
            fixedContentPos: false
        });
    }

    /* =========================================
       5. MENU FILTERING
       ========================================= */
    function filterMenu(cat) {
        document.querySelectorAll('.filtbtn').forEach(b => b.classList.toggle('active', b.getAttribute('data-f') === cat));
        document.querySelectorAll('.catcard').forEach(c => c.classList.toggle('active', c.getAttribute('data-filter') === cat));

        document.querySelectorAll('.mwrap').forEach(function (w) {
            var c = w.getAttribute('data-c');
            if (cat === 'all' || c === cat) {
                w.classList.remove('gone');
                w.style.opacity = '0';
                w.style.transform = 'translateY(16px)';
                setTimeout(function () {
                    w.style.transition = 'opacity .38s, transform .38s';
                    w.style.opacity = '1';
                    w.style.transform = 'translateY(0)';
                }, 60);
            } else {
                w.classList.add('gone');
            }
        });
    }

    document.querySelectorAll('.filtbtn').forEach(btn => {
        btn.addEventListener('click', function () { filterMenu(this.getAttribute('data-f')); });
    });

    document.querySelectorAll('.catcard').forEach(card => {
        card.addEventListener('click', function () {
            var f = this.getAttribute('data-filter');
            const menuSec = document.getElementById('menu');
            if (menuSec) {
                window.scrollTo({ top: menuSec.offsetTop - 80, behavior: 'smooth' });
                setTimeout(() => filterMenu(f), 480);
            }
        });
    });

    /* =========================================
       6. MENU POPUP (QUICK VIEW)
       ========================================= */
    const menuPop = document.getElementById('menuPop');
    let mpQty = 1;

    function openMenuPop(card) {
        if (!menuPop) return;

        document.getElementById('mpImg').src = card.getAttribute('data-img') || '';
        document.getElementById('mpCat').textContent = card.getAttribute('data-cat') || '';
        document.getElementById('mpTitle').textContent = card.getAttribute('data-title') || '';
        document.getElementById('mpDesc').textContent = card.getAttribute('data-desc') || '';

        let rating = parseFloat(card.getAttribute('data-rating') || 0);
        let reviews = card.getAttribute('data-reviews') || '0';
        let full = Math.round(rating), empty = 5 - full;

        const mpStars = document.getElementById('mpStars');
        if (mpStars) {
            mpStars.innerHTML = '<i class="fas fa-star"></i>'.repeat(full) + '☆'.repeat(empty) +
                ' <span style="color:#bbb;font-size:.78rem;">' + rating + ' (' + reviews + ' reviews)</span>';
        }

        let price = card.getAttribute('data-price') || '';
        let old = card.getAttribute('data-old') || '';
        const mpPrice = document.getElementById('mpPrice');
        if (mpPrice) {
            mpPrice.innerHTML = price + (old ? '<small style="color:#ccc;text-decoration:line-through;margin-left:8px;font-size:1rem;">' + old + '</small>' : '');
        }

        const mpMeta = document.getElementById('mpMeta');
        if (mpMeta) {
            mpMeta.innerHTML =
                '<div class="mpm"><div class="mpmv">' + (card.getAttribute('data-cal') || '') + ' kcal</div><div class="mpml">Calories</div></div>' +
                '<div class="mpm"><div class="mpmv">' + (card.getAttribute('data-time') || '') + ' min</div><div class="mpml">Prep Time</div></div>' +
                '<div class="mpm"><div class="mpmv">' + rating + '/5</div><div class="mpml">Rating</div></div>';
        }

        const mpTags = document.getElementById('mpTags');
        if (mpTags) {
            let tags = card.getAttribute('data-tags') || '';
            mpTags.innerHTML = tags.split(',').filter(Boolean).map(t => '<span class="mptag">' + t.trim() + '</span>').join('');
        }

        mpQty = 1;
        const mpQnum = document.getElementById('mpQnum');
        const mpAddCart = document.getElementById('mpAddCart');
        if (mpQnum) mpQnum.textContent = 1;
        if (mpAddCart) {
            mpAddCart.innerHTML = '<i class="fas fa-shopping-cart"></i> Add to Cart';
            mpAddCart.style.background = '';
        }

        menuPop.classList.add('open');
        document.body.style.overflow = 'hidden';
    }

    function closeMenuPop() {
        if (menuPop) {
            menuPop.classList.remove('open');
            document.body.style.overflow = '';
        }
    }

    document.querySelectorAll('.mcard').forEach(card => {
        card.addEventListener('click', function () { openMenuPop(this); });
    });

    document.querySelectorAll('.madd').forEach(btn => {
        btn.addEventListener('click', function (e) {
            e.stopPropagation();
            openMenuPop(this.closest('.mcard'));
        });
    });

    document.querySelectorAll('.mhrt').forEach(btn => {
        btn.addEventListener('click', function (e) {
            e.stopPropagation();
            var ico = this.querySelector('i');
            if (ico) {
                ico.classList.toggle('far');
                ico.classList.toggle('fas');
                this.style.color = ico.classList.contains('fas') ? 'var(--primary)' : '#ccc';
            }
        });
    });

    const mpClose = document.getElementById('mpClose');
    if (mpClose) mpClose.addEventListener('click', closeMenuPop);

    if (menuPop) {
        menuPop.addEventListener('click', function (e) { if (e.target === this) closeMenuPop(); });
    }

    const mpPlus = document.getElementById('mpPlus');
    const mpMinus = document.getElementById('mpMinus');
    const mpQnum = document.getElementById('mpQnum');

    if (mpPlus && mpQnum) {
        mpPlus.addEventListener('click', () => { mpQnum.textContent = ++mpQty; });
    }
    if (mpMinus && mpQnum) {
        mpMinus.addEventListener('click', () => { if (mpQty > 1) mpQnum.textContent = --mpQty; });
    }

    const mpAddCartBtn = document.getElementById('mpAddCart');
    const cartCountEl = document.getElementById('cartCount');
    if (mpAddCartBtn && cartCountEl) {
        mpAddCartBtn.addEventListener('click', function () {
            var cnt = parseInt(cartCountEl.textContent || 0) + mpQty;
            cartCountEl.textContent = cnt;
            this.innerHTML = '<i class="fas fa-check"></i> Added to Cart!';
            this.style.background = 'linear-gradient(135deg,var(--green),#1a4a35)';
            setTimeout(() => {
                closeMenuPop();
                this.innerHTML = '<i class="fas fa-shopping-cart"></i> Add to Cart';
                this.style.background = '';
            }, 1000);
        });
    }

    /* =========================================
       7. BUTTON LOADERS (Reservation & Contact)
       ========================================= */
    const resBtn = document.getElementById('resBtn');
    if (resBtn) {
        resBtn.addEventListener('click', function () {
            var btn = this;
            btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Booking...';
            btn.disabled = true;
            setTimeout(function () {
                btn.innerHTML = '<i class="fas fa-calendar-check"></i> Confirm Reservation';
                btn.disabled = false;
                var ok = document.getElementById('resOk');
                if (ok) {
                    ok.style.display = 'block';
                    ok.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }
            }, 1500);
        });
    }

    const ctcBtn = document.getElementById('ctcBtn');
    if (ctcBtn) {
        ctcBtn.addEventListener('click', function () {
            var btn = this;
            btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Sending...';
            btn.disabled = true;
            setTimeout(function () {
                btn.innerHTML = '<i class="fas fa-paper-plane"></i> Send Message';
                btn.disabled = false;
                var ok = document.getElementById('ctcOk');
                if (ok) {
                    ok.style.display = 'block';
                    ok.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }
            }, 1500);
        });
    }

    /* =========================================
       8. GALLERY POPUP
       ========================================= */
    const galPop = document.getElementById('galPop');
    let galData = [];
    let galIdx = 0;

    document.querySelectorAll('.gitem').forEach(function (item) {
        galData.push({
            img: item.getAttribute('data-gimg'),
            title: item.getAttribute('data-gtitle'),
            desc: item.getAttribute('data-gdesc')
        });
        item.addEventListener('click', function () {
            openGal(parseInt(this.getAttribute('data-gi')));
        });
    });

    function openGal(i) {
        if (!galPop || galData.length === 0) return;
        galIdx = i;
        var g = galData[i];
        document.getElementById('gpImg').setAttribute('src', g.img);
        document.getElementById('gpTitle').textContent = g.title;
        document.getElementById('gpDesc').innerHTML = g.desc;
        galPop.classList.add('open');
        document.body.style.overflow = 'hidden';
    }

    function closeGal() {
        if (galPop) {
            galPop.classList.remove('open');
            document.body.style.overflow = '';
        }
    }

    const gpClose = document.getElementById('gpClose');
    const gpPrev = document.getElementById('gpPrev');
    const gpNext = document.getElementById('gpNext');

    if (gpClose) gpClose.addEventListener('click', closeGal);
    if (galPop) galPop.addEventListener('click', function (e) { if (e.target === this) closeGal(); });

    if (gpPrev) {
        gpPrev.addEventListener('click', () => openGal((galIdx - 1 + galData.length) % galData.length));
    }
    if (gpNext) {
        gpNext.addEventListener('click', () => openGal((galIdx + 1) % galData.length));
    }

    /* =========================================
       9. UNIFIED ESCAPE KEY HANDLER
       ========================================= */
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            if (mobileMenu && mobileMenu.classList.contains('open')) {
                closeMobileMenu();
            }
            closeMenuPop();
            closeGal();
            if (typeof jQuery !== 'undefined' && typeof $.magnificPopup !== 'undefined') {
                $.magnificPopup.close();
            }
        }
    });

    /* =========================================
       10. COUNTDOWN TIMER
       ========================================= */
    const cdH = document.getElementById('cdH');
    const cdM = document.getElementById('cdM');
    const cdS = document.getElementById('cdS');

    if (cdH && cdM && cdS) {
        let cH = 8, cM = 45, cS = 30;
        setInterval(function () {
            cS--;
            if (cS < 0) { cS = 59; cM--; }
            if (cM < 0) { cM = 59; cH--; }
            if (cH < 0) { cH = 8; cM = 45; cS = 30; }

            cdH.textContent = String(cH).padStart(2, '0');
            cdM.textContent = String(cM).padStart(2, '0');
            cdS.textContent = String(cS).padStart(2, '0');
        }, 1000);
    }

    /* =========================================
       11. NUMBER COUNTER ANIMATION
       ========================================= */
    let numAnimated = false;
    window.addEventListener('scroll', function () {
        const hero = document.getElementById('hero');
        if (!numAnimated && hero && window.scrollY > hero.offsetHeight - 300) {
            numAnimated = true;
            document.querySelectorAll('.snum').forEach(function (el) {
                let txt = el.textContent;
                let num = parseInt(txt);
                let suf = txt.replace(/[0-9]/g, '');
                if (isNaN(num)) return;

                let start = 0;
                let step = Math.ceil(num / 55);
                let iv = setInterval(function () {
                    start += step;
                    if (start >= num) {
                        start = num;
                        clearInterval(iv);
                    }
                    el.textContent = start + suf;
                }, 1400 / 55);
            });
        }
    }, { passive: true });
});