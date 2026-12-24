import { pathToFileURL } from "node:url";

const TASK = "SU-E\\d{2}-T\\d{2}";
const TITLE = new RegExp(
  `^\\[(${TASK})\\] (feat|fix|docs|refactor|test|ci|chore|build|perf|style)\\([a-z0-9-]+\\): .+$`,
);
const BRANCH = new RegExp(`^(claude|codex)/${TASK}-[a-z0-9]+(-[a-z0-9]+)*$`);
const SECTIONS = [
  "## Summary",
  "## Problem",
  "## Root cause",
  "## Changes",
  "## Files added or updated",
  "## Impact",
  "## Validation",
  "## Notes",
];

/** Returns every broken rule of the pull request standard. */
export function validate({ head, base, title, body }) {
  const errors = [];
  const task = TITLE.exec(title)?.[1];
  const isTaskBranch = BRANCH.test(head);

  if (!task) {
    errors.push("Title must be: [SU-E00-T00] type(scope): short summary");
  }

  // Production receives promotions from develop, and hotfix branches.
  const isPromotion = head === "develop" && base === "main";
  const isHotfix = base === "main" && isTaskBranch && head.includes("-hotfix-");

  if (!isTaskBranch && !isPromotion) {
    errors.push("Branch must be: claude/SU-E00-T00-description or codex/SU-E00-T00-description");
  } else if (base === "main" && !isPromotion && !isHotfix) {
    errors.push("main receives only develop or a hotfix branch");
  }

  const headings = body.split(/\r?\n/).filter((line) => line.startsWith("## ")).map((line) => line.trim());

  if (headings.join("\n") !== SECTIONS.join("\n")) {
    errors.push(`Description must have these sections, in this order: ${SECTIONS.join(", ")}`);
  }

  if (/<!-- replace -->/.test(body)) {
    errors.push("Description still has a template placeholder");
  }

  if (task && !new RegExp(`^- Task: \`${task}\`\\s*$`, "m").test(body)) {
    errors.push(`Notes must have the line: - Task: \`${task}\``);
  }

  return errors;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const errors = validate({
    head: process.env.PR_HEAD ?? "",
    base: process.env.PR_BASE ?? "",
    title: process.env.PR_TITLE ?? "",
    body: process.env.PR_BODY ?? "",
  });

  errors.forEach((error) => console.error(`- ${error}`));
  process.exitCode = errors.length > 0 ? 1 : 0;
}
