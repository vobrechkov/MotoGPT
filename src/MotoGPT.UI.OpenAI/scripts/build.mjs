import { build } from "esbuild";
import fs from "node:fs";
import path from "node:path";

const projectRoot = path.resolve(path.dirname(new URL(import.meta.url).pathname), "..");
const entry = path.join(projectRoot, "src/index.tsx");
const assetsDir = path.join(projectRoot, "assets");
const bundlePath = path.join(assetsDir, "vehicle-widget.js");
const htmlPath = path.join(assetsDir, "vehicle-widget.html");

await fs.promises.mkdir(assetsDir, { recursive: true });

await build({
  entryPoints: [entry],
  bundle: true,
  minify: true,
  format: "esm",
  target: "es2020",
  outfile: bundlePath,
  sourcemap: false,
  jsx: "automatic",
  define: {
    "process.env.NODE_ENV": '"production"',
  },
  loader: {
    ".svg": "dataurl",
    ".png": "dataurl",
    ".jpg": "dataurl",
    ".jpeg": "dataurl",
    ".css": "css",
  },
});

// Read both JavaScript and CSS files
const scriptContents = await fs.promises.readFile(bundlePath, "utf8");
const cssPath = path.join(assetsDir, "vehicle-widget.css");
const cssContents = await fs.promises.readFile(cssPath, "utf8");

const html = `<!doctype html>
<html lang="en" data-theme="light">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>MotoGPT Vehicle Finder</title>
  <style>
${cssContents}
  </style>
</head>
<body>
  <div id="root"></div>
  <script type="module">
${scriptContents}
  </script>
</body>
</html>`;

await fs.promises.writeFile(htmlPath, html, "utf8");
console.log(`Built widget -> ${htmlPath}`);
