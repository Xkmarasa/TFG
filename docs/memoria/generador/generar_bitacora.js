// Genera docs/memoria/Bitacora_TFG.docx a partir de docs/memoria/bitacora.json.
// Uso (desde docs/memoria/generador):  node generar_bitacora.js
// La fuente de verdad es el JSON: para registrar un paso nuevo se añade una entrada y se regenera.

const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, HeadingLevel, AlignmentType, Table, TableRow, TableCell,
  WidthType, ShadingType, BorderStyle, LevelFormat, ImageRun, TableOfContents, PageBreak,
  Footer, Header, PageNumber,
} = require("docx");

const MEMORIA = path.resolve(__dirname, "..");
const data = JSON.parse(fs.readFileSync(path.join(MEMORIA, "bitacora.json"), "utf8"));
const p = data.proyecto;

const FONT = "Calibri";
const ACCENT = "1F4E79";
const CONTENT_WIDTH = 9026; // A4 con márgenes de 1440 DXA

const txt = (text, opts = {}) => new TextRun({ text, font: FONT, ...opts });
const para = (text, opts = {}) => new Paragraph({ children: [txt(text)], spacing: { after: 120 }, ...opts });
const label = (text) => new Paragraph({
  children: [txt(text, { bold: true, color: ACCENT })],
  spacing: { before: 160, after: 80 },
});
const bullet = (children) => new Paragraph({
  numbering: { reference: "viñetas", level: 0 },
  children: Array.isArray(children) ? children : [txt(children)],
  spacing: { after: 60 },
});

function imageSize(buf) {
  // PNG: ancho/alto en los bytes 16-23; JPEG: se recorren los marcadores SOF.
  if (buf.readUInt32BE(0) === 0x89504e47) return { w: buf.readUInt32BE(16), h: buf.readUInt32BE(20), type: "png" };
  let i = 2;
  while (i < buf.length) {
    const marker = buf.readUInt16BE(i);
    const len = buf.readUInt16BE(i + 2);
    if (marker >= 0xffc0 && marker <= 0xffc3) return { h: buf.readUInt16BE(i + 5), w: buf.readUInt16BE(i + 7), type: "jpg" };
    i += 2 + len;
  }
  throw new Error("Formato de imagen no soportado");
}

function figura(img, n) {
  const file = path.join(MEMORIA, img.ruta);
  if (!fs.existsSync(file)) return [para(`[Imagen no encontrada: ${img.ruta}]`, { children: [txt(`[Imagen no encontrada: ${img.ruta}]`, { italics: true, color: "C00000" })] })];
  const buf = fs.readFileSync(file);
  const { w, h, type } = imageSize(buf);
  const maxW = 560; // px, cabe en el ancho útil
  const scale = Math.min(1, maxW / w);
  return [
    new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { before: 120, after: 60 },
      children: [new ImageRun({ type, data: buf, transformation: { width: Math.round(w * scale), height: Math.round(h * scale) } })],
    }),
    new Paragraph({
      alignment: AlignmentType.CENTER,
      spacing: { after: 160 },
      children: [txt(`Figura ${n}. `, { bold: true, size: 18 }), txt(img.pie, { italics: true, size: 18 })],
    }),
  ];
}

function celda(text, width, { header = false, fill } = {}) {
  return new TableCell({
    width: { size: width, type: WidthType.DXA },
    shading: fill ? { type: ShadingType.CLEAR, fill, color: "auto" } : undefined,
    margins: { top: 60, bottom: 60, left: 100, right: 100 },
    children: [new Paragraph({ children: [txt(text, { bold: header, size: 19, color: header ? "FFFFFF" : undefined })] })],
  });
}

function tabla(columnas, filas) {
  const widths = columnas.map((c) => c.w);
  return new Table({
    width: { size: CONTENT_WIDTH, type: WidthType.DXA },
    columnWidths: widths,
    rows: [
      new TableRow({ tableHeader: true, children: columnas.map((c) => celda(c.t, c.w, { header: true, fill: ACCENT })) }),
      ...filas.map((f, i) => new TableRow({
        children: f.map((v, j) => celda(v, widths[j], { fill: i % 2 ? "EAF1F8" : undefined })),
      })),
    ],
  });
}

