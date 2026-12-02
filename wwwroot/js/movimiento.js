function observarMovimiento(principal, signal) {
    if (!("IntersectionObserver" in window)) return;
    const observador = new IntersectionObserver(entradas => {
        for (const entrada of entradas) {
            if (!entrada.isIntersecting) continue;
            observador.unobserve(entrada.target);
            const elemento = entrada.target;
            if (document.documentElement.dataset.movimiento !== "completo") continue;
            const tarjetas = elemento.dataset.revelar === "tarjetas";
            const objetivos = tarjetas ? [...elemento.children].filter(hijo => !hijo.hidden).slice(0, 4) : [elemento];
            objetivos.forEach((objetivo, indice) => {
                objetivo.animate(
                    [{ opacity: .15, transform: "translateY(36px)" }, { opacity: 1, transform: "none" }],
                    { duration: tarjetas ? 740 : 650, delay: [0, 65, 120, 165][indice], fill: "backwards", easing: "cubic-bezier(.22,1,.36,1)" }
                );
            });
        }
    }, { rootMargin: "0px 0px -6% 0px" });
    for (const elemento of principal.querySelectorAll("[data-revelar]")) {
        if (elemento.getBoundingClientRect().top >= innerHeight) observador.observe(elemento);
    }
    signal.addEventListener("abort", () => observador.disconnect(), { once: true });
}
