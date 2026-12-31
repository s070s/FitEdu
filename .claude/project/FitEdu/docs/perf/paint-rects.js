// Groups the Paint events of one trace by painted rectangle, to find what repaints.
const fs = require("fs");
const trace = JSON.parse(fs.readFileSync(process.argv[2], "utf8"));
const events = trace.traceEvents ?? trace;
const byRect = new Map();
for (const event of events) {
  if (event.name !== "Paint" || !event.args?.data?.clip) continue;
  const clip = event.args.data.clip.map(Math.round);
  const xs = [clip[0], clip[2], clip[4], clip[6]];
  const ys = [clip[1], clip[3], clip[5], clip[7]];
  const key = `x${Math.min(...xs)} y${Math.min(...ys)} w${Math.max(...xs) - Math.min(...xs)} h${Math.max(...ys) - Math.min(...ys)}`;
  byRect.set(key, (byRect.get(key) ?? 0) + 1);
}
[...byRect.entries()].sort((a, b) => b[1] - a[1]).slice(0, 8).forEach(([key, count]) => console.log(count, key));
