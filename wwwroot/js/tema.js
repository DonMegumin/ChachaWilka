(() => {
    const raiz = document.documentElement;
    const oscuroSistema = matchMedia("(prefers-color-scheme: dark)");
    const reducirSistema = matchMedia("(prefers-reduced-motion: reduce)");

    function leerPreferencia(clave, opciones) {
        try {
            const valor = localStorage.getItem("chachawillka-" + clave);
            if (opciones.includes(valor)) return valor;
        } catch { }
        return "sistema";
    }

    function guardarPreferencia(clave, valor) {
        try { localStorage.setItem("chachawillka-" + clave, valor); } catch { }
    }

    let tema = leerPreferencia("tema", ["claro", "oscuro"]);
    let movimiento = leerPreferencia("movimiento", ["completo", "reducido"]);
    const temaActivo = () => tema === "sistema" ? (oscuroSistema.matches ? "oscuro" : "claro") : tema;

    function aplicarMovimiento() {
        raiz.dataset.movimiento = movimiento === "sistema"
            ? (reducirSistema.matches ? "reducido" : "completo")
            : movimiento;
    }

    raiz.dataset.tema = temaActivo();
    aplicarMovimiento();
    reducirSistema.addEventListener("change", aplicarMovimiento);

    document.addEventListener("DOMContentLoaded", () => {
        const boton = document.querySelector("[data-cambiar-tema]");
        const selector = document.querySelector("[data-ajuste-movimiento]");
        const preferencias = selector.closest("label");
        let cambio;
        let limpiezaFundido;

        function aplicarTema() {
            const oscuro = temaActivo() === "oscuro";
            raiz.dataset.tema = oscuro ? "oscuro" : "claro";
            boton.setAttribute("aria-pressed", String(oscuro));
            boton.title = oscuro ? "Cambiar a tema claro" : "Cambiar a tema oscuro";
        }

        aplicarTema();
        boton.hidden = false;
        selector.value = movimiento;
        preferencias.hidden = false;
        oscuroSistema.addEventListener("change", aplicarTema);
        selector.addEventListener("change", () => {
            movimiento = selector.value;
            guardarPreferencia("movimiento", movimiento);
            aplicarMovimiento();
        });
        document.addEventListener("navegacion:inicio", () => cambio?.skipTransition());
        boton.addEventListener("pointerdown", () => cambio?.skipTransition());

        boton.addEventListener("click", () => {
            tema = temaActivo() === "oscuro" ? "claro" : "oscuro";
            guardarPreferencia("tema", tema);
            cambio?.skipTransition();

            if (typeof document.startViewTransition !== "function") {
                clearTimeout(limpiezaFundido);
                raiz.dataset.transicion = "tema-fundido";
                // Registra la transición con la paleta actual antes de sustituirla.
                getComputedStyle(document.body).backgroundColor;
                aplicarTema();
                limpiezaFundido = setTimeout(() => delete raiz.dataset.transicion, 320);
                return;
            }

            const { x, y, width, height } = boton.querySelector(".tema-orbe").getBoundingClientRect();
            raiz.style.setProperty("--tema-x", x + width / 2 + "px");
            raiz.style.setProperty("--tema-y", y + height / 2 + "px");
            raiz.dataset.transicion = raiz.dataset.movimiento === "reducido" ? "tema-suave" : "tema";
            const actual = document.startViewTransition(aplicarTema);
            cambio = actual;

            const limpiar = () => {
                if (cambio !== actual) return;
                cambio = null;
                delete raiz.dataset.transicion;
                raiz.style.removeProperty("--tema-x");
                raiz.style.removeProperty("--tema-y");
            };
            actual.finished.then(limpiar, limpiar);
        });
    });
})();
