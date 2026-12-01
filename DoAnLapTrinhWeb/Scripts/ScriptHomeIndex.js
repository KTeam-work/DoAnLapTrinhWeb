(function () {
    const carousel = document.getElementById('mainCarousel');
    if (!carousel) return;

    const slides = Array.from(carousel.querySelectorAll('[data-hero-slide]'));
    if (slides.length < 2) return;

    const slideContent = carousel.querySelector('.hero-slides');
    const dots = Array.from(carousel.querySelectorAll('[data-hero-index]'));
    const controls = carousel.querySelector('.hero-controls');
    const playback = carousel.querySelector('[data-hero-playback]');
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    const interval = 3000;
    let activeIndex = 0;
    let timer;
    let autoplay = !reducedMotion.matches;

    function showSlide(index) {
        const destination = (index + slides.length) % slides.length;
        if (destination === activeIndex) return;

        slides[activeIndex].classList.remove('is-active');
        slides[activeIndex].setAttribute('aria-hidden', 'true');
        slides[activeIndex].setAttribute('inert', '');
        dots[activeIndex].removeAttribute('aria-current');

        activeIndex = destination;
        slides[activeIndex].classList.add('is-active');
        slides[activeIndex].removeAttribute('aria-hidden');
        slides[activeIndex].removeAttribute('inert');
        dots[activeIndex].setAttribute('aria-current', 'true');
    }

    function schedule() {
        window.clearTimeout(timer);

        if (!autoplay || slideContent.contains(document.activeElement) || document.hidden) {
            return;
        }

        timer = window.setTimeout(() => {
            showSlide(activeIndex + 1);
            schedule();
        }, interval);
    }

    function updatePlayback() {
        playback.hidden = reducedMotion.matches;
        carousel.classList.toggle('is-motion-paused', !autoplay);
        playback.setAttribute('aria-label', autoplay ? 'Tạm dừng chuyển động và chuyển slide' : 'Bật chuyển động và chuyển slide');
        playback.firstElementChild.className = autoplay ? 'bi bi-pause-fill' : 'bi bi-play-fill';
        schedule();
    }

    carousel.querySelectorAll('[data-hero-step]').forEach((button) => {
        button.addEventListener('click', () => {
            showSlide(activeIndex + Number(button.dataset.heroStep));
            schedule();
        });
    });

    dots.forEach((button, index) => {
        button.addEventListener('click', () => {
            showSlide(index);
            schedule();
        });
    });

    playback.addEventListener('click', () => {
        autoplay = !autoplay;
        updatePlayback();
    });

    slideContent.addEventListener('focusin', schedule);
    slideContent.addEventListener('focusout', () => window.setTimeout(schedule, 0));
    document.addEventListener('visibilitychange', schedule);

    if (reducedMotion.addEventListener) {
        reducedMotion.addEventListener('change', () => {
            if (reducedMotion.matches) autoplay = false;
            updatePlayback();
        });
    }

    controls.hidden = false;
    updatePlayback();
}());
