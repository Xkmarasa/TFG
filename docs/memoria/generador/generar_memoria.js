// Genera docs/memoria/Memoria_TFG.docx a partir de los capítulos Markdown de docs/memoria/capitulos/ (orden alfabético).
// Uso (desde docs/memoria/generador):  node generar_memoria.js
// La FUENTE de verdad son los .md: para actualizar la memoria se edita el capítulo y se regenera (generar_memoria.ps1).
// Markdown admitido: # ## ### títulos · párrafos · **negrita** · *cursiva* · `código` · listas "- " y "1. " (dos niveles con
// sangría de 2 o 3 espacios) · tablas | a | b | · bloques ``` · citas "> " · imágenes ![pie](img/x.png).
// Los textos [PENDIENTE…] se resaltan en rojo para localizarlos.

const fs = require("fs");
const path = require("path");
const {
  Document, Packer, Paragraph, TextRun, HeadingLevel, AlignmentType, Table, TableRow, TableCell, WidthType, ShadingType,
  LevelFormat, ImageRun, TableOfContents, PageBreak, Footer, Header, PageNumber, BorderStyle,
} = require("docx");

const MEMORIA = path.resolve(__dirname, "..");
const CAP = path.join(MEMORIA, "capitulos");
const proyecto = JSON.parse(fs.readFileSync(path.join(MEMORIA, "bitacora.json"), "utf8")).proyecto;
const FONT = "Calibri", ACCENT = "1F4E79", CONTENT_WIDTH = 9026;

// ── Texto en línea: **negrita**, *cursiva*, `código` y [PENDIENTE…] en rojo ──
function runs(text, base = {}) {
  const out = [];
  const re = base.color === "C00000" ? /(\*\*[^*]+\*\*|`[^`]+`|\*[^*\s][^*]*\*)/g : /(\*\*[^*]+\*\*|`[^`]+`|\*[^*\s][^*]*\*|\[PENDIENTE[^\]]*\]|\[PENDING[^\]]*\]|\[PENDIENT[^\]]*\])/g;
  let last = 0, m;
  while ((m = re.exec(text)) !== null) {
    if (m.index > last) out.push(new TextRun({ text: text.slice(last, m.index), font: FONT, ...base }));
    const t = m[0];
    if (t.startsWith("**")) out.push(...runs(t.slice(2, -2), { ...base, bold: true }));
    else if (t.startsWith("`")) out.push(new TextRun({ text: t.slice(1, -1), font: "Consolas", size: 19, ...base }));
    else if (t.startsWith("[PENDI")) {
      const st = { ...base, color: "C00000", highlight: "yellow" };
      out.push(new TextRun({ text: "[", font: FONT, ...st }), ...runs(t.slice(1, -1), st), new TextRun({ text: "]", font: FONT, ...st }));
    }
    else out.push(...runs(t.slice(1, -1), { ...base, italics: true }));
    last = m.index + t.length;
  }
  if (last < text.length) out.push(new TextRun({ text: text.slice(last), font: FONT, ...base }));
  return out;
}

function imageSize(buf) {
  if (buf.readUInt32BE(0) === 0x89504e47) return { w: buf.readUInt32BE(16), h: buf.readUInt32BE(20), type: "png" };
  let i = 2;
  while (i < buf.length) {
    const marker = buf.readUInt16BE(i), len = buf.readUInt16BE(i + 2);
    if (marker >= 0xffc0 && marker <= 0xffc3) return { h: buf.readUInt16BE(i + 5), w: buf.readUInt16BE(i + 7), type: "jpg" };
    i += 2 + len;
  }
  throw new Error("Formato de imagen no soportado");
}

let nFig = 0, nTab = 0;
function tabla(filas) {
  const ncol = filas[0].length;
  const w = Math.floor(CONTENT_WIDTH / ncol);
  const widths = Array(ncol).fill(w);
  const cell = (t, header) => new TableCell({
    width: { size: w, type: WidthType.DXA },
    shading: header ? { type: ShadingType.CLEAR, fill: ACCENT, color: "auto" } : undefined,
    margins: { top: 50, bottom: 50, left: 90, right: 90 },
    children: [new Paragraph({ children: runs(t.trim(), { size: 18, ...(header ? { bold: true, color: "FFFFFF" } : {}) }) })],
  });
  return new Table({
    width: { size: CONTENT_WIDTH, type: WidthType.DXA }, columnWidths: widths,
    rows: filas.map((f, i) => new TableRow({ tableHeader: i === 0, children: Array.from({ length: ncol }, (_, j) => cell(f[j] ?? "", i === 0)) })),
  });
}

