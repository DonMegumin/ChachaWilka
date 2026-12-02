const movimientoReducido = matchMedia("(prefers-reduced-motion: reduce)");

if ("IntersectionObserver" in window && !movimientoReducido.matches) {
    const revelar = new IntersectionObserver((entradas, observador) => {
        for (const entrada of entradas) {
            if (!entrada.isIntersecting) continue;
            observador.unobserve(entrada.target);
            if (movimientoReducido.matches) continue;
            entrada.target.animate(
                [{ opacity: .45, transform: "translateY(20px)" }, { opacity: 1, transform: "none" }],
                { duration: 540, easing: "cubic-bezier(.22,1,.36,1)" }
            );
        }
    }, { threshold: .16 });

    for (const elemento of document.querySelectorAll("[data-revelar]")) {
        if (elemento.getBoundingClientRect().top >= innerHeight) revelar.observe(elemento);
    }
}
