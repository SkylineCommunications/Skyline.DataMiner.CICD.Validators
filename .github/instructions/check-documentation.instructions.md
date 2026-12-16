---
applyTo: "Documentation/checks/**/*.md"
---

# Guardrails for Validator Check Documentation

These files are processed by `ValidatorErrorsToMarkdown` and compiled by DocFX (`docfx build --warningsAsErrors` in `.github/workflows/docs.yml`).

## Required File Path & Frontmatter
- Exact path: `Documentation/checks/{Source}/{NamespacePath}/{CheckName}/{Source}_{CategoryId}_{CheckId}_{ErrorId}.md`
  - `{Source}` is `Validator` or `MajorChangeChecker`.
  - `{NamespacePath}` replaces `.` with `/` in the `Name/@namespace` attribute from `Protocol/ErrorMessages.xml`.
- Frontmatter `uid` must match the filename without `.md`:
  ```markdown
  ---
  uid: Validator_2_14_10
  ---
  ```

## Auto-Generation Marker & Content Rules
- **NEVER delete, rename, or alter** the marker line:
  `<!-- DON'T TOUCH ME - I'M USED BY VALIDATOR DOC AUTO-GENERATION CODE -->`
  `ValidatorErrorsToMarkdown` replaces this exact string during CI doc generation with `### Description`, the `### Properties` table, and autofix `> [!WARNING]` blocks.
- Do **not** manually write `### Description` or `### Properties` tables in the source Markdown file; they are injected automatically from `Protocol/ErrorMessages.xml`.
- To add documentation, uncomment `### Details` and/or `### Example code` cleanly (remove `<!--` / `-->` around the heading, never leave broken HTML comments).
- For links to official DataMiner protocol documentation, prefer `xref:` links (resolved via `Documentation/xref/dataminerdocsxef.yml`), e.g., `[Params tag](xref:Protocol.Params)`.
- Note that `docfx build --warningsAsErrors` fails the `Docs` workflow on broken `xref:` targets, invalid YAML frontmatter, or malformed Markdown.