function convertir(md, esAnexo) {
  const out = [];
  const lines = md.replace(/\r/g, "").split("\n");
  let i = 0, primero = true;
  while (i < lines.length) {
    const l = lines[i];
    if (/^```/.test(l)) {
      const code = [];
      for (i++; i < lines.length && !/^```/.test(lines[i]); i++) code.push(lines[i]);
      i++;
      out.push(new Paragraph({
        shading: { type: ShadingType.CLEAR, fill: "F2F2F2", color: "auto" }, spacing: { after: 120 },
        children: code.flatMap((c, k) => [new TextRun({ text: c || " ", font: "Consolas", size: 17, break: k ? 1 : 0 })]),
      }));
      continue;
    }
    let h = /^(#{1,3}) (.*)$/.exec(l);
    if (h) {
      const lvl = h[1].length;
      if (lvl === 1 && !primero) out.push(new Paragraph({ children: [new PageBreak()] }));
      out.push(new Paragraph({
        heading: [HeadingLevel.HEADING_1, HeadingLevel.HEADING_2, HeadingLevel.HEADING_3][lvl - 1],
        numbering: esAnexo || lvl > 2 ? undefined : { reference: "capitulos", level: lvl - 1 },
        children: [new TextRun({ text: h[2], font: FONT })],
      }));
      primero = false; i++; continue;
    }
    if (/^\|/.test(l)) {
      const rows = [];
      for (; i < lines.length && /^\|/.test(lines[i]); i++) {
        if (/^\|[\s\-:|]+\|$/.test(lines[i])) continue;
        rows.push(lines[i].replace(/^\||\|$/g, "").split("|"));
      }
      nTab++;
      out.push(tabla(rows));
      out.push(new Paragraph({ spacing: { after: 160 }, children: [] }));
      continue;
    }
    const img = /^!\[(.*)\]\((.*)\)$/.exec(l.trim());
    if (img) {
      const file = path.join(MEMORIA, img[2]);
      if (fs.existsSync(file)) {
        const buf = fs.readFileSync(file); const { w, h: hh, type } = imageSize(buf); const s = Math.min(1, 560 / w);
        nFig++;
        out.push(new Paragraph({ alignment: AlignmentType.CENTER, children: [new ImageRun({ type, data: buf, transformation: { width: Math.round(w * s), height: Math.round(hh * s) } })] }));
        out.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 160 }, children: [new TextRun({ text: `Figura ${nFig}. `, bold: true, font: FONT, size: 18 }), ...runs(img[1], { italics: true, size: 18 })] }));
      } else out.push(new Paragraph({ children: runs(`[PENDIENTE: imagen no encontrada ${img[2]}]`) }));
      i++; continue;
    }
    const li = /^(\s*)(- |\d+\. )(.*)$/.exec(l);
    if (li) {
      const level = li[1].length >= 2 ? 1 : 0;
      const ordered = /\d/.test(li[2]);
      out.push(new Paragraph({ numbering: { reference: ordered ? "numeros" : "vinetas", level }, spacing: { after: 60 }, children: runs(li[3]) }));
      i++; continue;
    }
    if (/^> /.test(l)) {
      const q = [];
      for (; i < lines.length && /^>/.test(lines[i]); i++) q.push(lines[i].replace(/^> ?/, ""));
      out.push(new Paragraph({
        border: { left: { style: BorderStyle.SINGLE, size: 12, color: ACCENT, space: 8 } }, indent: { left: 240 }, spacing: { after: 120 },
        children: runs(q.join(" "), { italics: true }),
      }));
      continue;
    }
    if (l.trim() === "") { i++; continue; }
    // Párrafo: une líneas seguidas
    const p = [];
    for (; i < lines.length && lines[i].trim() !== "" && !/^(#|\||```|> |\s*- |\s*\d+\. |!\[)/.test(lines[i]); i++) p.push(lines[i].trim());
    out.push(new Paragraph({ alignment: AlignmentType.JUSTIFIED, spacing: { after: 120, line: 300 }, children: runs(p.join(" ")) }));
  }
  return out;
}

const ESTILOS = {
    default: { document: { run: { font: FONT, size: 22 } } },
    paragraphStyles: [
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true, run: { size: 34, bold: true, color: ACCENT, font: FONT }, paragraph: { spacing: { before: 240, after: 240 }, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true, run: { size: 28, bold: true, color: ACCENT, font: FONT }, paragraph: { spacing: { before: 240, after: 120 }, outlineLevel: 1 } },
      { id: "Heading3", name: "Heading 3", basedOn: "Normal", next: "Normal", quickFormat: true, run: { size: 24, bold: true, font: FONT }, paragraph: { spacing: { before: 200, after: 100 }, outlineLevel: 2 } },
    ],
  };

