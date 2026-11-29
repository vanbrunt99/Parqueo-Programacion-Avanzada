(() => {
    const root = document.querySelector("#graficas");
    if (!root) return;

    const initial = JSON.parse(root.dataset.inicial || "[]");
    const colors = {
        total: "#2357d5",
        tipoPrimario: "#16976d",
        tipoSecundario: "#a044b5",
        otros: "#d48616"
    };
    const width = 760;
    const height = 250;
    const margin = { top: 18, right: 18, bottom: 42, left: 48 };
    const plotWidth = width - margin.left - margin.right;
    const plotHeight = height - margin.top - margin.bottom;
    const ns = "http://www.w3.org/2000/svg";

    function element(name, attrs = {}) {
        const node = document.createElementNS(ns, name);
        Object.entries(attrs).forEach(([key, value]) => node.setAttribute(key, String(value)));
        return node;
    }

    function renderChart(svg, rows, key, title, color) {
        svg.replaceChildren();
        svg.setAttribute("viewBox", `0 0 ${width} ${height}`);
        const values = rows.map(row => Number(row[key] || 0));
        const max = Math.max(1, ...values);
        const step = max <= 4 ? 1 : Math.ceil(max / 4);
        const upper = Math.max(step, Math.ceil(max / step) * step);
        const y = value => margin.top + plotHeight - (value / upper) * plotHeight;
        const x = hour => margin.left + (hour / 23) * plotWidth;

        const titleNode = element("title");
        titleNode.textContent = title;
        svg.append(titleNode);
        const description = element("desc");
        description.textContent = "Eje horizontal: horas de 00 a 23. Eje vertical: cantidad de vehículos.";
        svg.append(description);

        for (let value = 0; value <= upper; value += step) {
            const lineY = y(value);
            svg.append(element("line", { x1: margin.left, y1: lineY, x2: width - margin.right, y2: lineY, class: "chart-grid-line" }));
            const label = element("text", { x: margin.left - 10, y: lineY + 4, "text-anchor": "end", class: "chart-axis-label" });
            label.textContent = value;
            svg.append(label);
        }

        [0, 6, 12, 18, 23].forEach(hour => {
            const label = element("text", { x: x(hour), y: height - 13, "text-anchor": "middle", class: "chart-axis-label" });
            label.textContent = String(hour).padStart(2, "0");
            svg.append(label);
        });

        const points = values.map((value, hour) => `${x(hour)},${y(value)}`).join(" ");
        svg.append(element("polyline", {
            points,
            fill: "none",
            stroke: color,
            "stroke-width": 3,
            "stroke-linecap": "round",
            "stroke-linejoin": "round"
        }));
        svg.append(element("circle", { cx: x(23), cy: y(values.at(-1) || 0), r: 4, fill: color }));
        return values.reduce((sum, value) => sum + value, 0);
    }

    function draw(rows) {
        const labels = {
            total: "Total de vehículos",
            tipoPrimario: root.dataset.tipoPrimario,
            tipoSecundario: root.dataset.tipoSecundario,
            otros: "Otros tipos"
        };
        for (const svg of root.querySelectorAll("[data-serie]")) {
            const key = svg.dataset.serie;
            const total = renderChart(svg, rows, key, labels[key], colors[key]);
            if (key === "total") root.querySelector("[data-total]").textContent = total;
            else {
                const shortKey = key === "tipoPrimario" ? "primario" : key === "tipoSecundario" ? "secundario" : "otros";
                root.querySelector(`[data-total-tipo='${shortKey}']`).textContent = total;
            }
        }
    }

    draw(initial);

    async function recargar() {
        const url = new URL(root.dataset.datosUrl, window.location.origin);
        url.searchParams.set("idParqueo", root.dataset.idParqueo);
        url.searchParams.set("fecha", root.dataset.fecha);
        url.searchParams.set("movimiento", root.dataset.movimiento);
        url.searchParams.set("tipoPrimario", root.dataset.tipoPrimario);
        url.searchParams.set("tipoSecundario", root.dataset.tipoSecundario);
        const response = await fetch(url, { headers: { Accept: "application/json" }, cache: "no-store" });
        if (!response.ok) throw new Error(`La consulta respondió ${response.status}.`);
        const result = await response.json();
        draw(result.horas || []);
        const status = document.querySelector("#estado-graficas");
        if (status) status.textContent = `Datos actualizados a las ${new Intl.DateTimeFormat("es-CR", { hour: "2-digit", minute: "2-digit", second: "2-digit" }).format(new Date())}.`;
    }

    if (root.dataset.esHoy !== "true" || !window.signalR) return;

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/graficas")
        .withAutomaticReconnect()
        .build();

    connection.on("IngresosActualizados", () => {
        recargar().catch(error => {
            const status = document.querySelector("#estado-graficas");
            if (status) status.textContent = `No se pudo actualizar el panel: ${error.message}`;
        });
    });

    async function conectar() {
        try {
            await connection.start();
        } catch {
            window.setTimeout(conectar, 5000);
        }
    }

    connection.onclose(conectar);
    conectar();
})();
