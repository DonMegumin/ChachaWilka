(() => {
    const raiz = document.documentElement;
    const oscuroSistema = matchMedia("(prefers-color-scheme: dark)");
    const reducirSistema = matchMedia("(prefers-reduced-motion: reduce)");
    const opciones = {
        tema: ["claro", "oscuro", "sistema"],
        movimiento: ["completo", "reducido", "sistema"]
    };
    const preferencias = Object.fromEntries(Object.entries(opciones).map(([tipo, valores]) => {
        try {
            const guardada = localStorage.getItem("chachawillka-" + tipo);
            if (valores.includes(guardada)) return [tipo, guardada];
        } catch { }
        return [tipo, "sistema"];
    }));

    function aplicar() {
        raiz.dataset.tema = preferencias.tema === "sistema" ? (oscuroSistema.matches ? "oscuro" : "claro") : preferencias.tema;
        raiz.dataset.movimiento = preferencias.movimiento === "sistema" ? (reducirSistema.matches ? "reducido" : "completo") : preferencias.movimiento;
    }
    aplicar();
    oscuroSistema.addEventListener("change", aplicar);
    reducirSistema.addEventListener("change", aplicar);

    document.addEventListener("DOMContentLoaded", () => {
        const control = document.querySelector("[data-apariencia]");
        const disparador = control.querySelector("summary");
        for (const radio of control.querySelectorAll("input")) radio.checked = preferencias[radio.name] === radio.value;
        control.hidden = false;

        let transicionTema;
        document.addEventListener("navegacion:inicio", () => transicionTema?.skipTransition());
        control.addEventListener("change", evento => {
            const { name, value } = evento.target;
            if (!opciones[name]?.includes(value)) return;
            preferencias[name] = value;
            try { localStorage.setItem("chachawillka-" + name, value); } catch { }
            const nuevoTema = value === "sistema" ? (oscuroSistema.matches ? "oscuro" : "claro") : value;
            if (name !== "tema" || nuevoTema === raiz.dataset.tema) {
                aplicar();
                return;
            }
            transicionTema?.skipTransition();
            if (!document.startViewTransition || raiz.dataset.movimiento === "reducido") {
                aplicar();
                return;
            }
            const { x, y, width, height } = disparador.getBoundingClientRect();
            raiz.style.setProperty("--tema-x", x + width / 2 + "px");
            raiz.style.setProperty("--tema-y", y + height / 2 + "px");
            raiz.dataset.transicion = "tema";
            const transicion = document.startViewTransition(aplicar);
            transicionTema = transicion;
            const limpiar = () => {
                if (transicionTema !== transicion) return;
                transicionTema = null;
                if (raiz.dataset.transicion === "tema") delete raiz.dataset.transicion;
            };
            transicion.finished.then(limpiar, limpiar);
        });
        document.addEventListener("click", evento => {
            if (control.open && !control.contains(evento.target)) control.open = false;
        });
        control.addEventListener("keydown", evento => {
            if (evento.key === "Escape" && control.open) {
                control.open = false;
                disparador.focus();
            }
        });
    });
})();