// ── Portada ────────────────────────────────────────────────────────────────
const hoy = new Date().toISOString().slice(0, 10);
const ultima = data.entradas.length ? data.entradas[data.entradas.length - 1].fecha : hoy;
const portada = [
  new Paragraph({ spacing: { before: 2400 }, children: [] }),
  new Paragraph({ alignment: AlignmentType.CENTER, children: [txt(p.universidad, { size: 28, color: ACCENT, bold: true })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 600 }, children: [txt(`${p.titulacion} · ${p.tipo}`, { size: 24 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 }, children: [txt(p.titulo, { size: 44, bold: true })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 1200 }, children: [txt(p.subtitulo, { size: 28, italics: true, color: "595959" })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, children: [txt(`Autor: ${p.autor}`, { size: 22 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, children: [txt(`Tutor: ${p.tutor}`, { size: 22 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, children: [txt(p.lugar, { size: 22 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 400 }, children: [txt(`Última entrada: ${ultima} · ${data.entradas.length} entradas`, { size: 20, color: "595959" })] }),
  new Paragraph({ children: [new PageBreak()] }),
];

// ── Propósito + índice ─────────────────────────────────────────────────────
const intro = [
  new Paragraph({ heading: HeadingLevel.HEADING_1, children: [txt("Propósito del documento")] }),
  para(`Este documento registra de forma cronológica el desarrollo del ${p.tipo} «${p.titulo}», del ${p.titulacion} de la ${p.universidad}. Recoge los pasos realizados, las decisiones tomadas con su justificación técnica, los problemas encontrados con su solución y las pruebas ejecutadas.`),
  para("Su finalidad es servir como material de apoyo para la redacción de la memoria del TFG. Cada entrada tiene un identificador (E-NNN) que puede citarse desde la memoria."),
  para("El documento se genera automáticamente a partir de docs/memoria/bitacora.json mediante docs/memoria/generador/generar_bitacora.js. Para actualizar el índice en Word: clic derecho sobre él → Actualizar campo."),
  new TableOfContents("Índice", { hyperlink: true, headingStyleRange: "1-2" }),
  new Paragraph({ children: [new PageBreak()] }),
];

// ── Registro cronológico ───────────────────────────────────────────────────
let nFig = 0;
const registro = [new Paragraph({ heading: HeadingLevel.HEADING_1, children: [txt("Registro cronológico")] })];
for (const e of data.entradas) {
  registro.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: [txt(`${e.id} · ${e.fecha} · ${e.titulo}`)] }));
  registro.push(new Paragraph({ spacing: { after: 120 }, children: [txt("Fase: ", { bold: true }), txt(e.fase, { italics: true })] }));
  if (e.contexto) { registro.push(label("Contexto")); registro.push(para(e.contexto)); }
  if (e.pasos?.length) { registro.push(label("Pasos realizados")); e.pasos.forEach((s) => registro.push(bullet(s))); }
  if (e.decisiones?.length) {
    registro.push(label("Decisiones y justificación"));
    e.decisiones.forEach((d) => {
      registro.push(bullet([txt(d.decision, { bold: true })]));
      registro.push(new Paragraph({ indent: { left: 720 }, spacing: { after: 100 }, children: [txt("Justificación: ", { italics: true, color: "595959" }), txt(d.justificacion)] }));
    });
  }
  if (e.problemas?.length) {
    registro.push(label("Problemas encontrados y soluciones"));
    e.problemas.forEach((x) => {
      registro.push(bullet([txt("Problema: ", { bold: true }), txt(x.problema)]));
      registro.push(new Paragraph({ indent: { left: 720 }, spacing: { after: 100 }, children: [txt("Solución: ", { bold: true, color: "2E7D32" }), txt(x.solucion)] }));
    });
  }
  if (e.pruebas?.length) {
    registro.push(label("Pruebas realizadas"));
    registro.push(tabla([{ t: "Prueba", w: 5000 }, { t: "Resultado", w: 4026 }], e.pruebas.map((t) => [t.prueba, t.resultado])));
  }
  if (e.imagenes?.length) { registro.push(label("Capturas")); e.imagenes.forEach((img) => registro.push(...figura(img, ++nFig))); }
  if (e.referencias?.length) {
    registro.push(label("Referencias"));
    e.referencias.forEach((r) => registro.push(bullet([txt(r, { font: "Consolas", size: 18 })])));
  }
}

// ── Registro de decisiones + pendientes ────────────────────────────────────
const resumen = [
  new Paragraph({ children: [new PageBreak()] }),
  new Paragraph({ heading: HeadingLevel.HEADING_1, children: [txt("Registro de decisiones")] }),
  para("Resumen de todas las decisiones tomadas; el detalle y la justificación completa están en la entrada indicada."),
  tabla(
    [{ t: "Entrada", w: 1000 }, { t: "Fecha", w: 1200 }, { t: "Decisión", w: 6826 }],
    data.entradas.flatMap((e) => (e.decisiones || []).map((d) => [e.id, e.fecha, d.decision])),
  ),
  new Paragraph({ heading: HeadingLevel.HEADING_1, spacing: { before: 400 }, children: [txt("Tareas pendientes")] }),
  ...data.pendientes.map((t) => bullet(t)),
];

const doc = new Document({
  creator: "Bitácora TFG",
  title: `${p.titulo} — ${p.subtitulo}`,
  styles: {
    default: { document: { run: { font: FONT, size: 22 } } },
    paragraphStyles: [
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 32, bold: true, color: ACCENT, font: FONT }, paragraph: { spacing: { before: 240, after: 200 }, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { size: 26, bold: true, color: "2F2F2F", font: FONT },
        paragraph: { spacing: { before: 360, after: 120 }, outlineLevel: 1,
          border: { bottom: { style: BorderStyle.SINGLE, size: 6, color: ACCENT, space: 4 } } } },
    ],
  },
  numbering: { config: [{ reference: "viñetas", levels: [{ level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 270 } } } }] }] },
  sections: [
    { properties: { page: { margin: { top: 1440, bottom: 1440, left: 1440, right: 1440 } } }, children: portada },
    {
      properties: { page: { margin: { top: 1440, bottom: 1440, left: 1440, right: 1440 } } },
      headers: { default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT, children: [txt(`TFG · ${p.titulacion} · UPV`, { size: 16, color: "808080" })] })] }) },
      footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [txt("Página ", { size: 16, color: "808080" }), new TextRun({ children: [PageNumber.CURRENT], size: 16, color: "808080", font: FONT })] })] }) },
      children: [...intro, ...registro, ...resumen],
    },
  ],
});

const out = path.join(MEMORIA, "Bitacora_TFG.docx");
Packer.toBuffer(doc).then((buf) => {
  fs.writeFileSync(out, buf);
  console.log(`Generado ${out} (${data.entradas.length} entradas, ${nFig} figuras)`);
});
