(function () {
    if (!('IntersectionObserver' in window) ||
        !window.matchMedia('(prefers-reduced-motion: no-preference)').matches) {
        return;
    }

    const observer = new IntersectionObserver((entries) => {
        let visibleIndex = 0;

        entries.forEach((entry) => {
            if (!entry.isIntersecting) return;

            entry.target.style.setProperty('--reveal-delay', `${Math.min(visibleIndex, 4) * 45}ms`);
            entry.target.classList.add('store-reveal-enter');
            observer.unobserve(entry.target);
            visibleIndex += 1;
        });
    }, { threshold: 0.08 });

    document.querySelectorAll('[data-reveal], .store-home .ocha-reveal').forEach((element) => {
        observer.observe(element);
    });
}());
