import { copyFileSync, mkdirSync } from "fs";
import { pathToFileURL } from "url";

const target = "test-vault/.obsidian/plugins/obsidian-pretty-bibtex";
const files = ["main.js", "manifest.json", "styles.css"];

export function copyToVault() {
	mkdirSync(target, { recursive: true });
	for (const file of files) {
		copyFileSync(file, `${target}/${file}`);
	}
	console.log(`Copied ${files.join(", ")} -> ${target}`);
}

if (import.meta.url === pathToFileURL(process.argv[1]).href) {
	copyToVault();
}
