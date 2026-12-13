import { copyFileSync, mkdirSync } from "fs";

const target = "test-vault/.obsidian/plugins/obsidian-pretty-bibtex";
const files = ["main.js", "manifest.json", "styles.css"];

mkdirSync(target, { recursive: true });
for (const file of files) {
	copyFileSync(file, `${target}/${file}`);
	console.log(`Copied ${file} -> ${target}/${file}`);
}
