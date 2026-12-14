// Solo animaciones de entrada; la navegación y los datos permanecen en Blazor.
export function observar(root) {
    const preference = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (preference.matches || !('IntersectionObserver' in window)) {
        return { dispose() {} };
    }

    const observed = new Set();
    const observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (entry.isIntersecting) {
                entry.target.classList.add('is-visible');
                observer.unobserve(entry.target);
            }
        }
    }, { threshold: 0.08 });

    function scan() {
        for (const section of root.querySelectorAll('.reveal')) {
            if (observed.has(section)) continue;
            observed.add(section);
            // Nunca ocultar algo que ya está visible: también evita saltos al cargar fotos.
            if (section.getBoundingClientRect().top < window.innerHeight) {
                section.classList.add('is-visible');
            } else {
                section.classList.add('reveal-ready');
                observer.observe(section);
            }
        }
    }

    const mutations = new MutationObserver(scan);
    mutations.observe(root, { childList: true, subtree: true });
    scan();
    return { dispose() { mutations.disconnect(); observer.disconnect(); observed.clear(); } };
}

