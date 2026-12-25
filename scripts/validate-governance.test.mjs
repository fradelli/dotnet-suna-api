import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import test from "node:test";
import { validate } from "./validate-governance.mjs";

const template = readFileSync(new URL("../.github/pull_request_template.md", import.meta.url), "utf8");
const body = template.replaceAll("<!-- replace -->", "Text").replace("SU-E00-T00", "SU-E04-T01");
const valid = {
  head: "claude/SU-E04-T01-bootstrap-api",
  base: "develop",
  title: "[SU-E04-T01] feat(api): create the foundation",
  body,
};

test("accepts a task branch with the filled template", () => {
  assert.deepEqual(validate(valid), []);
});

test("accepts a promotion and a hotfix to main", () => {
  assert.deepEqual(validate({ ...valid, head: "develop", base: "main" }), []);
  assert.deepEqual(validate({ ...valid, head: "codex/SU-E04-T01-hotfix-session", base: "main" }), []);
});

for (const [name, change] of [
  ["a branch without a task", { head: "feature/api" }],
  ["a task branch to main", { base: "main" }],
  ["develop as a source for develop", { head: "develop" }],
  ["a title without a task", { title: "feat(api): create the foundation" }],
  ["an empty description", { body: "" }],
  ["the raw template", { body: template }],
  ["a task that differs from the title", { title: "[SU-E04-T02] feat(api): add sports" }],
]) {
  test(`refuses ${name}`, () => {
    assert.notDeepEqual(validate({ ...valid, ...change }), []);
  });
}
