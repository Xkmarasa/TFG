// Genera un documento Word suelto a partir de un Markdown, con el mismo formato que la memoria.
// Uso (desde docs/memoria/generador):  node generar_documento.js <entrada.md> <salida.docx>
// El título del documento es el primer encabezado «# …» del Markdown.
const fs = require("fs");
const path = require("path");
const { Document, Packer, Paragraph, TextRun, AlignmentType, Footer, Header, PageNumber } = require("docx");
const { convertir, ESTILOS, NUMERACION, FONT, proyecto } = require("./generar_memoria.js");

const [entrada, salida] = process.argv.slice(2).map((p) => path.resolve(p));
if (!entrada || !salida) { console.error("Uso: node generar_documento.js <entrada.md> <salida.docx>"); process.exit(1); }
const md = fs.readFileSync(entrada, "utf8");
const titulo = (/^# (.*)$/m.exec(md) || [, path.basename(entrada, ".md")])[1];

const doc = new Document({
  creator: "TFG UPV", title: titulo, styles: ESTILOS, numbering: NUMERACION,
  sections: [{
    properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } } },
    headers: { default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT, children: [new TextRun({ text: proyecto.titulo, font: FONT, size: 16, color: "7F7F7F" })] })] }) },
    footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [new TextRun({ children: [PageNumber.CURRENT], font: FONT, size: 18 })] })] }) },
    children: convertir(md, true),
  }],
});
Packer.toBuffer(doc).then((buf) => { fs.writeFileSync(salida, buf); console.log(`Generado ${salida}`); });