const NUMERACION = {
    config: [
      { reference: "vinetas", levels: [
        { level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 720, hanging: 360 } } } },
        { level: 1, format: LevelFormat.BULLET, text: "–", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 1080, hanging: 360 } } } }] },
      { reference: "numeros", levels: [
        { level: 0, format: LevelFormat.DECIMAL, text: "%1.", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 720, hanging: 360 } } } },
        { level: 1, format: LevelFormat.LOWER_LETTER, text: "%2)", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 1080, hanging: 360 } } } }] },
      { reference: "capitulos", levels: [
        { level: 0, format: LevelFormat.DECIMAL, text: "%1.", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 432, hanging: 432 } } } },
        { level: 1, format: LevelFormat.DECIMAL, text: "%1.%2.", alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 576, hanging: 576 } } } }] },
    ],
  };

module.exports = { runs, convertir, ESTILOS, NUMERACION, FONT, ACCENT, proyecto };

// El resto solo se ejecuta al llamar al script directamente (generar_documento.js reutiliza lo anterior).
if (require.main === module) {
// ── Portada ──
const portada = [
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 600, after: 120 }, children: [new TextRun({ text: proyecto.universidad, font: FONT, size: 28, bold: true, color: ACCENT })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 120 }, children: [new TextRun({ text: "Escola Tècnica Superior d'Enginyeria Informàtica", font: FONT, size: 24 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 1600, after: 240 }, children: [new TextRun({ text: proyecto.titulo, font: FONT, size: 44, bold: true })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 1600 }, children: [new TextRun({ text: `${proyecto.tipo} — ${proyecto.titulacion}`, font: FONT, size: 26 })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, children: runs(`Autor: ${proyecto.autor === "[pendiente]" ? "[PENDIENTE: nombre del autor]" : proyecto.autor}`, { size: 24 }) }),
  new Paragraph({ alignment: AlignmentType.CENTER, children: runs(`Tutor: ${proyecto.tutor === "[pendiente]" ? "[PENDIENTE: nombre del tutor]" : proyecto.tutor}`, { size: 24 }) }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 400 }, children: runs(`Curso [PENDIENTE: curso académico] · ${proyecto.lugar}`, { size: 22 }) }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 800 }, children: [new TextRun({ text: `BORRADOR generado el ${new Date().toISOString().slice(0, 10)} — documento vivo, se actualiza con el proyecto`, font: FONT, size: 18, italics: true, color: "7F7F7F" })] }),
  new Paragraph({ children: [new PageBreak()] }),
];

const ficheros = fs.readdirSync(CAP).filter((f) => f.endsWith(".md")).sort();
const cuerpo = [];
let indiceInsertado = false;
for (const f of ficheros) {
  const esPreliminar = f.startsWith("00_");
  const esAnexo = /^A\d/.test(f) || f.startsWith("09_");
  if (!esPreliminar && !indiceInsertado) {
    cuerpo.push(new Paragraph({ children: [new PageBreak()] }));
    cuerpo.push(new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun({ text: "Índice", font: FONT })] }));
    cuerpo.push(new TableOfContents("Índice", { hyperlink: true, headingStyleRange: "1-3" }));
    cuerpo.push(new Paragraph({ children: [new PageBreak()] }));
    indiceInsertado = true;
  } else if (cuerpo.length) cuerpo.push(new Paragraph({ children: [new PageBreak()] }));
  cuerpo.push(...convertir(fs.readFileSync(path.join(CAP, f), "utf8"), esPreliminar || esAnexo));
}

const doc = new Document({
  creator: "TFG UPV", title: proyecto.titulo, description: "Memoria del TFG (borrador vivo)",
  styles: ESTILOS,
  numbering: NUMERACION,
  sections: [
    { properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } } }, children: portada },
    {
      properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 }, pageNumbers: { start: 1 } } },
      headers: { default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT, children: [new TextRun({ text: proyecto.titulo, font: FONT, size: 16, color: "7F7F7F" })] })] }) },
      footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ children: [PageNumber.CURRENT], font: FONT, size: 18 })] })] }) },
      children: cuerpo,
    },
  ],
});

Packer.toBuffer(doc).then((buf) => {
  fs.writeFileSync(path.join(MEMORIA, "Memoria_TFG.docx"), buf);
  console.log(`Generado ${path.join(MEMORIA, "Memoria_TFG.docx")} (${ficheros.length} capítulos, ${nTab} tablas, ${nFig} figuras)`);
});
}
