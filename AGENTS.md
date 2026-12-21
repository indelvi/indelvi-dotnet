# Agent instructions

This repository will be public. Never add a private package, workflow, URL, issue link or internal
identifier, and never commit a secret. The one exception is the interim feed for Axiotypic's packages,
while the repository is private ([dependencies](README.md#dependencies)).

- **Build and test:** `dotnet build Indelvi.slnx` and `dotnet test --solution Indelvi.slnx`, with the SDK
  that `global.json` names.
- **Families:** follow the [layout](README.md#layout-of-a-family). Name test projects `*.Tests`.
- **Packages:** put versions in `Directory.Packages.props`, never in a project.
- **Warnings are errors.** Fix the code rather than suppress a rule. Where a suppression is right, keep it
  narrow and say why.
- **Formatting and style:** run `dotnet format Indelvi.slnx` before committing; CI runs it with
  `--verify-no-changes`. Style rules are warnings, so a violation fails the build.
  Start each C# file with the license header that `.editorconfig` sets.
- **Spelling and lint:** use US English in names, comments and documentation. Run `pnpm install` once, then
  `pnpm lint` before committing. Fix the text rather than add a word. Add a name or domain term to
  `spelling.dic`, and a keyword or tool name to `cspell.yaml`.
- **Workflows:** pin each action to a full commit SHA, with its release in a comment:
  `owner/repo@<sha> # v1.2.3`. Give a workflow read-only permissions unless a job needs more. Run fork
  builds on GitHub-hosted runners, never on Indelvi's own.
- **Commits and pull requests:** use Conventional Commits, `type(scope): description`, with the family as
  the scope. Open pull requests as drafts.
- **AI authorship:** disclose it in pull requests and issues, never in files.
