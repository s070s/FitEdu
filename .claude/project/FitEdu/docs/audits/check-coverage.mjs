// Checks that every git-tracked file of the FitEdu app repo (outside the owner-restricted folders) belongs to exactly one piece task.
// Usage: node check-coverage.mjs [path-to-piece-files.json] [path-to-app-repo]
//   piece-files.json defaults to the PIECE_FILES environment variable, then to the file next to this script.
//   The app repo defaults to C:/Users/GS/Desktop/Dev/EduFit.
// Exit 0 and prints "ok" when each file is assigned once; exit 1 and lists problems otherwise.
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const pieceFilesPath = process.argv[2] ?? process.env.PIECE_FILES ?? path.join(here, 'piece-files.json');
const repo = process.argv[3] ?? 'C:/Users/GS/Desktop/Dev/EduFit';
const assignment = JSON.parse(fs.readFileSync(pieceFilesPath, 'utf8'));

// Owner-restricted folders and the agent set-up (with the project records) are never inventoried or assigned.
const RESTRICTED_FOLDERS = ['linkedin-media/', 'tools/showcase-screenshots/', 'docs/assets/screenshots/', '.claude/', '.agents/', '.mcp.json'];
const isRestricted = file => RESTRICTED_FOLDERS.some(folder => file.startsWith(folder));

const tracked = execFileSync('git', ['-C', repo, 'ls-files'], { maxBuffer: 1 << 27 })
  .toString().split(/\r?\n/).filter(Boolean);
const trackedSet = new Set(tracked);
const inScope = tracked.filter(file => !isRestricted(file));

const owners = new Map();
for (const [taskId, files] of Object.entries(assignment)) {
  for (const file of files) {
    if (!owners.has(file)) owners.set(file, []);
    owners.get(file).push(taskId);
  }
}

const unassigned = inScope.filter(file => !owners.has(file));
const duplicated = [...owners].filter(([, tasks]) => tasks.length > 1);
const untracked = [...owners.keys()].filter(file => !trackedSet.has(file));
const restrictedAssigned = [...owners.keys()].filter(isRestricted);

const problems = [];
unassigned.forEach(file => problems.push(`unassigned: ${file}`));
duplicated.forEach(([file, tasks]) => problems.push(`assigned ${tasks.length} times (${tasks.join(', ')}): ${file}`));
untracked.forEach(file => problems.push(`assigned but not tracked by git: ${file}`));
restrictedAssigned.forEach(file => problems.push(`assigned but inside a restricted folder: ${file}`));

if (problems.length > 0) {
  console.error(problems.join('\n'));
  console.error(`FAILED: ${problems.length} problem(s)`);
  process.exit(1);
}
console.log(`ok: ${inScope.length} tracked files (restricted folders excluded) each assigned once across ${Object.keys(assignment).length} tasks`);
